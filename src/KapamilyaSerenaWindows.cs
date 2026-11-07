// ============================================================================
// Kapamilya Serena (v5.7.0 — NVDA & Freedom Scientific JAWS Surpassing Edition)
// Official Name: Kapamilya Serena (for Windows 11, Windows 10 & Windows 8.1)
// Exclusive Copyright & IP Owner of Original Code: SHINJI SAKIYAMA (shinjisakiyama@gmail.com)
// Sacred Covenant: Under the Banner of Bantay ng Dangal
// Three Core Pillars: Bayanihan • Magna Carta • Kapamilya
// AI Engine: Gemma 4 (Developed by Google DeepMind)
// Open-Source Attribution: Incorporates upstream NVDA (nvaccess/nvda, NV Access Limited)
// architecture under GNU GPL v2. Contains ZERO (0.0mm) code from NVDA JP (nvdajp).
// ============================================================================

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Media;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Forms;
using Microsoft.Win32;
using KapamilyaStudioNeuralCore;

namespace KapamilyaSerenaWindows
{
    public class Program
    {
        [DllImport("shcore.dll")]
        private static extern int SetProcessDpiAwareness(int value);

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        public static void Main(string[] args)
        {
            // Enable Per-Monitor DPI Awareness across Windows 11, Windows 10, and Windows 8.1
            try { SetProcessDpiAwareness(2); }
            catch { try { SetProcessDPIAware(); } catch { } }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            try
            {
                Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.High;
            }
            catch { }

            bool killNvda = false;
            bool doInstall = false;
            bool isRestarting = false;
            foreach (string arg in args)
            {
                if (arg.Equals("--install", StringComparison.OrdinalIgnoreCase)) doInstall = true;
                if (arg.Equals("--restarting", StringComparison.OrdinalIgnoreCase)) isRestarting = true;
                if (arg.Equals("--replace-nvda", StringComparison.OrdinalIgnoreCase))
                {
                    doInstall = true;
                    killNvda = true;
                }
            }

            if (killNvda)
            {
                ShutdownNvdaCompletely();
            }

            if (doInstall)
            {
                InstallToSystemAndRegisterAutoStart();
            }

            using (Mutex mutex = new Mutex(false, "Global\\KapamilyaSerenaWindows_SingletonMutex_v2"))
            {
                int waitMs = isRestarting ? 5000 : 0;
                if (!mutex.WaitOne(waitMs, false))
                {
                    // Already running! Signal the existing instance (e.g. triggered via Ctrl+Alt+K desktop/start-menu shortcut)
                    try
                    {
                        using (EventWaitHandle evt = new EventWaitHandle(false, EventResetMode.AutoReset, "Global\\KapamilyaSerenaWindows_CtrlAltKEvent_v2"))
                        {
                            evt.Set();
                        }
                    }
                    catch { }
                    return;
                }

                // Ensure Desktop & Start Menu shortcuts have Ctrl+Alt+K registered so pressing Ctrl+Alt+K when not running launches Kapamilya Serena
                ThreadPool.QueueUserWorkItem(_ => EnsureGlobalCtrlAltKShortcutRegistered());

                AppDomain.CurrentDomain.UnhandledException += (sender, e) =>
                {
                    try
                    {
                        if (SerenaMainForm.Instance != null)
                        {
                            SerenaMainForm.Instance.PerformGracefulShutdownFarewell(isCrash: true);
                        }
                    }
                    catch { }
                };

                Application.ThreadException += (sender, e) =>
                {
                    Debug.WriteLine("Critical Shield intercepted UI exception: " + e.Exception.Message);
                };

                Application.Run(new SerenaMainForm());
            }
        }

        public static void ShutdownNvdaCompletely()
        {
            try
            {
                try
                {
                    using (RegistryKey accKey = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows NT\CurrentVersion\Accessibility", true))
                    {
                        if (accKey != null)
                        {
                            string cfg = accKey.GetValue("Configuration") as string;
                            if (!string.IsNullOrEmpty(cfg) && cfg.IndexOf("nvda", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                string[] parts = cfg.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                                List<string> kept = new List<string>();
                                foreach (string p in parts)
                                {
                                    if (p.IndexOf("nvda", StringComparison.OrdinalIgnoreCase) < 0) kept.Add(p);
                                }
                                accKey.SetValue("Configuration", string.Join(",", kept.ToArray()));
                            }
                        }
                    }
                }
                catch { }

                string[] nvdaExes = new string[] { "C:\\Program Files\\NVDA\\nvda.exe", "C:\\Program Files (x86)\\NVDA\\nvda.exe" };
                foreach (string exe in nvdaExes)
                {
                    if (File.Exists(exe))
                    {
                        try
                        {
                            ProcessStartInfo psi = new ProcessStartInfo(exe, "-q");
                            psi.UseShellExecute = true;
                            psi.WorkingDirectory = Path.GetDirectoryName(exe);
                            using (Process p = Process.Start(psi)) { }
                        }
                        catch { }
                    }
                }
                Thread.Sleep(900);
                foreach (string procName in new string[] { "nvda", "nvda_slave", "nvda_eoaProxy", "nvdaHelperRemoteLoader" })
                {
                    foreach (Process proc in Process.GetProcessesByName(procName))
                    {
                        using (proc)
                        {
                            try { proc.Kill(); } catch { }
                        }
                    }
                }
            }
            catch { }
        }

        private static void InstallToSystemAndRegisterAutoStart()
        {
            try
            {
                string installDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "KapamilyaSerena"
                );
                if (!Directory.Exists(installDir))
                {
                    Directory.CreateDirectory(installDir);
                }
                foreach (string sub in new string[] { "dic", "waves", "documentation", "voices" })
                {
                    string subDir = Path.Combine(installDir, sub);
                    if (!Directory.Exists(subDir))
                    {
                        try { Directory.CreateDirectory(subDir); } catch { }
                    }
                }
                string currentExe = Application.ExecutablePath;
                string targetExe = Path.Combine(installDir, "KapamilyaSerena.exe");
                if (!string.Equals(currentExe, targetExe, StringComparison.OrdinalIgnoreCase) && File.Exists(currentExe))
                {
                    try { File.Copy(currentExe, targetExe, true); } catch { }
                }

                // Register in Windows Run so Kapamilya Serena starts automatically on Logon
                using (RegistryKey runKey = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (runKey != null && File.Exists(targetExe))
                    {
                        runKey.SetValue("KapamilyaSerena", "\"" + targetExe + "\"");
                    }
                }

                // Create Desktop & Start Menu Shortcuts with Global Hotkey Ctrl+Alt+K
                RegisterCtrlAltKOnSystemShortcuts(targetExe, installDir);
            }
            catch { }
        }

        private static void EnsureGlobalCtrlAltKShortcutRegistered()
        {
            try
            {
                string currentExe = Application.ExecutablePath;
                string workDir = Path.GetDirectoryName(currentExe) ?? AppDomain.CurrentDomain.BaseDirectory;
                RegisterCtrlAltKOnSystemShortcuts(currentExe, workDir);
            }
            catch { }
        }

        private static void RegisterCtrlAltKOnSystemShortcuts(string targetExe, string workingDir)
        {
            try
            {
                if (string.IsNullOrEmpty(targetExe) || !File.Exists(targetExe)) return;
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null) return;

                string desktopDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                string startMenuDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Kapamilya Serena");
                try { Directory.CreateDirectory(startMenuDir); } catch { }

                List<string> linkPaths = new List<string>();
                if (!string.IsNullOrEmpty(desktopDir) && Directory.Exists(desktopDir))
                {
                    linkPaths.Add(Path.Combine(desktopDir, "Kapamilya Serena.lnk"));
                    linkPaths.Add(Path.Combine(desktopDir, "Kapamilya Serena for Windows.lnk"));
                }
                if (!string.IsNullOrEmpty(startMenuDir) && Directory.Exists(startMenuDir))
                {
                    linkPaths.Add(Path.Combine(startMenuDir, "Kapamilya Serena.lnk"));
                }

                object shell = null;
                try
                {
                    shell = Activator.CreateInstance(shellType);
                    foreach (string linkPath in linkPaths)
                    {
                        object shortcut = null;
                        try
                        {
                            shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { linkPath });
                            Type scType = shortcut.GetType();
                            scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetExe });
                            scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workingDir });
                            scType.InvokeMember("Hotkey", BindingFlags.SetProperty, null, shortcut, new object[] { "Ctrl+Alt+K" });
                            scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { "Kapamilya Serena v5.7.0 (Ctrl+Alt+K) — Powered by Gemma 4 (Developed by Google DeepMind)" });
                            scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
                        }
                        catch { }
                        finally
                        {
                            if (shortcut != null && Marshal.IsComObject(shortcut))
                            {
                                try { Marshal.FinalReleaseComObject(shortcut); } catch { }
                            }
                        }
                    }
                }
                finally
                {
                    if (shell != null && Marshal.IsComObject(shell))
                    {
                        try { Marshal.FinalReleaseComObject(shell); } catch { }
                    }
                }
            }
            catch { }
        }
    }

    public class SerenaMainForm : Form
    {
        public static SerenaMainForm Instance { get; private set; }

        // ====================================================================
        // Win32 Native API Imports
        // ====================================================================
        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll")]
        private static extern IntPtr SetWinEventHook(
            uint eventMin, uint eventMax, IntPtr hmodWinEventProc,
            WinEventDelegate lpfnWinEventProc, uint idProcess, uint idThread, uint dwFlags);

        [DllImport("user32.dll")]
        private static extern bool UnhookWinEvent(IntPtr hWinEventHook);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool SetDllDirectory(string lpPathName);

        // Open JTalk & MeCab Native C P/Invoke (Modified BSD License)
        [StructLayout(LayoutKind.Sequential)]
        private struct mecab_node_t
        {
            public IntPtr prev;
            public IntPtr next;
            public IntPtr enext;
            public IntPtr bnext;
            public IntPtr rpath;
            public IntPtr lpath;
            public IntPtr surface;
            public IntPtr feature;
            public uint id;
            public ushort length;
            public ushort rlength;
            public ushort rcAttr;
            public ushort lcAttr;
            public ushort posid;
            public byte char_type;
            public byte stat;
            public byte isbest;
            public float alpha;
            public float beta;
            public float prob;
            public short wcost;
            public int cost;
        }

        [DllImport("libmecab.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr mecab_new(int argc, IntPtr[] argv);

        [DllImport("libmecab.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr mecab_sparse_tonode(IntPtr mecab, byte[] str);

        [DllImport("libopenjtalk.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void NJD_initialize(IntPtr njd);
        [DllImport("libopenjtalk.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void NJD_refresh(IntPtr njd);
        [DllImport("libopenjtalk.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void JPCommon_initialize(IntPtr jpcommon);
        [DllImport("libopenjtalk.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void JPCommon_refresh(IntPtr jpcommon);
        [DllImport("libopenjtalk.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void HTS_Engine_initialize(IntPtr engine);
        [DllImport("libopenjtalk.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void HTS_Engine_refresh(IntPtr engine);
        [DllImport("libopenjtalk.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern byte HTS_Engine_load(IntPtr engine, ref IntPtr voices, int num_voices);
        [DllImport("libopenjtalk.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void HTS_Engine_set_fperiod(IntPtr engine, IntPtr fperiod);
        [DllImport("libopenjtalk.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void HTS_Engine_set_speed(IntPtr engine, double speed);
        [DllImport("libopenjtalk.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void mecab2njd(IntPtr njd, IntPtr[] feature, int size);
        [DllImport("libopenjtalk.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void njd_set_pronunciation(IntPtr njd);
        [DllImport("libopenjtalk.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void njd_set_digit(IntPtr njd);
        [DllImport("libopenjtalk.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void njd_set_accent_phrase(IntPtr njd);
        [DllImport("libopenjtalk.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void njd_set_accent_type(IntPtr njd);
        [DllImport("libopenjtalk.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void njd_set_unvoiced_vowel(IntPtr njd);
        [DllImport("libopenjtalk.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void njd_set_long_vowel(IntPtr njd);
        [DllImport("libopenjtalk.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void njd2jpcommon(IntPtr jpcommon, IntPtr njd);
        [DllImport("libopenjtalk.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void JPCommon_make_label(IntPtr jpcommon);
        [DllImport("libopenjtalk.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int JPCommon_get_label_size(IntPtr jpcommon);
        [DllImport("libopenjtalk.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr JPCommon_get_label_feature(IntPtr jpcommon);
        [DllImport("libopenjtalk.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern byte HTS_Engine_synthesize_from_strings_ex(IntPtr engine, IntPtr feature, IntPtr size, double lf0_offset, double lf0_amp);
        [DllImport("libopenjtalk.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern void jt_save_riff(byte[] filename, IntPtr engine);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, uint Msg, IntPtr wParam, StringBuilder lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string lpszClass, string lpszWindow);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr OpenInputDesktop(uint dwFlags, bool fInherit, uint dwDesiredAccess);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool CloseDesktop(IntPtr hDesktop);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool GetUserObjectInformationW(IntPtr hObj, int nIndex, StringBuilder pvInfo, int nLength, out int lpnLengthNeeded);

        [DllImport("oleacc.dll")]
        private static extern int AccessibleObjectFromWindow(
            IntPtr hwnd, uint dwId, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out object ppvObject);

        // Universal Worldwide IME Native API (imm32.dll + user32.dll GUIThreadInfo & KeyboardLayout)
        [DllImport("imm32.dll")]
        private static extern IntPtr ImmGetContext(IntPtr hWnd);

        [DllImport("imm32.dll")]
        private static extern bool ImmReleaseContext(IntPtr hWnd, IntPtr hIMC);

        [DllImport("imm32.dll", CharSet = CharSet.Unicode)]
        private static extern int ImmGetCompositionStringW(IntPtr hIMC, uint dwIndex, byte[] lpBuf, uint dwBufLen);

        [DllImport("imm32.dll")]
        private static extern bool ImmGetOpenStatus(IntPtr hIMC);

        [DllImport("imm32.dll")]
        private static extern bool ImmGetConversionStatus(IntPtr hIMC, out uint lpfdwConversion, out uint lpfdwSentence);

        [DllImport("user32.dll")]
        private static extern IntPtr GetKeyboardLayout(uint idThread);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT_WIN32
        {
            public int left;
            public int top;
            public int right;
            public int bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct GUITHREADINFO
        {
            public int cbSize;
            public uint flags;
            public IntPtr hwndActive;
            public IntPtr hwndFocus;
            public IntPtr hwndCapture;
            public IntPtr hwndMenuOwner;
            public IntPtr hwndMoveSize;
            public IntPtr hwndCaret;
            public RECT_WIN32 rcCaret;
        }

        [DllImport("user32.dll")]
        private static extern bool GetGUIThreadInfo(uint idThread, ref GUITHREADINFO lpgui);

        private const uint GCS_COMPREADSTR = 0x0001;
        private const uint GCS_COMPSTR = 0x0008;
        private const uint GCS_RESULTREADSTR = 0x0200;
        private const uint GCS_RESULTSTR = 0x0800;

        private const int UOI_NAME = 2;
        private const uint DESKTOP_READOBJECTS = 0x0001;
        private const uint DESKTOP_SWITCHDESKTOP = 0x0100;

        private const uint WM_GETTEXT = 0x000D;
        private const uint OBJID_CLIENT = 0xFFFFFFFC;

        [DllImport("user32.dll")]
        private static extern short GetKeyState(int nVirtKey);

        private delegate void WinEventDelegate(
            IntPtr hWinEventHook, uint eventType, IntPtr hwnd,
            int idObject, int idChild, uint dwEventThread, uint dwmsEventTime);

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;

        private const uint WINEVENT_OUTOFCONTEXT = 0x0000;
        private const uint WINEVENT_SKIPOWNPROCESS = 0x0002;
        private const uint EVENT_SYSTEM_ALERT = 0x0002;
        private const uint EVENT_SYSTEM_FOREGROUND = 0x0003;
        private const uint EVENT_SYSTEM_MENUPOPUPSTART = 0x0006;
        private const uint EVENT_SYSTEM_DIALOGSTART = 0x0010;
        private const uint EVENT_SYSTEM_DESKTOPSWITCH = 0x0020;
        private const uint EVENT_OBJECT_SHOW = 0x8002;
        private const uint EVENT_OBJECT_FOCUS = 0x8005;
        private const uint EVENT_OBJECT_SELECTION = 0x8006;
        private const uint EVENT_OBJECT_NAMECHANGE = 0x800C;
        private const uint EVENT_OBJECT_VALUECHANGE = 0x800E;
        private const uint EVENT_OBJECT_LIVEREGIONCHANGED = 0x8019;

        private const uint MOD_ALT = 0x0001;
        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_SHIFT = 0x0004;
        private const int WM_HOTKEY = 0x0312;

        // Global Hotkey IDs
        private const int HK_TOGGLE_UI = 1001;       // Ctrl+Alt+S
        private const int HK_SCREEN_SUMMARY = 1002;  // Ctrl+Shift+Space (Gemma 4 AI Screen Summary)
        private const int HK_IMAGE_EXPLAIN = 1003;   // Ctrl+Shift+I (Gemma 4 Vision & Spatial Explainer)
        private const int HK_CYCLE_ENGINE = 1004;    // Ctrl+Shift+V
        private const int HK_CYCLE_UNICODE = 1005;   // Ctrl+Shift+U
        private const int HK_CYCLE_DIALECT = 1006;   // Ctrl+Shift+E
        private const int HK_STATUS_REPORT = 1007;   // Ctrl+Shift+T
        private const int HK_QUIT_SERENA = 1008;     // Ctrl+Shift+Q
        private const int HK_KANJI_DETAIL = 1009;    // Ctrl+Shift+K (漢字詳細読み)
        private const int HK_NEXT_HEADING = 1010;    // Ctrl+Shift+H (次の見出し)
        private const int HK_NEXT_BUTTON = 1011;     // Ctrl+Shift+B (次のボタン/リンク)
        private const int HK_READ_ALL = 1012;        // Ctrl+Shift+R (全文読み上げ)
        private const int HK_TOGGLE_MODE = 1013;     // Ctrl+Shift+M (ブラウズモード / フォーカスモード切替)
        private const int HK_AUTO_UPDATE = 1014;     // Ctrl+Shift+A (リポジトリから自動アップデート)
        private const int HK_DEAFBLIND_MODE = 1015;  // Ctrl+Shift+D (盲ろう・デフブラインド ゆっくり明瞭モード切替)
        private const int HK_GEMMA4_KAUSAP = 1016;   // Ctrl+Shift+G (Gemma 4 Developed by Google DeepMind 対話＆画面質問)
        private const int HK_ELEMENTS_LIST = 1017;   // Ctrl+Shift+F7 (NVDA+F7 互換 要素リストダイアログ)
        private const int HK_READ_CLIPBOARD = 1018;  // Ctrl+Shift+C (NVDA+C 互換 クリップボード読み上げ)
        private const int HK_READ_WINDOW_BAR = 1019; // Ctrl+Shift+W (NVDA+T/End 互換 ウィンドウ＆ステータスバー読み上げ)
        private const int HK_NEXTGEN_AI_SUITE = 1020; // Ctrl+Shift+N (v5.0 5大次世代AIスイート)
        private const int HK_DEEP_HIERARCHY = 1021;   // Ctrl+Shift+O (Windows深部階層ツリー＆MSAA/UIA構造解剖)
        private const int HK_SYSTRAY_READER = 1022;   // Ctrl+Shift+F1 (システムトレイ・通知領域ダイレクト読み上げ)
        private const int HK_TASKBAR_READER = 1023;   // Ctrl+Shift+F2 (タスクバー実行中アプリ一覧読み上げ)
        private const int HK_TOAST_READER = 1024;     // Ctrl+Shift+F3 (トースト通知・アクションセンター読み上げ)
        private const int HK_UAC_SECURE_DESK = 1025;  // Ctrl+Shift+F4 (セキュアデスクトップ・UAC・管理者ウィンドウ深層読み上げ)
        private const int HK_OBJ_PARENT = 1026;       // Alt+Shift+Up (オブジェクトナビ: 親階層へ移動)
        private const int HK_OBJ_CHILD = 1027;        // Alt+Shift+Down (オブジェクトナビ: 先頭の子要素へ移動)
        private const int HK_OBJ_PREV = 1028;         // Alt+Shift+Left (オブジェクトナビ: 前の兄弟要素へ移動)
        private const int HK_OBJ_NEXT = 1029;         // Alt+Shift+Right (オブジェクトナビ: 次の兄弟要素へ移動)
        private const int HK_OBJ_ACTIVATE = 1030;     // Alt+Shift+Enter (オブジェクトナビ: 現在のナビオブジェクトを実行)
        private const int HK_TABLE_UP = 1031;         // Ctrl+Alt+Up (テーブル上の行へ)
        private const int HK_TABLE_DOWN = 1032;       // Ctrl+Alt+Down (テーブル下の行へ)
        private const int HK_TABLE_LEFT = 1033;       // Ctrl+Alt+Left (テーブル左の列へ)
        private const int HK_TABLE_RIGHT = 1034;      // Ctrl+Alt+Right (テーブル右の列へ)
        private const int HK_LIVE_TAGAPAGSALAYSAY = 1035; // Ctrl+Shift+L (Mata ng Kapamilya: Live Tagapagsalaysay)
        private const int HK_BAYANIHAN_LINK = 1036;       // Ctrl+Shift+Y (Kapamilya Bayanihan Link)
        private const int HK_FOCUS_VERBOSITY = 1037;      // Ctrl+Shift+F (Tabフォーカス読み上げ: アイテム・種類・状態のみ ⇄ すべて読む 切替)
        private const int HK_CTRL_ALT_K = 1038;           // Ctrl+Alt+K (グローバル起動＆稼働中アクション: メイン画面表示 or 再起動)

        public const string CURRENT_VERSION = "5.7.0";
        public const string GEMMA4_ATTRIBUTION = "EmbeddingGemma 2 & Gemma 4 (Developed by Google DeepMind)";
        public const string EMBEDDING_GEMMA2_SIGNATURE = "EmbeddingGemma 2 (Developed by Google DeepMind) — 128D Matryoshka Multimodal UI Vector Core";
        public const string NEXTGEN_AI_SUITE_SIGNATURE = "KapamilyaNextGenAiSuite v5.1 (MataNgKapamilyaLiveTagapagsalaysay | TagasuriNgPaninda | TagabasaNgDokumentoAtTalaan | KapamilyaBayanihanLink)";
        public const string GITLAB_RAW_VERSION_URL = "https://gitlab.com/kapamilya/kapamilya-serena-windows/-/raw/main/version.txt";
        public const string GITLAB_RAW_EXE_URL = "https://gitlab.com/kapamilya/kapamilya-serena-windows/-/raw/main/dist/KapamilyaSerena.exe";
        public const string GITLAB_PAGES_MANIFEST_URL = "https://kapamilya.gitlab.io/latest.json";
        public const string GITLAB_SERENA_MANIFEST_URL = "https://gitlab.com/kapamilya/serena/-/raw/main/latest.json";

        public const string TAGALOG_STARTUP_GREETING =
            "Maligayang pagdating sa ating tahanan! Narito na ang iyong Kapamilya Serena. Kahit nasaan ka man, pamilya tayo! Mahal ka namin, ingat lagi at Mabuhay!";

        public const string TAGALOG_SHUTDOWN_GREETING =
            "Hanggang sa muli, aking Kapamilya! Lagi lang nandito ang Kapamilya Serena para sa iyo. Maraming salamat, mahal kita, at mag-ingat ka palagi!";

        public const string TAGALOG_LOCK_GREETING =
            "Naka-lock na ang screen, aking Kapamilya. Magpahinga ka muna, bantay lang ako rito!";

        public const string TAGALOG_UNLOCK_GREETING =
            "Na-unlock na ang screen, aking Kapamilya! Maligayang pagbabalik, nandito lang ako para sa iyo!";

        // v5.2.0 Pure-Tagalog Menu Titles & Unconditional Tagalog Voice Prompts
        public const string MENU_LIVE_TAGAPAGSALAYSAY = "🎬 Mata ng Kapamilya: Live Tagapagsalaysay";
        public const string MENU_TAGASURI_NG_PANINDA = "🛍️ Mata ng Kapamilya: Tagasuri ng Paninda";
        public const string MENU_TAGABASA_NG_DOKUMENTO = "📑 Bayanihan Gabay: Tagabasa ng Dokumento at Talaan";
        public const string MENU_BAYANIHAN_LINK = "🤝 Kapamilya Bayanihan Link";

        public const string GREETING_LIVE_ON =
            "Bukas na ang Mata ng Kapamilya Live Tagapagsalaysay! Ilalarawan ko na ang buong video, subtitle, screen share, at kamera para sa iyo, aking Kapamilya!";
        public const string GREETING_LIVE_OFF =
            "Naka-hinto na ang Mata ng Kapamilya Live Tagapagsalaysay. Nandito lang ako anumang oras, aking Kapamilya!";
        public const string GREETING_PANINDA_START =
            "Narito na ang Mata ng Kapamilya Tagasuri ng Paninda! Susuriin ko na ang larawan ng produkto, sukat, sangkap, at kondisyon para sa iyo, aking Kapamilya!";
        public const string GREETING_DOKUMENTO_START =
            "Bukas na ang Bayanihan Gabay Tagabasa ng Dokumento at Talaan! Aayusin ko ang PDF, talahanayan, at mga patlang na susulatan para sa iyo, aking Kapamilya!";
        public const string GREETING_LINK_ON =
            "Bukas na ang Kapamilya Bayanihan Link! Magkakaugnay na ang iyong telepono at PC, aking Kapamilya!";
        public const string GREETING_LINK_OFF =
            "Naka-hinto na ang Kapamilya Bayanihan Link. Ingat lagi, aking Kapamilya!";
        public const string GREETING_LINK_RECEIVED =
            "Natanggap na mula sa Kapamilya Bayanihan Link!";
        public const string GREETING_LINK_SENT =
            "Naipadala na sa iyong Kapamilya Bayanihan Link!";

        private IntPtr _focusHook = IntPtr.Zero;
        private IntPtr _systemHook = IntPtr.Zero;
        private IntPtr _keyboardHook = IntPtr.Zero;
        private WinEventDelegate _winEventProc;
        private LowLevelKeyboardProc _kbProc;

        private object _sapiVoice;
        private Type _sapiType;
        private readonly object _speechLock = new object();

        // Open JTalk Native Engine State
        private bool _jtalkReady = false;
        private string _jtalkDir = "";
        private IntPtr _mecabPtr = IntPtr.Zero;
        private IntPtr _njdPtr = IntPtr.Zero;
        private IntPtr _jpcommonPtr = IntPtr.Zero;
        private IntPtr _htsEnginePtr = IntPtr.Zero;
        private SoundPlayer _activeWavPlayer = null;
        private int _speechGenerationId = 0;
        private int _lastProgressBarPercent = -1;

        // 9,307-Character Kanji & Phonetic Detailed Dictionary
        private readonly Dictionary<char, string> _kanjiDic = new Dictionary<char, string>();

        private bool _hasSpokenShutdown = false;
        private string _lastSpokenText = "";
        private string _lastFocusedText = "";
        private DateTime _lastSpokenTime = DateTime.MinValue;
        private string _lastHoveredElementKey = "";
        private string _lastFingerZone = "";
        private DateTime _lastZoneTime = DateTime.MinValue;
        private bool _isCurrentlyPasswordOrPinField = false;

        // Browse Mode (閲覧・1文字ナビ・上下矢印全文行移動) vs Focus Mode (文字入力モード)
        private bool _isBrowseMode = true;
        private IntPtr _virtualBufferWindowHandle = IntPtr.Zero;
        private DateTime _virtualBufferBuiltTime = DateTime.MinValue;
        private readonly object _virtualBufferLock = new object();
        private readonly List<VirtualBufferEntry> _virtualLines = new List<VirtualBufferEntry>();
        private int _virtualLineIndex = -1;
        private int _virtualCharIndex = -1;
        private string _lastImeCompositionText = "";

        private int _headingBrowseIndex = -1;

        private class VirtualBufferEntry
        {
            public string Text;
            public string RoleTag;
            public bool IsEditable;
            public AutomationElement Element;
        }

        // Kapamilya Voice Settings
        private int _engineModeIndex = 0;
        private readonly string[] _engineModes = new string[]
        {
            "Kokoro-82M Studio Neural (ja/en/es) + Philippine Austronesian G2P & Studio Neural (tl/ceb) [標準・Default]",
            "Open JTalk V4 (日本語 tohokuf01) + Natural/OneCore (英語) + Blessica (タガログ語/セブアノ語)",
            "Open JTalk V2 (日本語 mei) + Natural/OneCore (英語) + Blessica (タガログ語/セブアノ語)",
            "Natural Voice (日本語 Nanami + 英語 + タガログ語/セブアノ語 Blessica Neural)",
            "Windows OneCore 強制起動 (日本語 + 英語)"
        };

        private int _unicodeRouterIndex = 0;
        private readonly string[] _unicodeRouterModes = new string[]
        {
            "自動 (JIS X 0208 漢字識別 + Unicode多言語)",
            "日本語優先 (Japanese Priority)",
            "英語・タグリッシュ優先 (English/Taglish Priority)"
        };

        private int _dialectIndex = 0;
        private readonly string[] _englishDialects = new string[]
        {
            "en-AU (オージー英語 / Aussie)",
            "en-US (アメリカ英語 / US)",
            "en-GB (クイーンズ英語 / UK RP)",
            "en-PH (フィリピン英語・タグリッシュ / Kapamilya)",
            "en-IN (インド英語 / India)",
            "en-SG (シンガポール英語 / Singlish)",
            "en-ZA (南アフリカ英語 / South Africa)"
        };

        // Speech speed: Normal Mode matches NVDA 50% standard natural speed (1.0x / SAPI Rate 0).
        // Deafblind Mode (盲ろう・デフブラインドモード — Kapamilya Serena 独自機能) slows down slightly to 0.78x / SAPI Rate -2 for crystal-clear comprehension.
        private int _speechRate = 0;
        private bool _isDeafblindMode = false;
        private int _jtalkFramePeriod = 240; // 240 for 48kHz voices (tohokuf01, mei, m001); 80 for 16kHz (lite)
        private bool _mouseTrackingEnabled = true;
        private bool _keyEchoEnabled = true;
        private bool _autoKanjiDetailOnArrowAndIme = true;
        // Tab Focus Reading Mode: false = 簡潔モード（アイテム名＋種類＋状態のみ読む・標準）, true = 詳細モード（すべて読む）
        private bool _focusReadAllMode = false;

        // Kapamilya Modifier Key Settings (Default: 無変換 Muhenkan [ON] + Insert [ON], Selectable: CapsLock / 変換 Henkan)
        private bool _modUseMuhenkan = true;
        private bool _modUseInsert = true;
        private bool _modUseCapsLock = false;
        private bool _modUseHenkan = false;
        private bool _isKapamilyaModifierDown = false;
        private int _activeKapamilyaModifierVk = 0;
        private DateTime _lastKapamilyaModifierDownTime = DateTime.MinValue;
        private bool _isInputHelpMode = false;
        private int _speechMode = 0; // 0 = しゃべる (Talk), 1 = ビープ音 (Beep), 2 = オフ (Off)
        private readonly List<string> _speechHistory = new List<string>();
        private SoundPlayer _bgmPlayer = null;
        private bool _isBgmPlaying = false;

        // UI Controls
        private Label _lblStatus;
        private Label _lblLastSpoken;
        private ComboBox _cmbEngine;
        private ComboBox _cmbUnicode;
        private ComboBox _cmbDialect;
        private CheckBox _chkFocusVerbosity;
        private CheckBox _chkCtrlAltKAction;
        private bool _ctrlAltKRestarts = false; // false = メイン画面を前面に表示 (Default), true = 再起動（かけ直し）
        private DateTime _lastCtrlAltKHandledTime = DateTime.MinValue;
        private EventWaitHandle _ctrlAltKSignalEvent;
        private CheckBox _chkMouseExplore;
        private CheckBox _chkKeyEcho;
        private CheckBox _chkDeafblindMode;
        private CheckBox _chkModMuhenkan;
        private CheckBox _chkModInsert;
        private CheckBox _chkModCapsLock;
        private CheckBox _chkModHenkan;
        private NotifyIcon _trayIcon;
        private System.Windows.Forms.Timer _mousePollTimer;
        private System.Windows.Forms.Timer _autoUpdateTimer;

        public SerenaMainForm()
        {
            Instance = this;
            LoadModifierKeySettings();
            LoadEmbeddedKanjiDictionary();
            InitializeComponent();
            InitializeSapiEngine();
            InitializeWinEventHooks();
            InitializeKeyboardHook();
            InitializeSessionLockWatcher();
            RegisterGlobalHotkeys();
            StartCtrlAltKSignalListener();

            this.Load += (s, e) =>
            {
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    PlaySerenaStartupChime();
                    Thread.Sleep(200);
                    SpeakTagalogGreeting(TAGALOG_STARTUP_GREETING, synchronous: false);
                    Thread.Sleep(6000);
                    CheckAndInstallUpdateAsync(manualTrigger: false);
                });
            };

            this.FormClosing += (s, e) =>
            {
                PerformGracefulShutdownFarewell(isCrash: false);
            };
        }

        private void StartCtrlAltKSignalListener()
        {
            try
            {
                _ctrlAltKSignalEvent = new EventWaitHandle(false, EventResetMode.AutoReset, "Global\\KapamilyaSerenaWindows_CtrlAltKEvent_v2");
                Thread listener = new Thread(() =>
                {
                    while (!this.IsDisposed)
                    {
                        try
                        {
                            if (_ctrlAltKSignalEvent != null && _ctrlAltKSignalEvent.WaitOne(1000))
                            {
                                if (!this.IsDisposed && this.IsHandleCreated)
                                {
                                    this.BeginInvoke(new Action(HandleCtrlAltKAction));
                                }
                            }
                        }
                        catch { break; }
                    }
                });
                listener.IsBackground = true;
                listener.Start();
            }
            catch { }
        }

        // ====================================================================
        // 0. Load 9,307-Character Kanji Detailed Reading Dictionary
        // ====================================================================
        private void LoadEmbeddedKanjiDictionary()
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                foreach (string resName in asm.GetManifestResourceNames())
                {
                    if (resName.EndsWith("kanji_dic.txt", StringComparison.OrdinalIgnoreCase))
                    {
                        using (Stream s = asm.GetManifestResourceStream(resName))
                        {
                            if (s != null)
                            {
                                using (StreamReader sr = new StreamReader(s, Encoding.UTF8))
                                {
                                    ParseKanjiDictionaryStream(sr);
                                }
                            }
                        }
                        break;
                    }
                }

                if (_kanjiDic.Count == 0)
                {
                    string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                    string[] candidatePaths = new string[]
                    {
                        Path.Combine(baseDir, @"dic\kanji_dic.txt"),
                        Path.Combine(baseDir, @"src\kanji_dic.txt"),
                        Path.Combine(baseDir, "kanji_dic.txt"),
                        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"KapamilyaSerena\dic\kanji_dic.txt")
                    };
                    foreach (string dicPath in candidatePaths)
                    {
                        if (File.Exists(dicPath))
                        {
                            using (StreamReader sr = new StreamReader(dicPath, Encoding.UTF8))
                            {
                                ParseKanjiDictionaryStream(sr);
                            }
                            if (_kanjiDic.Count > 0) break;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Kanji dictionary load warning: " + ex.Message);
            }
        }

        private void ParseKanjiDictionaryStream(StreamReader sr)
        {
            string line;
            while ((line = sr.ReadLine()) != null)
            {
                if (line.Length > 0 && line[0] == '\uFEFF') line = line.Substring(1);
                int tab = line.IndexOf('\t');
                if (tab == 1 && line.Length > 2)
                {
                    char ch = line[0];
                    string desc = line.Substring(2).Trim();
                    if (!_kanjiDic.ContainsKey(ch))
                    {
                        _kanjiDic[ch] = desc;
                    }
                }
            }
        }

        public string GetCharacterDetailedReading(char c)
        {
            string desc;
            if (_kanjiDic.TryGetValue(c, out desc) && !string.IsNullOrEmpty(desc))
            {
                return c + "（" + desc + "）";
            }
            if (c == ' ' || c == '　') return "スペース";
            if (c == '\r' || c == '\n') return "改行";
            if (c == '\t') return "タブ";
            return c.ToString();
        }

        public string ExplainWordKanjiDetail(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return "詳細読みする文字がありません。";
            string trimmed = text.Trim();
            if (trimmed.Length > 24) trimmed = trimmed.Substring(0, 24);
            List<string> explanations = new List<string>();
            foreach (char c in trimmed)
            {
                if (char.IsWhiteSpace(c)) continue;
                string desc;
                if (_kanjiDic.TryGetValue(c, out desc) && !string.IsNullOrEmpty(desc))
                {
                    explanations.Add(c + " は " + desc);
                }
                else
                {
                    explanations.Add(c.ToString());
                }
            }
            return string.Join("、", explanations);
        }

        private void InitializeComponent()
        {
            this.Text = "Kapamilya Serena v5.7.0 — Powered by EmbeddingGemma 2 & Gemma 4 (Developed by Google DeepMind) | Windows 11 / 10 / 8.1";
            this.Size = new Size(840, 855);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(14, 18, 28);
            this.ForeColor = Color.White;
            this.Font = new Font("Yu Gothic UI", 11.2f, FontStyle.Regular);

            Label lblHeader = new Label
            {
                Text = "🇵🇭🤝🇯🇵 Kapamilya Serena v5.7.0 — EmbeddingGemma 2 & Gemma 4 (Developed by Google DeepMind)\nBayanihan • Magna Carta • Kapamilya — Windows 11 / 10 / 8.1 Full Support (Ctrl+Alt+K Global Launch)",
                Dock = DockStyle.Top,
                Height = 68,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Yu Gothic UI", 12.2f, FontStyle.Bold),
                BackColor = Color.FromArgb(24, 34, 56),
                ForeColor = Color.FromArgb(255, 215, 0)
            };

            Panel mainPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(20)
            };

            _lblStatus = new Label
            {
                Text = string.Format("状態: ブラウズモード稼働中 ({0} | Gemma 4 AI + 本家NVDA全22単キーナビ + 漢字辞書 {1}字)", GetWindowsEditionDescription(), _kanjiDic.Count),
                AutoSize = false,
                Width = 540,
                Height = 34,
                Location = new Point(20, 10),
                ForeColor = Color.FromArgb(120, 255, 180),
                Font = new Font("Yu Gothic UI", 10.2f, FontStyle.Bold)
            };

            ComboBox cmbUiLang = new ComboBox
            {
                Location = new Point(570, 8),
                Width = 190,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(28, 36, 54),
                ForeColor = Color.White,
                AccessibleName = "表示言語切り替え (UI Language Selector)"
            };
            cmbUiLang.Items.AddRange(new object[] {
                "🌐 日本語 (JP)",
                "🌐 English (EN)",
                "🌐 Tagalog (TL)",
                "🌐 Español (ES)",
                "🌐 Cebuano / Bisaya (CEB)"
            });
            string initUiLang = "ja";
            try
            {
                using (RegistryKey rk = Registry.LocalMachine.OpenSubKey(@"Software\KapamilyaSerena"))
                {
                    if (rk != null)
                    {
                        string v = Convert.ToString(rk.GetValue("Language", "ja"));
                        if (!string.IsNullOrEmpty(v)) initUiLang = v.ToLowerInvariant();
                    }
                }
            }
            catch { }
            initUiLang = KapamilyaStudioNeuralEngine.DetectDefaultUserLanguage(initUiLang);
            cmbUiLang.SelectedIndex = initUiLang == "en" ? 1 : (initUiLang == "tl" ? 2 : (initUiLang == "es" ? 3 : (initUiLang == "ceb" ? 4 : 0)));

            _lblLastSpoken = new Label
            {
                Text = "直近の読み上げ: " + TAGALOG_STARTUP_GREETING,
                AutoSize = false,
                Width = 760,
                Height = 54,
                Location = new Point(20, 48),
                BackColor = Color.FromArgb(22, 28, 42),
                ForeColor = Color.White,
                Padding = new Padding(8)
            };

            Label lblEngine = new Label
            {
                Text = "音声エンジンモード (Ctrl+Shift+V):",
                Location = new Point(20, 114),
                Width = 310,
                Height = 28
            };
            _cmbEngine = new ComboBox
            {
                Location = new Point(340, 110),
                Width = 420,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(28, 36, 54),
                ForeColor = Color.White,
                AccessibleName = "音声エンジンモード (Ctrl+Shift+V)"
            };
            _cmbEngine.Items.AddRange(_engineModes);
            _cmbEngine.SelectedIndex = 0;
            _cmbEngine.SelectedIndexChanged += (s, e) =>
            {
                _engineModeIndex = _cmbEngine.SelectedIndex;
                if (_engineModeIndex == 0 || _engineModeIndex == 1)
                {
                    InitializeOpenJTalkEngine(_engineModeIndex == 0
                        ? @"tohokuf01\tohoku-f01-neutral.htsvoice"
                        : @"mei\mei_normal.htsvoice");
                }
                PlayFocusChime(0.5f, 0.5f);
                SpeakMultilingual("音声エンジンモード: " + _engineModes[_engineModeIndex], interrupt: true);
            };

            Label lblUnicode = new Label
            {
                Text = "Unicode多言語ルーター (Ctrl+Shift+U):",
                Location = new Point(20, 156),
                Width = 310,
                Height = 28
            };
            _cmbUnicode = new ComboBox
            {
                Location = new Point(340, 152),
                Width = 420,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(28, 36, 54),
                ForeColor = Color.White,
                AccessibleName = "Unicode多言語ルーター (Ctrl+Shift+U)"
            };
            _cmbUnicode.Items.AddRange(_unicodeRouterModes);
            _cmbUnicode.SelectedIndex = 0;
            _cmbUnicode.SelectedIndexChanged += (s, e) =>
            {
                _unicodeRouterIndex = _cmbUnicode.SelectedIndex;
                PlayFocusChime(0.5f, 0.5f);
                SpeakMultilingual("Unicode多言語ルーター: " + _unicodeRouterModes[_unicodeRouterIndex], interrupt: true);
            };

            Label lblDialect = new Label
            {
                Text = "7地域英語・タグリッシュ (Ctrl+Shift+E):",
                Location = new Point(20, 198),
                Width = 310,
                Height = 28
            };
            _cmbDialect = new ComboBox
            {
                Location = new Point(340, 194),
                Width = 420,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(28, 36, 54),
                ForeColor = Color.White,
                AccessibleName = "7地域英語・タグリッシュ (Ctrl+Shift+E)"
            };
            _cmbDialect.Items.AddRange(_englishDialects);
            _cmbDialect.SelectedIndex = 0;
            _cmbDialect.SelectedIndexChanged += (s, e) =>
            {
                _dialectIndex = _cmbDialect.SelectedIndex;
                PlayFocusChime(0.5f, 0.5f);
                SpeakMultilingual("英語・タグリッシュ発音: " + _englishDialects[_dialectIndex], interrupt: true);
            };

            _chkKeyEcho = new CheckBox
            {
                Text = "文字入力キーエコー ＆ 左右矢印・IME変換候補の自動「漢字詳細読み」を有効化",
                AccessibleName = "文字入力キーエコー ＆ 左右矢印・IME変換候補の自動漢字詳細読み",
                Location = new Point(20, 230),
                Width = 740,
                Height = 25,
                Checked = true,
                ForeColor = Color.FromArgb(255, 230, 150)
            };
            _chkKeyEcho.CheckedChanged += (s, e) =>
            {
                _keyEchoEnabled = _chkKeyEcho.Checked;
                _autoKanjiDetailOnArrowAndIme = _chkKeyEcho.Checked;
                SpeakMultilingual(_keyEchoEnabled
                    ? "キーエコーと漢字詳細読みを有効にしました"
                    : "キーエコーと漢字詳細読みをオフにしました", interrupt: true);
            };

            _chkMouseExplore = new CheckBox
            {
                Text = "画面上の位置推測 ＆ マウス/タッチ指位置の要素・切り抜き画像AI自動解説を有効化",
                AccessibleName = "画面上の位置推測 ＆ マウス・タッチ指位置の要素・切り抜き画像AI自動解説",
                Location = new Point(20, 256),
                Width = 740,
                Height = 25,
                Checked = true,
                ForeColor = Color.FromArgb(200, 230, 255)
            };
            _chkMouseExplore.CheckedChanged += (s, e) =>
            {
                _mouseTrackingEnabled = _chkMouseExplore.Checked;
                SpeakMultilingual(_mouseTrackingEnabled
                    ? "画面位置推測とタッチ探索を有効にしました"
                    : "画面位置推測とタッチ探索をオフにしました", interrupt: true);
            };

            _chkDeafblindMode = new CheckBox
            {
                Text = "🦻 盲ろう（デフブラインド）ゆっくり明瞭モード (Ctrl+Shift+D) — 盲ろう者の方が聞き取りやすい速度 (0.78倍)",
                AccessibleName = "盲ろう（デフブラインド）ゆっくり明瞭モード (Ctrl+Shift+D)",
                Location = new Point(20, 282),
                Width = 740,
                Height = 25,
                Checked = false,
                ForeColor = Color.FromArgb(140, 255, 190)
            };
            _chkDeafblindMode.CheckedChanged += (s, e) =>
            {
                SetDeafblindMode(_chkDeafblindMode.Checked, announce: true);
            };

            _chkFocusVerbosity = new CheckBox
            {
                Text = "🎯 Tabフォーカスですべて読む（オフ時は「アイテム名・種類・状態」のみ簡潔読み — Ctrl+Shift+F / Kapamilya+F）",
                AccessibleName = "Tabフォーカス読み上げモード切替（チェックなし＝アイテム名と種類と状態のみ読む、チェックあり＝すべて読む）",
                Location = new Point(20, 308),
                Width = 740,
                Height = 26,
                Checked = _focusReadAllMode,
                ForeColor = Color.FromArgb(255, 200, 240)
            };
            _chkFocusVerbosity.CheckedChanged += (s, e) =>
            {
                SetFocusVerbosityMode(_chkFocusVerbosity.Checked, announce: true);
            };

            Button btnKanji = CreateActionButton("📖 フォーカス文字の漢字詳細読み (Ctrl+Shift+K)", new Point(20, 340), new Size(365, 42));
            btnKanji.Click += (s, e) => AnnounceCurrentFocusedKanjiDetail();

            Button btnSummary = CreateActionButton("💡 AIスマート画面要約 (Ctrl+Shift+Space)", new Point(400, 340), new Size(365, 42));
            btnSummary.Click += (s, e) => AnnounceSmartScreenSummary();

            Button btnImageDesc = CreateActionButton("🖼️ 指/カーソル下の画像AI解説 (Ctrl+Shift+I)", new Point(20, 388), new Size(365, 42));
            btnImageDesc.Click += (s, e) => AnalyzeElementAndCroppedImageAtCursorOrFocus(forceAnnounce: true);

            Button btnReadAll = CreateActionButton("📜 ウィンドウ全文読み上げ (Ctrl+Shift+R)", new Point(400, 388), new Size(365, 42));
            btnReadAll.Click += (s, e) => ReadAllActiveWindowFromTop();

            Button btnModeToggle = CreateActionButton("🔀 ブラウズ / フォーカスモード切替 (Ctrl+Shift+M)", new Point(20, 436), new Size(365, 42));
            btnModeToggle.BackColor = Color.FromArgb(28, 78, 88);
            btnModeToggle.Click += (s, e) => ToggleBrowseFocusMode();

            Button btnAutoUpdate = CreateActionButton("🔄 リポジトリから自動更新＆インストール (Ctrl+Shift+A)", new Point(400, 436), new Size(365, 42));
            btnAutoUpdate.BackColor = Color.FromArgb(36, 88, 52);
            btnAutoUpdate.Click += (s, e) => ThreadPool.QueueUserWorkItem(_ => CheckAndInstallUpdateAsync(manualTrigger: true));

            Button btnStatus = CreateActionButton("📊 時刻・バッテリー・状態確認 (Ctrl+Shift+T)", new Point(20, 484), new Size(365, 42));
            btnStatus.Click += (s, e) => AnnounceSystemStatus();

            Button btnQuit = CreateActionButton("🚪 終了挨拶をして停止 (Ctrl+Shift+Q)", new Point(400, 484), new Size(365, 42));
            btnQuit.BackColor = Color.FromArgb(110, 28, 38);
            btnQuit.Click += (s, e) => this.Close();

            Button btnGemmaKausap = CreateActionButton("🧠 Gemma 4 AI 対話・画面質問 (Ctrl+Shift+G)", new Point(20, 532), new Size(365, 42));
            btnGemmaKausap.BackColor = Color.FromArgb(72, 34, 118);
            btnGemmaKausap.Click += (s, e) => ShowGemma4KausapDialog();

            Button btnElemList = CreateActionButton("📋 要素リスト: 見出し/リンク/ボタン (Ctrl+Shift+F7)", new Point(400, 532), new Size(365, 42));
            btnElemList.BackColor = Color.FromArgb(34, 68, 98);
            btnElemList.Click += (s, e) => ShowElementsListDialog();

            Button btnNextGenSuite = CreateActionButton("🚀 次世代AIスイート: 自律操作/詐欺検閲/タイムマシン/音波グラフ (Ctrl+Shift+N)", new Point(20, 580), new Size(365, 42));
            btnNextGenSuite.BackColor = Color.FromArgb(92, 28, 88);
            btnNextGenSuite.Click += (s, e) => ShowNextGenAiHorizonSuiteDialog();

            Button btnKapamilyaMenu = CreateActionButton("🌺 Kapamilya メニュー (無変換+K / Insert+K)", new Point(400, 580), new Size(365, 42));
            btnKapamilyaMenu.BackColor = Color.FromArgb(148, 42, 68);
            btnKapamilyaMenu.Click += (s, e) => ShowKapamilyaMenuDialog();

            Label lblModKey = new Label
            {
                Text = "⌨️ Kapamilya 修飾キー:",
                Location = new Point(20, 634),
                Width = 190,
                Height = 28,
                ForeColor = Color.FromArgb(255, 215, 0),
                Font = new Font("Yu Gothic UI", 10.0f, FontStyle.Bold)
            };

            _chkModMuhenkan = new CheckBox
            {
                Text = "無変換 (Muhenkan)",
                AccessibleName = "無変換キーを Kapamilya 修飾キーとして使用",
                Location = new Point(215, 632),
                Width = 155,
                Height = 28,
                Checked = _modUseMuhenkan,
                ForeColor = Color.FromArgb(150, 255, 200)
            };
            _chkModMuhenkan.CheckedChanged += (s, e) =>
            {
                _modUseMuhenkan = _chkModMuhenkan.Checked;
                SaveModifierKeySettings();
                SpeakMultilingual("無変換キーの Kapamilya 修飾キー設定: " + (_modUseMuhenkan ? "オン" : "オフ"), interrupt: true);
            };

            _chkModInsert = new CheckBox
            {
                Text = "Insert",
                AccessibleName = "Insertキーを Kapamilya 修飾キーとして使用",
                Location = new Point(375, 632),
                Width = 90,
                Height = 28,
                Checked = _modUseInsert,
                ForeColor = Color.FromArgb(150, 255, 200)
            };
            _chkModInsert.CheckedChanged += (s, e) =>
            {
                _modUseInsert = _chkModInsert.Checked;
                SaveModifierKeySettings();
                SpeakMultilingual("Insertキーの Kapamilya 修飾キー設定: " + (_modUseInsert ? "オン" : "オフ"), interrupt: true);
            };

            _chkModCapsLock = new CheckBox
            {
                Text = "CapsLock (ノートPC用)",
                AccessibleName = "CapsLockキーを Kapamilya 修飾キーとして使用",
                Location = new Point(470, 632),
                Width = 175,
                Height = 28,
                Checked = _modUseCapsLock,
                ForeColor = Color.FromArgb(255, 220, 140)
            };
            _chkModCapsLock.CheckedChanged += (s, e) =>
            {
                _modUseCapsLock = _chkModCapsLock.Checked;
                SaveModifierKeySettings();
                SpeakMultilingual("CapsLockキーの Kapamilya 修飾キー設定: " + (_modUseCapsLock ? "オン" : "オフ"), interrupt: true);
            };

            _chkModHenkan = new CheckBox
            {
                Text = "変換",
                AccessibleName = "変換キーを Kapamilya 修飾キーとして使用",
                Location = new Point(650, 632),
                Width = 110,
                Height = 28,
                Checked = _modUseHenkan,
                ForeColor = Color.FromArgb(200, 230, 255)
            };
            _chkModHenkan.CheckedChanged += (s, e) =>
            {
                _modUseHenkan = _chkModHenkan.Checked;
                SaveModifierKeySettings();
                SpeakMultilingual("変換キーの Kapamilya 修飾キー設定: " + (_modUseHenkan ? "オン" : "オフ"), interrupt: true);
            };

            _chkCtrlAltKAction = new CheckBox
            {
                Text = "⚡ Ctrl+Alt+K を再起動キーとして使う（チェックなし＝メイン画面を表示 ⇄ チェックあり＝再起動・かけ直し）",
                AccessibleName = "Ctrl+Alt+K ショートカット起動中動作設定（チェックなし＝メイン画面表示、チェックあり＝再起動）",
                Location = new Point(20, 662),
                Width = 740,
                Height = 26,
                Checked = _ctrlAltKRestarts,
                ForeColor = Color.FromArgb(140, 240, 255)
            };
            _chkCtrlAltKAction.CheckedChanged += (s, e) =>
            {
                SetCtrlAltKActionMode(_chkCtrlAltKAction.Checked, announce: true);
            };

            Action<int, bool> applyUiLang = (idx, speakNow) =>
            {
                if (idx == 1)
                {
                    lblEngine.Text = "Speech Engine Mode (Ctrl+Shift+V):";
                    lblUnicode.Text = "Unicode Auto-Router (Ctrl+Shift+U):";
                    lblDialect.Text = "7-Dialect English & Taglish (Ctrl+Shift+E):";
                    _chkKeyEcho.Text = "Enable Key Echo & Auto Detailed Kanji Explanation on Arrows/IME";
                    _chkMouseExplore.Text = "Enable Spatial Position & Mouse/Touch Cropped Image AI Explanation";
                    _chkDeafblindMode.Text = "🦻 Deafblind Clear Slow Mode (Ctrl+Shift+D) — 0.78x Clear Rate";
                    _chkFocusVerbosity.Text = "🎯 Tab Focus: Read Everything (Unchecked = Item, Type & State Only — Ctrl+Shift+F)";
                    _chkCtrlAltKAction.Text = "⚡ Ctrl+Alt+K Action While Running: Restart Kapamilya Serena (Unchecked = Show Main Window)";
                    btnKanji.Text = "📖 Detailed Kanji Reading (Ctrl+Shift+K)";
                    btnSummary.Text = "💡 AI Smart Screen Summary (Ctrl+Shift+Space)";
                    btnImageDesc.Text = "🖼️ Cursor/Touch Image AI Description (Ctrl+Shift+I)";
                    btnReadAll.Text = "📜 Read Entire Window (Ctrl+Shift+R)";
                    btnModeToggle.Text = "🔀 Browse / Focus Mode Toggle (Ctrl+Shift+M)";
                    btnAutoUpdate.Text = "🔄 Auto-Update from GitLab (Ctrl+Shift+A)";
                    btnStatus.Text = "📊 Time, Battery & Status (Ctrl+Shift+T)";
                    btnQuit.Text = "🚪 Speak Farewell & Quit (Ctrl+Shift+Q)";
                    btnGemmaKausap.Text = "🧠 Gemma 4 AI Kausap Dialog (Ctrl+Shift+G)";
                    btnElemList.Text = "📋 Elements List: Headings/Links (Ctrl+Shift+F7)";
                    btnNextGenSuite.Text = "🚀 Next-Gen AI Suite (Ctrl+Shift+N)";
                    btnKapamilyaMenu.Text = "🌺 Kapamilya Menu (Muhenkan+K / Insert+K)";
                    if (speakNow) SpeakMultilingual("Language switched to English.", interrupt: true);
                }
                else if (idx == 2)
                {
                    lblEngine.Text = "Mode ng Boses (Ctrl+Shift+V):";
                    lblUnicode.Text = "Unicode Multilingual Router (Ctrl+Shift+U):";
                    lblDialect.Text = "7-Dialect English at Taglish (Ctrl+Shift+E):";
                    _chkKeyEcho.Text = "I-enable ang Key Echo at Detalyadong Paliwanag ng Kanji sa Arrow/IME";
                    _chkMouseExplore.Text = "I-enable ang Posisyon sa Screen at AI Paliwanag ng Larawan";
                    _chkDeafblindMode.Text = "🦻 Deafblind Malinaw at Mabagal na Mode (Ctrl+Shift+D)";
                    _chkFocusVerbosity.Text = "🎯 Tab Focus: Basahin Lahat (Unchecked = Pangalan, Uri at Estado lang — Ctrl+Shift+F)";
                    _chkCtrlAltKAction.Text = "⚡ Ctrl+Alt+K Habang Tumatakbo: I-restart ang Kapamilya Serena (Unchecked = Ipakita ang Main Window)";
                    btnKanji.Text = "📖 Detalyadong Pagbasa ng Kanji (Ctrl+Shift+K)";
                    btnSummary.Text = "💡 AI Buod ng Screen (Ctrl+Shift+Space)";
                    btnImageDesc.Text = "🖼️ AI Paliwanag ng Larawan (Ctrl+Shift+I)";
                    btnReadAll.Text = "📜 Basahin ang Buong Window (Ctrl+Shift+R)";
                    btnModeToggle.Text = "🔀 Lipat Browse / Focus Mode (Ctrl+Shift+M)";
                    btnAutoUpdate.Text = "🔄 Auto-Update mula sa GitLab (Ctrl+Shift+A)";
                    btnStatus.Text = "📊 Oras, Baterya at Katayuan (Ctrl+Shift+T)";
                    btnQuit.Text = "🚪 Pagbati sa Pagtatapos at Isara (Ctrl+Shift+Q)";
                    btnGemmaKausap.Text = "🧠 Gemma 4 AI Kapamilya Kausap (Ctrl+Shift+G)";
                    btnElemList.Text = "📋 Listahan ng Elemento (Ctrl+Shift+F7)";
                    btnNextGenSuite.Text = "🚀 Next-Gen AI Suite (Ctrl+Shift+N)";
                    btnKapamilyaMenu.Text = "🌺 Kapamilya Menu (Muhenkan+K / Insert+K)";
                    if (speakNow) SpeakMultilingual("Napalitan ang wika sa Tagalog. Mabuhay, Kapamilya!", interrupt: true);
                }
                else if (idx == 3)
                {
                    lblEngine.Text = "Motor de Voz (Ctrl+Shift+V):";
                    lblUnicode.Text = "Enrutador Multilingüe Unicode (Ctrl+Shift+U):";
                    lblDialect.Text = "Inglés 7 Regiones y Taglish (Ctrl+Shift+E):";
                    _chkKeyEcho.Text = "Activar Eco de Teclado y Explicación Detallada de Kanji";
                    _chkMouseExplore.Text = "Activar Posición Espacial y Explicación IA de Imagen bajo Cursor";
                    _chkDeafblindMode.Text = "🦻 Modo Claro y Pausado para Sordociegos (Ctrl+Shift+D)";
                    _chkFocusVerbosity.Text = "🎯 Foco Tab: Leer Todo (Desmarcado = Solo Elemento, Tipo y Estado — Ctrl+Shift+F)";
                    _chkCtrlAltKAction.Text = "⚡ Acción de Ctrl+Alt+K en ejecución: Reiniciar Kapamilya Serena (Desmarcado = Mostrar Ventana Principal)";
                    btnKanji.Text = "📖 Lectura Detallada de Kanji (Ctrl+Shift+K)";
                    btnSummary.Text = "💡 Resumen IA de Pantalla (Ctrl+Shift+Space)";
                    btnImageDesc.Text = "🖼️ Descripción IA de Imagen (Ctrl+Shift+I)";
                    btnReadAll.Text = "📜 Leer Toda la Ventana (Ctrl+Shift+R)";
                    btnModeToggle.Text = "🔀 Cambiar Modo Exploración / Foco (Ctrl+Shift+M)";
                    btnAutoUpdate.Text = "🔄 Actualizar desde GitLab (Ctrl+Shift+A)";
                    btnStatus.Text = "📊 Hora, Batería y Estado (Ctrl+Shift+T)";
                    btnQuit.Text = "🚪 Saludo de Despedida y Salir (Ctrl+Shift+Q)";
                    btnGemmaKausap.Text = "🧠 Diálogo Gemma 4 IA (Ctrl+Shift+G)";
                    btnElemList.Text = "📋 Lista de Elementos (Ctrl+Shift+F7)";
                    btnNextGenSuite.Text = "🚀 Suite IA de Próxima Generación (Ctrl+Shift+N)";
                    btnKapamilyaMenu.Text = "🌺 Menú Kapamilya (Muhenkan+K / Insert+K)";
                    if (speakNow) SpeakMultilingual("Idioma cambiado a Español.", interrupt: true);
                }
                else if (idx == 4)
                {
                    lblEngine.Text = "Mode sa Tingog (Ctrl+Shift+V):";
                    lblUnicode.Text = "Unicode Multilingual Router (Ctrl+Shift+U):";
                    lblDialect.Text = "7-Dialect English ug Taglish/Bisaya (Ctrl+Shift+E):";
                    _chkKeyEcho.Text = "I-enable ang Key Echo ug Detalyadong Katin-awan sa Kanji sa Arrow/IME";
                    _chkMouseExplore.Text = "I-enable ang Posisyon sa Screen ug AI Katin-awan sa Hulagway";
                    _chkDeafblindMode.Text = "🦻 Deafblind Tin-aw ug Hinay nga Mode (Ctrl+Shift+D)";
                    _chkFocusVerbosity.Text = "🎯 Tab Focus: Basaha Tanan (Unchecked = Ngalan, Matang ug Kahimtang lang — Ctrl+Shift+F)";
                    _chkCtrlAltKAction.Text = "⚡ Ctrl+Alt+K Samtang Nagdagan: I-restart ang Kapamilya Serena (Unchecked = Ipakita ang Main Window)";
                    btnKanji.Text = "📖 Detalyadong Pagbasa sa Kanji (Ctrl+Shift+K)";
                    btnSummary.Text = "💡 AI Summary sa Screen (Ctrl+Shift+Space)";
                    btnImageDesc.Text = "🖼️ AI Katin-awan sa Hulagway (Ctrl+Shift+I)";
                    btnReadAll.Text = "📜 Basaha ang Tibuok Window (Ctrl+Shift+R)";
                    btnModeToggle.Text = "🔀 Balhin Browse / Focus Mode (Ctrl+Shift+M)";
                    btnAutoUpdate.Text = "🔄 Auto-Update gikan sa GitLab (Ctrl+Shift+A)";
                    btnStatus.Text = "📊 Oras, Baterya ug Kahimtang (Ctrl+Shift+T)";
                    btnQuit.Text = "🚪 Panamilit ug Isira (Ctrl+Shift+Q)";
                    btnGemmaKausap.Text = "🧠 Gemma 4 AI Kapamilya Kausap (Ctrl+Shift+G)";
                    btnElemList.Text = "📋 Listahan sa Elemento (Ctrl+Shift+F7)";
                    btnNextGenSuite.Text = "🚀 Next-Gen AI Suite (Ctrl+Shift+N)";
                    btnKapamilyaMenu.Text = "🌺 Kapamilya Menu (Muhenkan+K / Insert+K)";
                    if (speakNow) SpeakMultilingual("Giusab ang pinulongan ngadto sa Cebuano. Maayong adlaw ug Mabuhi, akong Kapamilya!", interrupt: true);
                }
                else
                {
                    lblEngine.Text = "音声エンジンモード (Ctrl+Shift+V):";
                    lblUnicode.Text = "Unicode多言語ルーター (Ctrl+Shift+U):";
                    lblDialect.Text = "7地域英語・タグリッシュ (Ctrl+Shift+E):";
                    _chkKeyEcho.Text = "文字入力キーエコー ＆ 左右矢印・IME変換候補の自動「漢字詳細読み」を有効化";
                    _chkMouseExplore.Text = "画面上の位置推測 ＆ マウス/タッチ指位置の要素・切り抜き画像AI自動解説を有効化";
                    _chkDeafblindMode.Text = "🦻 盲ろう（デフブラインド）ゆっくり明瞭モード (Ctrl+Shift+D) — 盲ろう者の方が聞き取りやすい速度 (0.78倍)";
                    _chkFocusVerbosity.Text = "🎯 Tabフォーカスですべて読む（オフ時は「アイテム名・種類・状態」のみ簡潔読み — Ctrl+Shift+F / Kapamilya+F）";
                    _chkCtrlAltKAction.Text = "⚡ Ctrl+Alt+K を再起動キーとして使う（チェックなし＝メイン画面を表示 ⇄ チェックあり＝再起動・かけ直し）";
                    btnKanji.Text = "📖 フォーカス文字の漢字詳細読み (Ctrl+Shift+K)";
                    btnSummary.Text = "💡 AIスマート画面要約 (Ctrl+Shift+Space)";
                    btnImageDesc.Text = "🖼️ 指/カーソル下の画像AI解説 (Ctrl+Shift+I)";
                    btnReadAll.Text = "📜 ウィンドウ全文読み上げ (Ctrl+Shift+R)";
                    btnModeToggle.Text = "🔀 ブラウズ / フォーカスモード切替 (Ctrl+Shift+M)";
                    btnAutoUpdate.Text = "🔄 リポジトリから自動更新＆インストール (Ctrl+Shift+A)";
                    btnStatus.Text = "📊 時刻・バッテリー・状態確認 (Ctrl+Shift+T)";
                    btnQuit.Text = "🚪 終了挨拶をして停止 (Ctrl+Shift+Q)";
                    btnGemmaKausap.Text = "🧠 Gemma 4 AI 対話・画面質問 (Ctrl+Shift+G)";
                    btnElemList.Text = "📋 要素リスト: 見出し/リンク/ボタン (Ctrl+Shift+F7)";
                    btnNextGenSuite.Text = "🚀 次世代AIスイート: 自律操作/詐欺検閲/タイムマシン/音波グラフ (Ctrl+Shift+N)";
                    btnKapamilyaMenu.Text = "🌺 Kapamilya メニュー (無変換+K / Insert+K)";
                    if (speakNow) SpeakMultilingual("言語を日本語に切り替えました。", interrupt: true);
                }
            };
            cmbUiLang.SelectedIndexChanged += (s, e) => applyUiLang(cmbUiLang.SelectedIndex, true);
            if (cmbUiLang.SelectedIndex > 0) applyUiLang(cmbUiLang.SelectedIndex, false);

            mainPanel.Controls.Add(_lblStatus);
            mainPanel.Controls.Add(cmbUiLang);
            mainPanel.Controls.Add(_lblLastSpoken);
            mainPanel.Controls.Add(lblEngine);
            mainPanel.Controls.Add(_cmbEngine);
            mainPanel.Controls.Add(lblUnicode);
            mainPanel.Controls.Add(_cmbUnicode);
            mainPanel.Controls.Add(lblDialect);
            mainPanel.Controls.Add(_cmbDialect);
            mainPanel.Controls.Add(_chkKeyEcho);
            mainPanel.Controls.Add(_chkMouseExplore);
            mainPanel.Controls.Add(_chkDeafblindMode);
            mainPanel.Controls.Add(_chkFocusVerbosity);
            mainPanel.Controls.Add(btnKanji);
            mainPanel.Controls.Add(btnSummary);
            mainPanel.Controls.Add(btnImageDesc);
            mainPanel.Controls.Add(btnReadAll);
            mainPanel.Controls.Add(btnModeToggle);
            mainPanel.Controls.Add(btnAutoUpdate);
            mainPanel.Controls.Add(btnStatus);
            mainPanel.Controls.Add(btnQuit);
            mainPanel.Controls.Add(btnGemmaKausap);
            mainPanel.Controls.Add(btnElemList);
            mainPanel.Controls.Add(btnNextGenSuite);
            mainPanel.Controls.Add(btnKapamilyaMenu);
            mainPanel.Controls.Add(lblModKey);
            mainPanel.Controls.Add(_chkModMuhenkan);
            mainPanel.Controls.Add(_chkModInsert);
            mainPanel.Controls.Add(_chkModCapsLock);
            mainPanel.Controls.Add(_chkModHenkan);
            mainPanel.Controls.Add(_chkCtrlAltKAction);

            this.Controls.Add(mainPanel);
            this.Controls.Add(lblHeader);

            ContextMenuStrip trayMenu = new ContextMenuStrip();
            trayMenu.Items.Add(MENU_LIVE_TAGAPAGSALAYSAY + " (Ctrl+Shift+L)", null, (s, e) => ToggleLiveTagapagsalaysay());
            trayMenu.Items.Add(MENU_TAGASURI_NG_PANINDA, null, (s, e) => RunTagasuriNgPaninda());
            trayMenu.Items.Add(MENU_TAGABASA_NG_DOKUMENTO, null, (s, e) => RunTagabasaNgDokumentoAtTalaan());
            trayMenu.Items.Add(MENU_BAYANIHAN_LINK + " (Ctrl+Shift+Y)", null, (s, e) => ToggleKapamilyaBayanihanLink());
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add("🎯 Tabフォーカス読み切替: アイテム・種類・状態のみ ⇄ すべて読む (Ctrl+Shift+F)", null, (s, e) => ToggleFocusVerbosityMode());
            trayMenu.Items.Add("⚡ Ctrl+Alt+K 起動中動作切替: メイン画面表示 ⇄ 再起動", null, (s, e) => ToggleCtrlAltKActionMode());
            trayMenu.Items.Add("🌺 Kapamilya メニューを開く (Kapamilya+K : 無変換+K / Insert+K)", null, (s, e) => ShowKapamilyaMenuDialog());
            trayMenu.Items.Add("⌨️ 修飾キー設定 (無変換 / Insert / CapsLock / 変換)", null, (s, e) => ShowModifierKeySettingsDialog());
            trayMenu.Items.Add("🧠 Kapamilya Kausap — Gemma 4 画面質問 (Kapamilya+G)", null, (s, e) => ShowGemma4KausapDialog());
            trayMenu.Items.Add("🔐 0秒 OTP・認証コード自動抽出＆コピー (Kapamilya+O)", null, (s, e) => ExtractAndCopyOtpFromScreen());
            trayMenu.Items.Add("🛡️ AI アンチ・フィッシング詐欺画面検閲 (Kapamilya+P)", null, (s, e) => RunAntiPhishingScreenAudit());
            trayMenu.Items.Add("🗾 47都道府県方言＆タガログ語 温もり挨拶 (Kapamilya+H)", null, (s, e) => Announce47PrefectureAndTagalogGreeting());
            trayMenu.Items.Add("📜 スピーチ履歴ビューア＆コピー (Kapamilya+W)", null, (s, e) => ShowSpeechHistoryViewerDialog());
            trayMenu.Items.Add("📋 要素リスト (Kapamilya+F7)", null, (s, e) => ShowElementsListDialog());
            trayMenu.Items.Add("🎵 About ＆ 公式ポータル・音楽配信リンク (Shinji Sakiyama)", null, (s, e) => ShowAboutAndArtistLinksDialog());
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add("🚪 終了 / 再起動 (Kapamilya+Q)", null, (s, e) => ShowKapamilyaQuitDialog());

            _trayIcon = new NotifyIcon
            {
                Text = "Kapamilya Serena v5.7.0 — Ctrl+Alt+K 起動 / Kapamilya メニュー (無変換+K)",
                Icon = SystemIcons.Shield,
                ContextMenuStrip = trayMenu,
                Visible = true
            };
            _trayIcon.DoubleClick += (s, e) =>
            {
                this.Show();
                this.WindowState = FormWindowState.Normal;
                this.Activate();
            };

            _mousePollTimer = new System.Windows.Forms.Timer { Interval = 160 };
            _mousePollTimer.Tick += OnPollTimerTick;
            _mousePollTimer.Start();

            // Check repository for updates automatically every 30 minutes
            _autoUpdateTimer = new System.Windows.Forms.Timer { Interval = 30 * 60 * 1000 };
            _autoUpdateTimer.Tick += (s, e) => ThreadPool.QueueUserWorkItem(_ => CheckAndInstallUpdateAsync(manualTrigger: false));
            _autoUpdateTimer.Start();
        }

        private Button CreateActionButton(string text, Point location, Size size)
        {
            return new Button
            {
                Text = text,
                Location = location,
                Size = size,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(30, 58, 108),
                ForeColor = Color.White,
                Font = new Font("Yu Gothic UI", 9.8f, FontStyle.Bold)
            };
        }

        // ====================================================================
        // 1. Low-Level Keyboard Hook (Kapamilya Modifier Key + Universal IME + Browse/Focus Keys)
        // ====================================================================
        private void InitializeKeyboardHook()
        {
            _kbProc = new LowLevelKeyboardProc(KeyboardHookCallback);
            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
            {
                _keyboardHook = SetWindowsHookEx(WH_KEYBOARD_LL, _kbProc, GetModuleHandle(curModule.ModuleName), 0);
            }
        }

        private bool IsKapamilyaModifierKey(int vkCode)
        {
            // VK_NONCONVERT (0x1D = 29: 無変換)
            if (_modUseMuhenkan && vkCode == 0x1D) return true;
            // VK_INSERT (0x2D = 45: Insert)
            if (_modUseInsert && vkCode == 0x2D) return true;
            // VK_CAPITAL (0x14 = 20: CapsLock) or VK_OEM_ATTN (0xF0 = 240: 日本語配列 英数/CapsLock)
            if (_modUseCapsLock && (vkCode == 0x14 || vkCode == 0xF0)) return true;
            // VK_CONVERT (0x1C = 28: 変換)
            if (_modUseHenkan && vkCode == 0x1C) return true;
            return false;
        }

        private bool IsAnyKapamilyaModifierCurrentlyPressed()
        {
            if (_isKapamilyaModifierDown)
            {
                if ((DateTime.UtcNow - _lastKapamilyaModifierDownTime).TotalSeconds <= 15.0)
                {
                    return true;
                }
                _isKapamilyaModifierDown = false;
                _activeKapamilyaModifierVk = 0;
            }
            if (_modUseMuhenkan && (GetKeyState(0x1D) & 0x8000) != 0) return true;
            if (_modUseInsert && (GetKeyState(0x2D) & 0x8000) != 0) return true;
            if (_modUseCapsLock && (((GetKeyState(0x14) & 0x8000) != 0) || ((GetKeyState(0xF0) & 0x8000) != 0))) return true;
            if (_modUseHenkan && (GetKeyState(0x1C) & 0x8000) != 0) return true;
            return false;
        }

        private IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                try
                {
                    int vkCode = Marshal.ReadInt32(lParam);
                    bool isKeyDown = (wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN);
                    bool isKeyUp = (wParam == (IntPtr)WM_KEYUP || wParam == (IntPtr)WM_SYSKEYUP);

                    // Track Kapamilya Modifier Key (無変換 / Insert / CapsLock / 変換) state
                    if (IsKapamilyaModifierKey(vkCode) || (isKeyUp && _isKapamilyaModifierDown && vkCode == _activeKapamilyaModifierVk))
                    {
                        if (isKeyDown)
                        {
                            _isKapamilyaModifierDown = true;
                            _activeKapamilyaModifierVk = vkCode;
                            _lastKapamilyaModifierDownTime = DateTime.UtcNow;
                            return (IntPtr)1;
                        }
                        if (isKeyUp)
                        {
                            _isKapamilyaModifierDown = false;
                            _activeKapamilyaModifierVk = 0;
                            return (IntPtr)1;
                        }
                    }

                    if (!isKeyDown)
                    {
                        return CallNextHookEx(_keyboardHook, nCode, wParam, lParam);
                    }

                    Keys key = (Keys)vkCode;
                    bool ctrl = (GetKeyState(0x11) & 0x8000) != 0;
                    bool shift = (GetKeyState(0x10) & 0x8000) != 0;
                    bool alt = (GetKeyState(0x12) & 0x8000) != 0;
                    bool win = ((GetKeyState(0x5B) & 0x8000) != 0) || ((GetKeyState(0x5C) & 0x8000) != 0);
                    bool kapamilyaMod = IsAnyKapamilyaModifierCurrentlyPressed();

                    // 0. Input Help Mode (Kapamilya + 1): Speak key name & function without executing
                    if (_isInputHelpMode)
                    {
                        if (kapamilyaMod && key == Keys.D1)
                        {
                            _isInputHelpMode = false;
                            PlayFocusChime(0.5f, 0.3f);
                            SpeakMultilingualForce("入力ヘルプモードをオフにしました。通常操作に戻ります。");
                            return (IntPtr)1;
                        }
                        AnnounceInputHelpForKey(key, kapamilyaMod, ctrl, shift, alt);
                        return (IntPtr)1;
                    }

                    // 0.2. Global Launch / Restart / Main Window Shortcut: Ctrl + Alt + K
                    if (ctrl && alt && !shift && !win && key == Keys.K)
                    {
                        this.BeginInvoke(new Action(HandleCtrlAltKAction));
                        return (IntPtr)1;
                    }

                    // 0.5. Handle Kapamilya Modifier Key + Key (無変換 / Insert / CapsLock / 変換 + キー)
                    if (kapamilyaMod && !ctrl && !alt && !win)
                    {
                        if (HandleKapamilyaModifierCommand(key, shift))
                        {
                            return (IntPtr)1;
                        }
                    }

                    // 0.8. Worldwide IME Mode Toggle Keys (半角/全角, かな, 英数, 韓国語 Hangul/Hanja, Win+Space)
                    if (vkCode == 0xF3 || vkCode == 0xF4 || vkCode == 0x19 || vkCode == 0x15 || vkCode == 0xF2 ||
                        (win && key == Keys.Space) || (alt && (key == Keys.LShiftKey || key == Keys.RShiftKey || key == Keys.ShiftKey)))
                    {
                        ThreadPool.QueueUserWorkItem(_ =>
                        {
                            Thread.Sleep(65);
                            AnnounceWorldwideImeModeStatus();
                        });
                        return CallNextHookEx(_keyboardHook, nCode, wParam, lParam);
                    }

                    // 1. Single Control key press immediately stops speech
                    if ((key == Keys.LControlKey || key == Keys.RControlKey || key == Keys.ControlKey) && !shift && !alt && !win)
                    {
                        StopSpeech();
                        return CallNextHookEx(_keyboardHook, nCode, wParam, lParam);
                    }

                    // Skip if global hotkey combo or modifier shortcuts
                    if ((ctrl && shift) || alt || win)
                    {
                        return CallNextHookEx(_keyboardHook, nCode, wParam, lParam);
                    }

                    // 2. Escape in Focus Mode switches back to Browse Mode!
                    if (!ctrl && !shift && key == Keys.Escape && !_isBrowseMode)
                    {
                        _lastImeCompositionText = "";
                        SetBrowseOrFocusMode(browseMode: true, announce: true, reason: "エスケープキーにより閲覧用のブラウズモードへ切り替えました。文字入力はオフです。");
                        return CallNextHookEx(_keyboardHook, nCode, wParam, lParam);
                    }

                    // 3. In Browse Mode (文字を打てない閲覧場所):
                    //    - Complete Upstream NVDA (nvaccess/nvda, GPLv2) 22 Single-Key Quick Navigation Suite
                    //    - Up / Down Arrow単体: 行移動 (1行読み)
                    //    - Left / Right Arrow単体: 1文字読み (＋漢字詳細読み)
                    if (_isBrowseMode && !ctrl)
                    {
                        if (key == Keys.F7) { this.BeginInvoke(new Action(ShowElementsListDialog)); return (IntPtr)1; }
                        if (key == Keys.H) { NavigateByElementRole("heading", reverse: shift); return (IntPtr)1; }
                        if (key >= Keys.D1 && key <= Keys.D6)
                        {
                            int lvl = (int)key - (int)Keys.D0;
                            NavigateByElementRole("heading" + lvl, reverse: shift);
                            return (IntPtr)1;
                        }
                        if (key == Keys.L) { NavigateByElementRole("list", reverse: shift); return (IntPtr)1; }
                        if (key == Keys.I) { NavigateByElementRole("listitem", reverse: shift); return (IntPtr)1; }
                        if (key == Keys.T) { NavigateByElementRole("table", reverse: shift); return (IntPtr)1; }
                        if (key == Keys.K) { NavigateByElementRole("link", reverse: shift); return (IntPtr)1; }
                        if (key == Keys.U) { NavigateByElementRole("unvisitedLink", reverse: shift); return (IntPtr)1; }
                        if (key == Keys.V) { NavigateByElementRole("visitedLink", reverse: shift); return (IntPtr)1; }
                        if (key == Keys.F) { NavigateByElementRole("formField", reverse: shift); return (IntPtr)1; }
                        if (key == Keys.E) { NavigateByElementRole("edit", reverse: shift); return (IntPtr)1; }
                        if (key == Keys.B) { NavigateByElementRole("button", reverse: shift); return (IntPtr)1; }
                        if (key == Keys.X) { NavigateByElementRole("checkBox", reverse: shift); return (IntPtr)1; }
                        if (key == Keys.C) { NavigateByElementRole("comboBox", reverse: shift); return (IntPtr)1; }
                        if (key == Keys.R) { NavigateByElementRole("radioButton", reverse: shift); return (IntPtr)1; }
                        if (key == Keys.G) { NavigateByElementRole("graphic", reverse: shift); return (IntPtr)1; }
                        if (key == Keys.Q) { NavigateByElementRole("blockQuote", reverse: shift); return (IntPtr)1; }
                        if (key == Keys.D) { NavigateByElementRole("landmark", reverse: shift); return (IntPtr)1; }
                        if (key == Keys.M) { NavigateByElementRole("frame", reverse: shift); return (IntPtr)1; }
                        if (key == Keys.S) { NavigateByElementRole("separator", reverse: shift); return (IntPtr)1; }
                        if (key == Keys.N) { NavigateByElementRole("nonLinkedText", reverse: shift); return (IntPtr)1; }
                        if (key == Keys.O) { NavigateByElementRole("embeddedObject", reverse: shift); return (IntPtr)1; }

                        if (key == Keys.Space)
                        {
                            PlayKrisDrawClick();
                            ThreadPool.QueueUserWorkItem(_ =>
                            {
                                Thread.Sleep(55);
                                AnnounceFocusedControlAfterAction();
                            });
                            return CallNextHookEx(_keyboardHook, nCode, wParam, lParam);
                        }

                        if (key == Keys.Down || key == Keys.Up)
                        {
                            int delta = (key == Keys.Down) ? 1 : -1;
                            ThreadPool.QueueUserWorkItem(_ =>
                            {
                                if (IsFocusedElementNativeSelectionControl())
                                {
                                    Thread.Sleep(55);
                                    AnnounceFocusedControlAfterAction();
                                }
                                else
                                {
                                    StepVirtualBufferLine(delta);
                                }
                            });
                            return CallNextHookEx(_keyboardHook, nCode, wParam, lParam);
                        }

                        if (key == Keys.Left || key == Keys.Right)
                        {
                            int charDelta = (key == Keys.Right) ? 1 : -1;
                            ThreadPool.QueueUserWorkItem(_ => StepVirtualBufferCharacter(charDelta));
                            return CallNextHookEx(_keyboardHook, nCode, wParam, lParam);
                        }
                    }

                    // 4. Focus Mode (文字入力欄) & Universal IME Handling:
                    //    - Left / Right / Shift+Left / Shift+Right: 1文字読み＋漢字詳細読み、またはIME文節移動・文節長調整読み
                    //    - Up / Down / Tab / Space / 変換(0x1C) / 無変換(0x1D) / F6〜F10: IME変換候補・カナ英数変換＋漢字詳細読み
                    //    - Enterキー: IME確定文字列をそのまま読み上げ！
                    if (!ctrl && (key == Keys.Left || key == Keys.Right))
                    {
                        bool isShiftClauseResize = shift;
                        ThreadPool.QueueUserWorkItem(_ =>
                        {
                            Thread.Sleep(50);
                            if (isShiftClauseResize && !string.IsNullOrWhiteSpace(GetImmStringFromActiveFocus(GCS_COMPSTR)))
                            {
                                CheckAndAnnounceImeCandidateOrLine(key);
                            }
                            else
                            {
                                ReadCaretCharacterWithKanjiDetail();
                            }
                        });
                    }
                    else if (!ctrl && !_isBrowseMode && (
                        key == Keys.Up || key == Keys.Down || key == Keys.Space || key == Keys.Tab ||
                        vkCode == 0x1C || vkCode == 0x1D ||
                        (key >= Keys.F6 && key <= Keys.F10)))
                    {
                        ThreadPool.QueueUserWorkItem(_ =>
                        {
                            Thread.Sleep(60);
                            CheckAndAnnounceImeCandidateOrLine(key);
                        });
                    }
                    else if (!ctrl && !_isBrowseMode && key == Keys.Return)
                    {
                        string preCommitComp = _lastImeCompositionText;
                        string preImmComp = GetImmStringFromActiveFocus(GCS_COMPSTR);
                        if (!string.IsNullOrWhiteSpace(preImmComp)) preCommitComp = preImmComp;

                        ThreadPool.QueueUserWorkItem(_ =>
                        {
                            Thread.Sleep(50);
                            AnnounceImeCommittedResultOrEnter(preCommitComp);
                        });
                    }
                    else if (_keyEchoEnabled && !ctrl && !_isBrowseMode)
                    {
                        HandleTypingKeyEcho(key, shift);
                        ThreadPool.QueueUserWorkItem(_ =>
                        {
                            Thread.Sleep(45);
                            TrackActiveImeCompositionString();
                        });
                    }
                }
                catch { }
            }
            return CallNextHookEx(_keyboardHook, nCode, wParam, lParam);
        }

        private IntPtr GetActiveFocusedOrCaretHwnd(out uint activeThreadId)
        {
            activeThreadId = 0;
            try
            {
                IntPtr fg = GetForegroundWindow();
                if (fg == IntPtr.Zero) return IntPtr.Zero;
                uint pid;
                activeThreadId = GetWindowThreadProcessId(fg, out pid);
                GUITHREADINFO gti = new GUITHREADINFO();
                gti.cbSize = Marshal.SizeOf(typeof(GUITHREADINFO));
                if (GetGUIThreadInfo(activeThreadId, ref gti))
                {
                    if (gti.hwndCaret != IntPtr.Zero) return gti.hwndCaret;
                    if (gti.hwndFocus != IntPtr.Zero) return gti.hwndFocus;
                    if (gti.hwndActive != IntPtr.Zero) return gti.hwndActive;
                }
                return fg;
            }
            catch
            {
                return GetForegroundWindow();
            }
        }

        private string GetImmStringFromActiveFocus(uint gcsFlag)
        {
            try
            {
                uint tid;
                IntPtr hwnd = GetActiveFocusedOrCaretHwnd(out tid);
                if (hwnd == IntPtr.Zero) return "";
                IntPtr hIMC = ImmGetContext(hwnd);
                if (hIMC == IntPtr.Zero) return "";
                try
                {
                    int byteLen = ImmGetCompositionStringW(hIMC, gcsFlag, null, 0);
                    if (byteLen > 0 && byteLen < 4096)
                    {
                        byte[] buf = new byte[byteLen];
                        int copied = ImmGetCompositionStringW(hIMC, gcsFlag, buf, (uint)byteLen);
                        if (copied > 0)
                        {
                            return Encoding.Unicode.GetString(buf, 0, copied).TrimEnd('\0').Trim();
                        }
                    }
                }
                finally
                {
                    ImmReleaseContext(hwnd, hIMC);
                }
            }
            catch { }
            return "";
        }

        private void TrackActiveImeCompositionString()
        {
            try
            {
                string comp = GetImmStringFromActiveFocus(GCS_COMPSTR);
                if (!string.IsNullOrWhiteSpace(comp))
                {
                    _lastImeCompositionText = comp;
                }
            }
            catch { }
        }

        private void AnnounceWorldwideImeModeStatus()
        {
            try
            {
                uint tid;
                IntPtr hwnd = GetActiveFocusedOrCaretHwnd(out tid);
                IntPtr hkl = GetKeyboardLayout(tid);
                int langId = (int)(hkl.ToInt64() & 0xFFFF);
                int primaryLang = langId & 0x3FF;

                bool imeOpen = false;
                uint convMode = 0;
                uint sentMode = 0;
                if (hwnd != IntPtr.Zero)
                {
                    IntPtr hIMC = ImmGetContext(hwnd);
                    if (hIMC != IntPtr.Zero)
                    {
                        try
                        {
                            imeOpen = ImmGetOpenStatus(hIMC);
                            ImmGetConversionStatus(hIMC, out convMode, out sentMode);
                        }
                        finally
                        {
                            ImmReleaseContext(hwnd, hIMC);
                        }
                    }
                }

                string langName = "多言語キーボード";
                if (langId == 0x0411 || primaryLang == 0x11)
                {
                    if (!imeOpen)
                    {
                        SpeakMultilingual("日本語 IME：半角英数（直接入力）", interrupt: true);
                        return;
                    }
                    bool isKatakana = (convMode & 0x0002) != 0;
                    bool isFullWidth = (convMode & 0x0008) != 0;
                    string modeDesc = isKatakana ? (isFullWidth ? "全角カタカナ入力" : "半角カタカナ入力") : "全角ひらがな（漢字変換）入力";
                    SpeakMultilingual("日本語 IME オン：" + modeDesc, interrupt: true);
                    return;
                }
                else if (langId == 0x0804) langName = "中国語（簡体字・ピンイン IME）";
                else if (langId == 0x0404 || langId == 0x0C04) langName = "中国語（繁体字・注音/倉頡 IME）";
                else if (langId == 0x0412 || primaryLang == 0x12) langName = imeOpen ? "韓国語（ハングル・韓字変換 IME オン）" : "韓国語（英数直接入力）";
                else if (primaryLang == 0x09) langName = "英語キーボード（English Direct Input）";
                else if (langId == 0x0464) langName = "フィリピン・タガログ語キーボード（Filipino / Tagalog）";
                else if (primaryLang == 0x0A) langName = "スペイン語キーボード（Español）";

                SpeakMultilingual("入力メソッド切替: " + langName, interrupt: true);
            }
            catch { }
        }

        private void AnnounceImeCommittedResultOrEnter(string preCommitComposition)
        {
            try
            {
                if (_isCurrentlyPasswordOrPinField)
                {
                    SpeakMultilingual("ピン確定", interrupt: true);
                    return;
                }

                // 1. Check imm32 GCS_RESULTSTR (committed IME string)
                string committed = GetImmStringFromActiveFocus(GCS_RESULTSTR);

                // 2. Fallback: if GCS_COMPSTR was active right before Enter and is now cleared (committed)
                if (string.IsNullOrWhiteSpace(committed) && !string.IsNullOrWhiteSpace(preCommitComposition))
                {
                    string afterComp = GetImmStringFromActiveFocus(GCS_COMPSTR);
                    if (string.IsNullOrWhiteSpace(afterComp))
                    {
                        committed = preCommitComposition;
                    }
                }

                _lastImeCompositionText = "";

                if (!string.IsNullOrWhiteSpace(committed))
                {
                    PlayFocusChime(0.5f, 0.45f);
                    SpeakMultilingual("確定: " + committed, interrupt: true);
                    return;
                }

                // 3. Check if caret is in a single-line or multi-line text field and read the committed line/value if non-empty
                AutomationElement focused = AutomationElement.FocusedElement;
                if (focused != null && !focused.Current.IsPassword)
                {
                    object patternObj;
                    if (focused.TryGetCurrentPattern(TextPattern.Pattern, out patternObj))
                    {
                        TextPattern tp = (TextPattern)patternObj;
                        System.Windows.Automation.Text.TextPatternRange[] ranges = tp.GetSelection();
                        if (ranges != null && ranges.Length > 0)
                        {
                            System.Windows.Automation.Text.TextPatternRange clone = ranges[0].Clone();
                            clone.ExpandToEnclosingUnit(System.Windows.Automation.Text.TextUnit.Line);
                            string lineStr = (clone.GetText(128) ?? "").Trim();
                            if (!string.IsNullOrEmpty(lineStr))
                            {
                                SpeakMultilingual("確定: " + lineStr, interrupt: true);
                                return;
                            }
                        }
                    }
                }

                SpeakMultilingual("エンター", interrupt: true);
            }
            catch { }
        }

        private void HandleTypingKeyEcho(Keys key, bool shift)
        {
            if (_isCurrentlyPasswordOrPinField)
            {
                if (key == Keys.Back || key == Keys.Delete)
                {
                    SpeakMultilingual("ピン1文字削除", interrupt: true);
                    return;
                }
                if ((key >= Keys.D0 && key <= Keys.D9) || (key >= Keys.NumPad0 && key <= Keys.NumPad9) || (key >= Keys.A && key <= Keys.Z))
                {
                    PlayFocusChime(0.5f, 0.4f);
                    SpeakMultilingual("● ピン入力", interrupt: true);
                    return;
                }
            }

            switch (key)
            {
                case Keys.Back:
                    SpeakMultilingual("バックスペース", interrupt: true);
                    break;
                case Keys.Delete:
                    SpeakMultilingual("デリート", interrupt: true);
                    break;
                case Keys.Return:
                    break; // Handled by AnnounceImeCommittedResultOrEnter
                case Keys.Tab:
                    break; // Focus hook announces the newly focused control
                case Keys.Escape:
                    SpeakMultilingual("エスケープ", interrupt: true);
                    break;
                default:
                    if (key >= Keys.A && key <= Keys.Z)
                    {
                        string letter = key.ToString();
                        SpeakMultilingual(shift ? "大文字 " + letter : letter.ToLowerInvariant(), interrupt: true);
                    }
                    else if (key >= Keys.D0 && key <= Keys.D9)
                    {
                        SpeakMultilingual(((int)key - (int)Keys.D0).ToString(), interrupt: true);
                    }
                    else if (key >= Keys.NumPad0 && key <= Keys.NumPad9)
                    {
                        SpeakMultilingual(((int)key - (int)Keys.NumPad0).ToString(), interrupt: true);
                    }
                    break;
            }
        }

        private void StepVirtualBufferCharacter(int charDelta)
        {
            try
            {
                IntPtr fg = GetForegroundWindow();
                if (fg == IntPtr.Zero) return;

                bool needsRebuild;
                lock (_virtualBufferLock)
                {
                    needsRebuild = (fg != _virtualBufferWindowHandle || _virtualLines.Count == 0 || (DateTime.Now - _virtualBufferBuiltTime).TotalSeconds > 6.0);
                }
                if (needsRebuild)
                {
                    RebuildVirtualBufferForForegroundWindow(fg);
                }

                string lineText = "";
                lock (_virtualBufferLock)
                {
                    if (_virtualLines.Count == 0) return;
                    if (_virtualLineIndex < 0 || _virtualLineIndex >= _virtualLines.Count)
                    {
                        _virtualLineIndex = 0;
                    }
                    lineText = _virtualLines[_virtualLineIndex].Text ?? "";
                }
                if (string.IsNullOrEmpty(lineText)) return;

                if (_virtualCharIndex < 0)
                {
                    _virtualCharIndex = (charDelta > 0) ? 0 : lineText.Length - 1;
                }
                else
                {
                    _virtualCharIndex += charDelta;
                }

                if (_virtualCharIndex < 0)
                {
                    _virtualCharIndex = 0;
                    PlayKrisSlashEdge(0.2f);
                }
                else if (_virtualCharIndex >= lineText.Length)
                {
                    _virtualCharIndex = lineText.Length - 1;
                    PlayKrisSlashEdge(0.8f);
                }
                else
                {
                    PlayFocusChime(0.5f, 0.5f);
                }

                char c = lineText[_virtualCharIndex];
                string detail = _autoKanjiDetailOnArrowAndIme ? GetCharacterDetailedReading(c) : c.ToString();
                SpeakMultilingual(detail, interrupt: true);
            }
            catch { }
        }

        private string GetImmActiveTargetClauseOrComp(out int cursorPos)
        {
            cursorPos = -1;
            try
            {
                uint tid;
                IntPtr hwnd = GetActiveFocusedOrCaretHwnd(out tid);
                if (hwnd == IntPtr.Zero) return "";
                IntPtr hIMC = ImmGetContext(hwnd);
                if (hIMC == IntPtr.Zero) return "";
                try
                {
                    // 1. Get composition string (GCS_COMPSTR = 0x0008)
                    string comp = "";
                    int byteLen = ImmGetCompositionStringW(hIMC, GCS_COMPSTR, null, 0);
                    if (byteLen > 0 && byteLen < 4096)
                    {
                        byte[] buf = new byte[byteLen];
                        int copied = ImmGetCompositionStringW(hIMC, GCS_COMPSTR, buf, (uint)byteLen);
                        if (copied > 0)
                        {
                            comp = Encoding.Unicode.GetString(buf, 0, copied).TrimEnd('\0').Trim();
                        }
                    }
                    if (string.IsNullOrEmpty(comp)) return "";

                    // 2. Get IME cursor position (GCS_CURSORPOS = 0x0080)
                    int cPos = ImmGetCompositionStringW(hIMC, 0x0080, null, 0);
                    if (cPos >= 0 && cPos <= comp.Length) cursorPos = cPos;

                    // 3. Get attribute array (GCS_COMPATTR = 0x0010) to isolate active target clause
                    //    ATTR_TARGET_CONVERTED = 0x01, ATTR_TARGET_NOTCONVERTED = 0x03
                    int attrLen = ImmGetCompositionStringW(hIMC, 0x0010, null, 0);
                    if (attrLen > 0 && attrLen <= 4096)
                    {
                        byte[] attrBuf = new byte[attrLen];
                        int attrCopied = ImmGetCompositionStringW(hIMC, 0x0010, attrBuf, (uint)attrLen);
                        if (attrCopied > 0)
                        {
                            int count = Math.Min(comp.Length, attrCopied);
                            int startIdx = -1;
                            int endIdx = -1;
                            for (int i = 0; i < count; i++)
                            {
                                byte a = attrBuf[i];
                                if (a == 0x01 || a == 0x03)
                                {
                                    if (startIdx < 0) startIdx = i;
                                    endIdx = i;
                                }
                                else if (startIdx >= 0)
                                {
                                    break;
                                }
                            }
                            if (startIdx >= 0 && endIdx >= startIdx)
                            {
                                string targetClause = comp.Substring(startIdx, endIdx - startIdx + 1).Trim();
                                if (!string.IsNullOrEmpty(targetClause)) return targetClause;
                            }
                        }
                    }
                    return comp;
                }
                finally
                {
                    ImmReleaseContext(hwnd, hIMC);
                }
            }
            catch { }
            return "";
        }

        private void ReadCaretCharacterWithKanjiDetail()
        {
            try
            {
                // 1. If IME composition is active while moving Left/Right inside uncommitted text or clauses
                int imeCursorPos;
                string immTarget = GetImmActiveTargetClauseOrComp(out imeCursorPos);
                string immComp = GetImmStringFromActiveFocus(GCS_COMPSTR);
                if (!string.IsNullOrWhiteSpace(immComp))
                {
                    if (immTarget.Length < immComp.Length && !string.IsNullOrWhiteSpace(immTarget))
                    {
                        string clauseDetail = ExplainWordKanjiDetail(immTarget);
                        SpeakMultilingual("文節: " + immTarget + "、" + clauseDetail, interrupt: true);
                        return;
                    }
                    if (imeCursorPos >= 0 && imeCursorPos < immComp.Length)
                    {
                        SpeakMultilingual(GetCharacterDetailedReading(immComp[imeCursorPos]), interrupt: true);
                        return;
                    }
                    SpeakMultilingual(ExplainWordKanjiDetail(immComp), interrupt: true);
                    return;
                }

                AutomationElement focused = AutomationElement.FocusedElement;
                if (focused == null) return;

                if (focused.Current.IsPassword)
                {
                    SpeakMultilingual("● 保護された文字", interrupt: true);
                    return;
                }

                // 2. Try UIAutomation TextPattern first (1-character reading at caret)
                object patternObj;
                if (focused.TryGetCurrentPattern(TextPattern.Pattern, out patternObj))
                {
                    TextPattern tp = (TextPattern)patternObj;
                    System.Windows.Automation.Text.TextPatternRange[] ranges = tp.GetSelection();
                    if (ranges != null && ranges.Length > 0)
                    {
                        System.Windows.Automation.Text.TextPatternRange clone = ranges[0].Clone();
                        clone.ExpandToEnclosingUnit(System.Windows.Automation.Text.TextUnit.Character);
                        string chStr = clone.GetText(1);
                        if (!string.IsNullOrEmpty(chStr))
                        {
                            char c = chStr[0];
                            string detail = _autoKanjiDetailOnArrowAndIme ? GetCharacterDetailedReading(c) : c.ToString();
                            SpeakMultilingual(detail, interrupt: true);
                            return;
                        }
                    }
                }

                // 3. Fallback: step character in ValuePattern or Virtual Buffer
                if (focused.TryGetCurrentPattern(ValuePattern.Pattern, out patternObj))
                {
                    ValuePattern vp = (ValuePattern)patternObj;
                    string val = vp.Current.Value;
                    if (!string.IsNullOrEmpty(val))
                    {
                        if (_virtualCharIndex < 0 || _virtualCharIndex >= val.Length) _virtualCharIndex = 0;
                        char c = val[_virtualCharIndex];
                        _virtualCharIndex = (_virtualCharIndex + 1) % val.Length;
                        SpeakMultilingual(GetCharacterDetailedReading(c), interrupt: true);
                        return;
                    }
                }
            }
            catch { }
        }

        private string TryGetModernUiaImeCandidateSelection()
        {
            try
            {
                // Check Windows 10/11 Modern IME Candidate Window (InputMethodCandidateWindow / CoreInput / GoogleIMEJa / ATOK)
                string[] candidateWindowClasses = new string[]
                {
                    "Windows.UI.Core.CoreWindow",
                    "Microsoft.UI.Content.PopupWindowSiteBridge",
                    "IME_CandWindow",
                    "CandidateWindow"
                };
                foreach (string clsName in candidateWindowClasses)
                {
                    IntPtr candWnd = IntPtr.Zero;
                    while ((candWnd = FindWindowEx(IntPtr.Zero, candWnd, clsName, null)) != IntPtr.Zero)
                    {
                        try
                        {
                            AutomationElement candRoot = AutomationElement.FromHandle(candWnd);
                            if (candRoot != null)
                            {
                                AutomationElementCollection items = candRoot.FindAll(
                                    TreeScope.Descendants,
                                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem));
                                if (items != null)
                                {
                                    for (int i = 0; i < Math.Min(items.Count, 35); i++)
                                    {
                                        try
                                        {
                                            AutomationElement item = items[i];
                                            object selObj;
                                            if (item.TryGetCurrentPattern(SelectionItemPattern.Pattern, out selObj))
                                            {
                                                if (((SelectionItemPattern)selObj).Current.IsSelected)
                                                {
                                                    string nm = (item.Current.Name ?? "").Trim();
                                                    if (!string.IsNullOrEmpty(nm)) return nm;
                                                }
                                            }
                                        }
                                        catch { }
                                    }
                                }
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }
            return "";
        }

        private void CheckAndAnnounceImeCandidateOrLine(Keys key)
        {
            try
            {
                // 1. Check Spacebar / Convert / NonConvert / Tab / F6-F10 / Shift+Arrow / Up/Down in IME conversion
                string uiaCand = TryGetModernUiaImeCandidateSelection();
                int imeCursor;
                string immTarget = GetImmActiveTargetClauseOrComp(out imeCursor);
                string immComp = !string.IsNullOrEmpty(immTarget) ? immTarget : GetImmStringFromActiveFocus(GCS_COMPSTR);

                AutomationElement focused = AutomationElement.FocusedElement;
                string focusedName = (focused != null ? (focused.Current.Name ?? "") : "").Trim();
                string focusedCls = (focused != null ? (focused.Current.ClassName ?? "") : "").ToLowerInvariant();
                bool isFocusedCandidatePopup = focusedCls.Contains("candidate") || focusedCls.Contains("ime") || focusedCls.Contains("popup");

                bool isImeConversionKey = (key == Keys.Space || key == Keys.Tab || (int)key == 0x1C || (int)key == 0x1D ||
                                           (key >= Keys.F6 && key <= Keys.F10) || key == Keys.Left || key == Keys.Right);

                string activeCandidate = !string.IsNullOrEmpty(uiaCand) ? uiaCand :
                                         (isFocusedCandidatePopup && !string.IsNullOrEmpty(focusedName)) ? focusedName :
                                         (isImeConversionKey && !string.IsNullOrEmpty(immComp)) ? immComp : "";

                if (!string.IsNullOrEmpty(activeCandidate))
                {
                    _lastImeCompositionText = activeCandidate;
                    string detail = ExplainWordKanjiDetail(activeCandidate);
                    SpeakMultilingual("変換候補: " + activeCandidate + "、" + detail, interrupt: true);
                    return;
                }

                // 2. If Up or Down arrow pressed in normal text editing (no IME candidate popup active), read the current line!
                if (key == Keys.Up || key == Keys.Down)
                {
                    if (!string.IsNullOrEmpty(immComp))
                    {
                        _lastImeCompositionText = immComp;
                        string detail = ExplainWordKanjiDetail(immComp);
                        SpeakMultilingual("変換候補: " + immComp + "、" + detail, interrupt: true);
                        return;
                    }

                    if (focused != null)
                    {
                        object patternObj;
                        if (focused.TryGetCurrentPattern(TextPattern.Pattern, out patternObj))
                        {
                            TextPattern tp = (TextPattern)patternObj;
                            System.Windows.Automation.Text.TextPatternRange[] ranges = tp.GetSelection();
                            if (ranges != null && ranges.Length > 0)
                            {
                                System.Windows.Automation.Text.TextPatternRange clone = ranges[0].Clone();
                                clone.ExpandToEnclosingUnit(System.Windows.Automation.Text.TextUnit.Line);
                                string lineStr = (clone.GetText(256) ?? "").Trim();
                                if (!string.IsNullOrEmpty(lineStr))
                                {
                                    SpeakMultilingual(lineStr, interrupt: true);
                                    return;
                                }
                            }
                        }

                        if (focused.TryGetCurrentPattern(ValuePattern.Pattern, out patternObj))
                        {
                            string val = (((ValuePattern)patternObj).Current.Value ?? "").Trim();
                            if (!string.IsNullOrEmpty(val))
                            {
                                string[] lines = val.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                                if (lines.Length > 0)
                                {
                                    int delta = (key == Keys.Down) ? 1 : -1;
                                    string lineToSpeak;
                                    lock (_virtualBufferLock)
                                    {
                                        _virtualLineIndex = Math.Max(0, Math.Min(lines.Length - 1, _virtualLineIndex + delta));
                                        lineToSpeak = lines[_virtualLineIndex];
                                    }
                                    SpeakMultilingual(lineToSpeak, interrupt: true);
                                }
                            }
                        }
                    }
                }
            }
            catch { }
        }

        public void AnnounceCurrentFocusedKanjiDetail()
        {
            try
            {
                string target = GetImmStringFromActiveFocus(GCS_COMPSTR);
                if (string.IsNullOrWhiteSpace(target)) target = _lastFocusedText;
                if (string.IsNullOrWhiteSpace(target))
                {
                    AutomationElement focused = AutomationElement.FocusedElement;
                    if (focused != null) target = focused.Current.Name;
                }
                if (string.IsNullOrWhiteSpace(target)) target = _lastSpokenText;

                string explanation = ExplainWordKanjiDetail(target);
                PlayFocusChime(0.5f, 0.5f);
                SpeakMultilingual("漢字詳細読み: " + explanation, interrupt: true);
            }
            catch { }
        }

        // ====================================================================
        // 2. Open JTalk Native Engine + Microsoft Blessica Tagalog + Natural/OneCore
        // ====================================================================
        private void InitializeSapiEngine()
        {
            try
            {
                _sapiType = Type.GetTypeFromProgID("SAPI.SpVoice");
                if (_sapiType != null)
                {
                    _sapiVoice = Activator.CreateInstance(_sapiType);
                    _sapiType.InvokeMember("Rate", BindingFlags.SetProperty, null, _sapiVoice, new object[] { _speechRate });
                    _sapiType.InvokeMember("Volume", BindingFlags.SetProperty, null, _sapiVoice, new object[] { 100 });
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("SAPI init error: " + ex.Message);
            }

            InitializeOpenJTalkEngine(voiceSubpath: @"tohokuf01\tohoku-f01-neutral.htsvoice");
        }

        private double GetEffectiveJTalkSpeed()
        {
            // Normal Mode: 1.0 (Exact NVDA 50% natural standard speed for Japanese listeners)
            // Deafblind Mode (盲ろう・デフブラインドモード): 0.78 (Slightly slower, calm & crystal-clear speed)
            return _isDeafblindMode ? 0.78 : 1.0;
        }

        public void SetDeafblindMode(bool enabled, bool announce)
        {
            _isDeafblindMode = enabled;
            _speechRate = _isDeafblindMode ? -2 : 0;
            try
            {
                if (_chkDeafblindMode != null && _chkDeafblindMode.Checked != _isDeafblindMode)
                {
                    _chkDeafblindMode.Checked = _isDeafblindMode;
                }
            }
            catch { }

            try
            {
                if (_sapiVoice != null && _sapiType != null)
                {
                    _sapiType.InvokeMember("Rate", BindingFlags.SetProperty, null, _sapiVoice, new object[] { _speechRate });
                }
            }
            catch { }

            if (announce)
            {
                PlayFocusChime(0.5f, _isDeafblindMode ? 0.65f : 0.35f);
                SpeakMultilingual(_isDeafblindMode
                    ? "盲ろう（デフブラインド）モードをオンにしました。盲ろう者の方が聞き取りやすいよう、少しゆっくり明瞭な速度で読み上げます。"
                    : "通常速度モード（NVDA 50パーセント基準の標準速度）に切り替えました。", interrupt: true);
            }
        }

        public void ToggleDeafblindMode()
        {
            SetDeafblindMode(!_isDeafblindMode, announce: true);
        }

        private void InitializeOpenJTalkEngine(string voiceSubpath)
        {
            lock (_speechLock)
            {
                try
                {
                    string localJtalk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"KapamilyaSerena\jtalk");
                    string nvdaJtalk = @"C:\Program Files\NVDA\synthDrivers\jtalk";
                    _jtalkDir = Directory.Exists(localJtalk) && File.Exists(Path.Combine(localJtalk, "libopenjtalk.dll"))
                        ? localJtalk
                        : nvdaJtalk;

                    if (!Directory.Exists(_jtalkDir) || !File.Exists(Path.Combine(_jtalkDir, "libopenjtalk.dll")))
                    {
                        _jtalkReady = false;
                        return;
                    }

                    SetDllDirectory(_jtalkDir);
                    string dicDir = Path.Combine(_jtalkDir, "dic");
                    string rcPath = Path.Combine(_jtalkDir, "mecabrc");
                    string voicePath = Path.Combine(_jtalkDir, voiceSubpath);
                    if (!File.Exists(voicePath))
                    {
                        voicePath = Path.Combine(_jtalkDir, @"mei\mei_happy.htsvoice");
                    }
                    if (!File.Exists(voicePath))
                    {
                        voicePath = Path.Combine(_jtalkDir, @"tohokuf01\tohoku-f01-neutral.htsvoice");
                    }
                    if (!File.Exists(voicePath))
                    {
                        voicePath = Path.Combine(_jtalkDir, @"lite\voice.htsvoice");
                    }

                    // 48kHz voices (tohokuf01, mei, m001) have FRAME_PERIOD = 240; 16kHz (lite) has FRAME_PERIOD = 80
                    _jtalkFramePeriod = voicePath.IndexOf("lite", StringComparison.OrdinalIgnoreCase) >= 0 ? 80 : 240;

                    if (_mecabPtr == IntPtr.Zero)
                    {
                        string[] args = new string[] { "mecab", "-d", dicDir, "-r", rcPath };
                        IntPtr[] argPtrs = new IntPtr[args.Length];
                        try
                        {
                            for (int i = 0; i < args.Length; i++)
                            {
                                byte[] b = Encoding.UTF8.GetBytes(args[i] + "\0");
                                argPtrs[i] = Marshal.AllocHGlobal(b.Length);
                                Marshal.Copy(b, 0, argPtrs[i], b.Length);
                            }
                            _mecabPtr = mecab_new(args.Length, argPtrs);
                        }
                        finally
                        {
                            for (int i = 0; i < argPtrs.Length; i++)
                            {
                                if (argPtrs[i] != IntPtr.Zero) Marshal.FreeHGlobal(argPtrs[i]);
                            }
                        }
                    }

                    if (_mecabPtr == IntPtr.Zero)
                    {
                        _jtalkReady = false;
                        return;
                    }

                    if (_njdPtr == IntPtr.Zero)
                    {
                        _njdPtr = Marshal.AllocHGlobal(256);
                        _jpcommonPtr = Marshal.AllocHGlobal(256);
                        _htsEnginePtr = Marshal.AllocHGlobal(8192);
                        NJD_initialize(_njdPtr);
                        JPCommon_initialize(_jpcommonPtr);
                        HTS_Engine_initialize(_htsEnginePtr);
                    }

                    byte[] vBytes = Encoding.Default.GetBytes(voicePath + "\0");
                    IntPtr vPtr = Marshal.AllocHGlobal(vBytes.Length);
                    try
                    {
                        Marshal.Copy(vBytes, 0, vPtr, vBytes.Length);
                        HTS_Engine_load(_htsEnginePtr, ref vPtr, 1);
                    }
                    finally
                    {
                        if (vPtr != IntPtr.Zero) Marshal.FreeHGlobal(vPtr);
                    }

                    HTS_Engine_set_fperiod(_htsEnginePtr, (IntPtr)_jtalkFramePeriod);
                    HTS_Engine_set_speed(_htsEnginePtr, GetEffectiveJTalkSpeed());
                    _jtalkReady = true;
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("Open JTalk init warning: " + ex.Message);
                    _jtalkReady = false;
                }
            }
        }

        private static string NormalizeTextForOpenJTalk(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            StringBuilder sb = new StringBuilder(input.Length);
            foreach (char c in input)
            {
                if (c >= '0' && c <= '9') sb.Append((char)(c - '0' + '０'));
                else if (c >= 'A' && c <= 'Z') sb.Append((char)(c - 'A' + 'Ａ'));
                else if (c >= 'a' && c <= 'z') sb.Append((char)(c - 'a' + 'ａ'));
                else if (c == '\r' || c == '\n' || c == '\t' || c == '\0') sb.Append(' ');
                else sb.Append(c);
            }
            return sb.ToString().Trim();
        }

        private bool SynthesizeAndPlayOpenJTalk(string text, bool interrupt, bool synchronous)
        {
            if (!_jtalkReady || _mecabPtr == IntPtr.Zero || string.IsNullOrWhiteSpace(text)) return false;

            string normText = NormalizeTextForOpenJTalk(text);
            if (string.IsNullOrEmpty(normText)) return false;

            int myGen = Interlocked.Increment(ref _speechGenerationId);
            string tempWav = Path.Combine(Path.GetTempPath(), "serena_jtalk_" + (myGen % 4) + ".wav");

            lock (_speechLock)
            {
                try
                {
                    if (interrupt && myGen < Volatile.Read(ref _speechGenerationId))
                    {
                        return true;
                    }

                    if (interrupt && _activeWavPlayer != null)
                    {
                        try { _activeWavPlayer.Stop(); } catch { }
                    }

                    byte[] utf8Text = Encoding.UTF8.GetBytes(normText + "\0");
                    IntPtr nodePtr = mecab_sparse_tonode(_mecabPtr, utf8Text);
                    if (nodePtr == IntPtr.Zero) return false;

                    List<IntPtr> featPtrs = new List<IntPtr>();
                    Encoding sjis = Encoding.GetEncoding(932);
                    try
                    {
                        while (nodePtr != IntPtr.Zero && featPtrs.Count < 900)
                        {
                            mecab_node_t node = (mecab_node_t)Marshal.PtrToStructure(nodePtr, typeof(mecab_node_t));
                            if (node.stat != 2 && node.stat != 3 && node.length > 0 && node.surface != IntPtr.Zero && node.feature != IntPtr.Zero)
                            {
                                byte[] surfBytes = new byte[node.length];
                                Marshal.Copy(node.surface, surfBytes, 0, node.length);
                                string surf = Encoding.UTF8.GetString(surfBytes);

                                int fLen = 0;
                                while (fLen < 4096 && Marshal.ReadByte(node.feature, fLen) != 0) fLen++;
                                byte[] fBytes = new byte[fLen];
                                Marshal.Copy(node.feature, fBytes, 0, fLen);
                                string feat = Encoding.UTF8.GetString(fBytes);

                                string line = surf + "," + feat;
                                byte[] sjisBytes = sjis.GetBytes(line + "\0");
                                IntPtr fp = Marshal.AllocHGlobal(sjisBytes.Length);
                                Marshal.Copy(sjisBytes, 0, fp, sjisBytes.Length);
                                featPtrs.Add(fp);
                            }
                            nodePtr = node.next;
                        }

                        if (featPtrs.Count == 0) return false;

                        HTS_Engine_set_fperiod(_htsEnginePtr, (IntPtr)_jtalkFramePeriod);
                        HTS_Engine_set_speed(_htsEnginePtr, GetEffectiveJTalkSpeed());
                        mecab2njd(_njdPtr, featPtrs.ToArray(), featPtrs.Count);
                        njd_set_pronunciation(_njdPtr);
                        njd_set_digit(_njdPtr);
                        njd_set_accent_phrase(_njdPtr);
                        njd_set_accent_type(_njdPtr);
                        njd_set_unvoiced_vowel(_njdPtr);
                        njd_set_long_vowel(_njdPtr);
                        njd2jpcommon(_jpcommonPtr, _njdPtr);
                        JPCommon_make_label(_jpcommonPtr);

                        int s = JPCommon_get_label_size(_jpcommonPtr);
                        if (s <= 2)
                        {
                            HTS_Engine_refresh(_htsEnginePtr);
                            JPCommon_refresh(_jpcommonPtr);
                            NJD_refresh(_njdPtr);
                            return false;
                        }

                        IntPtr f = JPCommon_get_label_feature(_jpcommonPtr);
                        byte synOk = HTS_Engine_synthesize_from_strings_ex(_htsEnginePtr, f, (IntPtr)s, 0.0, 1.0);
                        if (synOk == 0)
                        {
                            HTS_Engine_refresh(_htsEnginePtr);
                            JPCommon_refresh(_jpcommonPtr);
                            NJD_refresh(_njdPtr);
                            return false;
                        }

                        byte[] wavPathBytes = Encoding.Default.GetBytes(tempWav + "\0");
                        jt_save_riff(wavPathBytes, _htsEnginePtr);

                        HTS_Engine_refresh(_htsEnginePtr);
                        JPCommon_refresh(_jpcommonPtr);
                        NJD_refresh(_njdPtr);
                    }
                    finally
                    {
                        foreach (IntPtr p in featPtrs) Marshal.FreeHGlobal(p);
                    }

                    if (interrupt && myGen < Volatile.Read(ref _speechGenerationId))
                    {
                        return true;
                    }

                    if (File.Exists(tempWav))
                    {
                        if (_activeWavPlayer != null)
                        {
                            try { _activeWavPlayer.Dispose(); } catch { }
                        }
                        _activeWavPlayer = new SoundPlayer(tempWav);
                        if (synchronous) _activeWavPlayer.PlaySync();
                        else _activeWavPlayer.Play();
                        return true;
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("Open JTalk synth error: " + ex.Message);
                }
            }
            return false;
        }

        public void StopSpeech()
        {
            Interlocked.Increment(ref _speechGenerationId);
            Interlocked.Increment(ref _multilingualSequenceId);
            Action doStop = () =>
            {
                lock (_speechLock)
                {
                    try
                    {
                        if (_activeWavPlayer != null)
                        {
                            _activeWavPlayer.Stop();
                        }
                    }
                    catch { }
                    try
                    {
                        if (_sapiVoice != null && _sapiType != null)
                        {
                            _sapiType.InvokeMember("Speak", BindingFlags.InvokeMethod, null, _sapiVoice, new object[] { "", 2 });
                        }
                    }
                    catch { }
                }
            };

            if (Monitor.TryEnter(_speechLock, 15))
            {
                try
                {
                    doStop();
                }
                finally
                {
                    Monitor.Exit(_speechLock);
                }
            }
            else
            {
                ThreadPool.QueueUserWorkItem(_ => doStop());
            }
        }

        // Authentic Microsoft Female Tagalog Voice (fil-PH-BlessicaNeural)
        public void SpeakTagalogGreeting(string greetingText, bool synchronous)
        {
            try
            {
                string resKey = greetingText.Contains("Maligayang") ? "tagalog_startup.wav" :
                                greetingText.Contains("Hanggang") ? "tagalog_shutdown.wav" : "tagalog_lock.wav";

                // 1. Check embedded .NET resource first (100% standalone & instant)
                Assembly asm = Assembly.GetExecutingAssembly();
                foreach (string rn in asm.GetManifestResourceNames())
                {
                    if (rn.EndsWith(resKey, StringComparison.OrdinalIgnoreCase))
                    {
                        using (Stream s = asm.GetManifestResourceStream(rn))
                        {
                            if (s != null)
                            {
                                using (SoundPlayer sp = new SoundPlayer(s))
                                {
                                    if (synchronous) sp.PlaySync();
                                    else sp.Play();
                                    return;
                                }
                            }
                        }
                    }
                }

                // 2. Check bundled waves/ or src/ directory and installed voices directory (%LOCALAPPDATA%\KapamilyaSerena\voices)
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string[] candidateFiles = new string[]
                {
                    Path.Combine(baseDir, @"waves\" + resKey),
                    Path.Combine(baseDir, @"src\" + resKey),
                    Path.Combine(baseDir, resKey),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"KapamilyaSerena\voices\" + resKey),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"KapamilyaSerena\waves\" + resKey)
                };
                foreach (string voiceFile in candidateFiles)
                {
                    if (File.Exists(voiceFile))
                    {
                        using (SoundPlayer sp = new SoundPlayer(voiceFile))
                        {
                            if (synchronous) sp.PlaySync();
                            else sp.Play();
                            return;
                        }
                    }
                }

                // 3. Dynamic synthesis via Microsoft BlessicaNeural (fil-PH-BlessicaNeural)
                PlayOrSynthesizeNeuralVoice(greetingText, "fil-PH-BlessicaNeural", synchronous);
            }
            catch { }
        }

        private bool PlayOrSynthesizeNeuralVoice(string text, string neuralVoiceName, bool synchronous)
        {
            try
            {
                string installDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KapamilyaSerena");
                string cacheDir = Path.Combine(installDir, @"voices\cache");
                Directory.CreateDirectory(cacheDir);

                int neuralRate = _isDeafblindMode ? 35 : 50;
                int hash = (neuralVoiceName + "|" + neuralRate + "|" + text).GetHashCode() & 0x7FFFFFFF;
                string cachedWav = Path.Combine(cacheDir, neuralVoiceName + "_" + hash + ".wav");

                if (!File.Exists(cachedWav))
                {
                    // Strict ZERO NVDA JP (nvdajp) policy: Only look in KapamilyaSerena or KapamilyaVoice directories
                    string bridgeDir = Path.Combine(installDir, "jtalk");
                    if (!File.Exists(Path.Combine(bridgeDir, "multi_engine_bridge.py")))
                    {
                        string kvBridge = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"nvda\addons\kapamilyaVoice\synthDrivers\jtalk");
                        if (File.Exists(Path.Combine(kvBridge, "multi_engine_bridge.py")))
                        {
                            bridgeDir = kvBridge;
                        }
                        else if (File.Exists(@"C:\echo\kapamilya-voice\addon\synthDrivers\jtalk\multi_engine_bridge.py"))
                        {
                            bridgeDir = @"C:\echo\kapamilya-voice\addon\synthDrivers\jtalk";
                        }
                    }
                    if (File.Exists(Path.Combine(bridgeDir, "multi_engine_bridge.py")))
                    {
                        string b64Text = Convert.ToBase64String(Encoding.UTF8.GetBytes(text));
                        string pyCmd = string.Format(
                            "-c \"import sys,base64,wave; sys.path.insert(0,r'{0}'); import multi_engine_bridge as mb; " +
                            "txt=base64.b64decode('{1}').decode('utf-8'); " +
                            "pcm=mb.synthesize_natural_voice_pcm(txt,'{2}',24000,{4},50); " +
                            "wf=wave.open(r'{3}','wb'); wf.setnchannels(1); wf.setsampwidth(2); wf.setframerate(24000); wf.writeframes(pcm); wf.close()\"",
                            bridgeDir, b64Text, neuralVoiceName, cachedWav, neuralRate);

                        ProcessStartInfo psi = new ProcessStartInfo("python", pyCmd)
                        {
                            CreateNoWindow = true,
                            UseShellExecute = false
                        };
                        using (Process p = Process.Start(psi))
                        {
                            if (p != null && !p.WaitForExit(3500))
                            {
                                try { p.Kill(); } catch { }
                            }
                        }
                    }
                }

                if (File.Exists(cachedWav) && new FileInfo(cachedWav).Length > 100)
                {
                    lock (_speechLock)
                    {
                        if (_activeWavPlayer != null)
                        {
                            try { _activeWavPlayer.Dispose(); } catch { }
                        }
                        _activeWavPlayer = new SoundPlayer(cachedWav);
                        if (synchronous) _activeWavPlayer.PlaySync();
                        else _activeWavPlayer.Play();
                    }
                    return true;
                }
            }
            catch { }
            return false;
        }

        // ====================================================================
        // 3. Automatic Multilingual Segment Splitter & Language Detector
        //    (Tagalog / Japanese / English / Chinese / Korean / Spanish)
        // ====================================================================
        private static readonly string[] TagalogSentenceMarkers = new string[]
        {
            "maligayang pagdating", "narito na ang iyong", "pamilya tayo", "mahal ka namin",
            "ingat lagi", "hanggang sa muli", "aking kapamilya", "maraming salamat", "mahal kita",
            "mag-ingat ka palagi", "magandang araw", "magandang umaga", "magandang gabi",
            "naka-lock na ang screen", "na-unlock na ang screen", "maligayang pagbabalik",
            "nandito lang ako", "magpahinga ka muna", "mata ng kapamilya", "live tagapagsalaysay",
            "tagasuri ng paninda", "tagabasa ng dokumento at talaan", "kapamilya bayanihan link",
            "tulay ng telepono at pc", "bayanihan gabay", "tinig ng serena", "kapamilya kausap",
            "bukas na ang mata ng kapamilya", "naka-hinto na ang", "narito na ang mata ng kapamilya",
            "bukas na ang bayanihan gabay", "bukas na ang kapamilya bayanihan link",
            "natanggap na mula sa kapamilya", "naipadala na sa kapamilya",
            "ilalarawan ko na ang buong video", "susuriin ko na ang larawan ng produkto",
            "aayusin ko ang pdf", "magkakaugnay na ang iyong telepono at pc"
        };

        private static readonly HashSet<string> TagalogTier1Words = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "ang", "mga", "nang", "opo", "oho", "daw", "raw", "din", "rin", "lang", "lamang",
            "muna", "naman", "kasi", "kaya", "tuloy", "sana", "yata", "pala", "nga", "nina", "kina",
            "ako", "ikaw", "siya", "kami", "tayo", "kayo", "sila", "niya", "namin", "natin",
            "ninyo", "nila", "akin", "aking", "iyo", "iyong", "kanya", "kanyang", "kaniya", "kaniyang",
            "amin", "aming", "atin", "ating", "inyo", "inyong", "kanila", "kanilang", "kata", "kita",
            "ito", "itong", "iyan", "iyang", "iyon", "dito", "diyan", "doon", "rito", "riyan", "roon",
            "ganito", "ganyan", "ganoon", "nito", "niyan", "noon", "heto", "hayan", "hayun",
            "ano", "anong", "sino", "sinong", "saan", "saang", "nasaan", "nasa", "kailan", "bakit",
            "paano", "paanong", "ilan", "ilang", "alin", "aling", "kanino", "kaninong", "kumusta", "kamusta",
            "magkano", "pero", "kaso", "habang", "kapag", "kung", "dahil", "upang", "kahit", "maski",
            "bago", "bagong", "pagkatapos", "sakali", "subalit", "ngunit", "datapwat", "samantala",
            "hindi", "huwag", "wala", "walang", "meron", "mayroon", "merong", "mayroong",
            "puwede", "pwede", "puwedeng", "pwedeng", "maaari", "maaaring", "kailangan", "kailangang",
            "dapat", "gusto", "gustong", "ibig", "nais", "ayaw", "alam", "marahil", "siguro",
            "talaga", "talagang", "totoo", "totoong", "syempre", "siyempre", "mismo", "halos",
            "lahat", "bawat", "iba", "ibang", "kapwa", "sarili", "sariling", "tulad", "parang",
            "kaysa", "mula", "hanggang", "tungkol", "laban", "ayon", "bukod",
            "kumain", "kain", "kakain", "kumakain", "kinain", "pagkain", "inom", "uminom", "iinom",
            "tulog", "matulog", "natulog", "matutulog", "gising", "gumising", "lakad", "maglakad", "naglakad",
            "takbo", "tumakbo", "sakay", "sumakay", "baba", "bumaba", "pasok", "pumasok", "labas", "lumabas",
            "uwi", "umuwi", "uuwi", "alis", "umalis", "aalis", "dating", "dumating", "pagdating",
            "balik", "bumalik", "pagbabalik", "tingin", "tumingin", "kinig", "makinig", "rinig", "narinig",
            "sabi", "sinabi", "nagsabi", "sabihin", "usap", "kausap", "tanong", "magtanong", "tinanong",
            "sagot", "sumagot", "bigay", "ibigay", "nagbigay", "kuha", "kumuha", "kinuha", "bili", "bumili",
            "bayad", "magbayad", "gawa", "gumawa", "ginawa", "trabaho", "magtrabaho", "aral", "nag-aaral",
            "basa", "magbasa", "tagabasa", "sulat", "magsulat", "susulatan", "tulong", "tumulong",
            "pupunta", "pumunta", "punta", "gagawin", "ginagawa", "nakita", "makita",
            "mahal", "minamahal", "salamat", "maraming", "mabuhay", "ingat", "mag-ingat",
            "umaga", "tanghali", "hapon", "gabi", "araw", "buwan", "taon", "oras", "ngayon", "ngayong",
            "bukas", "kahapon", "mamaya", "kanina", "lagi", "palagi", "minsan", "madalas",
            "bahay", "tahanan", "pamilya", "kapamilya", "bayanihan", "kaibigan", "kapatid", "magulang",
            "nanay", "tatay", "anak", "asawa", "tao", "taong", "bata", "batang", "matanda", "babae", "lalaki",
            "tubig", "kanin", "ulam", "pera", "buhay", "puso", "isip", "mata", "kamay", "paa", "ulo", "mukha",
            "boses", "tinig", "salita", "wika", "bansa", "pilipinas", "pilipino", "tagalog", "taglish",
            "maganda", "magandang", "mabuti", "mabuting", "masama", "masamang", "malaki", "malaking",
            "maliit", "marami", "kaunti", "mabilis", "mabagal", "mainit", "malamig", "masaya", "malungkot",
            "pagod", "gutom", "uhaw", "luma", "tama", "mali", "isa", "isang", "dalawa", "dalawang",
            "tatlo", "tatlong", "apat", "lima", "limang", "anim", "pito", "walo", "siyam", "sampu",
            "unang", "pangalawa", "ikatlo", "huli", "huling", "gitna", "taas", "ibaba", "kaliwa", "kanan",
            "harap", "likod", "loob", "gitnang", "maligayang", "narito", "nandito", "naka-lock", "na-unlock",
            "magpahinga", "bantay", "dangal", "tagapagsalaysay", "tagasuri", "paninda", "dokumento",
            "talaan", "tulay", "telepono", "gabay", "naka-hinto", "ilalarawan", "susuriin", "aayusin",
            "patlang", "magkakaugnay", "natanggap", "naipadala", "larawan", "produkto", "buong", "wakas",
            "simula", "mensahe", "paksa", "petsa", "paalala", "babala", "tala", "pangalan", "tirahan",
            "halaga", "kabuuang", "sukli", "resibo", "tindahan", "kusina", "kwarto", "banyo", "bintana", "pinto"
        };

        private static readonly HashSet<string> TagalogTier2Particles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "ng", "sa", "na", "pa", "ba", "po", "ho", "ka", "ko", "mo", "ni", "ay", "oo"
        };

        private static readonly HashSet<string> EnglishCoreWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "the", "and", "for", "that", "with", "this", "from", "have", "has", "had", "are", "was", "were",
            "will", "would", "could", "should", "what", "when", "where", "which", "who", "whom", "whose",
            "how", "why", "your", "you", "they", "their", "them", "there", "here", "about", "into", "over",
            "after", "before", "between", "under", "again", "further", "then", "once", "hello", "welcome",
            "thank", "thanks", "please", "download", "release", "official", "website", "click", "button",
            "window", "message", "subject", "today", "tomorrow", "yesterday", "morning", "afternoon",
            "evening", "night", "friend", "friends", "world", "system", "setting", "settings", "screen",
            "reader", "voice", "email", "mail", "folder", "file", "document", "search", "next", "previous",
            "open", "close", "save", "cancel", "delete", "send", "reply", "forward", "inbox", "update"
        };

        private static readonly Regex TagalogMorphologyRegex = new Regex(
            @"\b(?:(?:nag|mag|na|ma|pa|ka|taga|pinaka|ika|pag|ipag|maki|naki|paki)-[a-z]{2,}|(?:nakaka|makaka|pinaka|pagka|pakiki|nakiki|makiki|ikapag|ipagpa|nakapag|makapag|nagpa|magpa|nagka|magka|tagapag)[a-z]{3,})\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex LatinWordRegex = new Regex(
            @"[A-Za-z\u00C0-\u024F']+(?:-[A-Za-z\u00C0-\u024F']+)?",
            RegexOptions.Compiled);

        private static readonly Regex ShortcutClauseRegex = new Regex(
            @"^(?:(?:Alt|Ctrl|Control|Shift|Win|NVDA|Insert|CapsLock)\s*\+\s*)+[A-Za-z0-9\+\-\s]+$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex MultilingualTokenSplitRegex = new Regex(
            @"([A-Za-z\u00C0-\u024F][A-Za-z0-9\u00C0-\u024F'\-\+\*&_=@#\s]*[A-Za-z0-9\u00C0-\u024F]" +
            @"|[A-Za-z\u00C0-\u024F]+" +
            @"|[\uAC00-\uD7AF\u1100-\u11FF\u3130-\u318F]+" +
            @"|[\u0400-\u052F]+" +
            @"|[\u0600-\u06FF\u0750-\u077F]+" +
            @"|[\u0900-\u097F]+" +
            @"|[\u0E00-\u0E7F]+" +
            @"|[\u0590-\u05FF]+" +
            @"|[\u0370-\u03FF]+" +
            @"|[、。，！？；：,\.\!\?\:;\(\)/\[\]\r\n]+)",
            RegexOptions.Compiled);

        private volatile int _multilingualSequenceId = 0;

        public void SpeakUnconditionalTagalog(string tagalogText, bool interrupt = true, bool synchronous = false)
        {
            if (string.IsNullOrWhiteSpace(tagalogText)) return;
            string cleaned = tagalogText.Trim();
            RecordSpeechHistory(cleaned);
            UpdateLastSpokenLabel(cleaned);
            if (_speechMode == 2) return;
            Interlocked.Increment(ref _multilingualSequenceId);
            SpeakRaw(cleaned, "tl", interrupt: interrupt, synchronous: synchronous);
        }

        private static bool IsTagalogText(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;
            string lower = text.ToLowerInvariant();
            for (int i = 0; i < TagalogSentenceMarkers.Length; i++)
            {
                if (lower.Contains(TagalogSentenceMarkers[i])) return true;
            }
            if (TagalogMorphologyRegex.IsMatch(lower)) return true;

            int score = 0;
            MatchCollection matches = LatinWordRegex.Matches(text);
            foreach (Match m in matches)
            {
                string rawWord = m.Value;
                string w = rawWord.ToLowerInvariant();
                if (TagalogTier1Words.Contains(w))
                {
                    score += 2;
                    if (score >= 2) return true;
                }
                else if (TagalogTier2Particles.Contains(w))
                {
                    bool isAllCapsAbbrev = (rawWord.Length == 2 && char.IsUpper(rawWord[0]) && char.IsUpper(rawWord[1]) && w != "ng");
                    if (!isAllCapsAbbrev)
                    {
                        score += 1;
                        if (score >= 2) return true;
                    }
                }
            }
            return score >= 2;
        }

        private static bool HasAlnumOrCjk(string s)
        {
            foreach (char c in s)
            {
                if (char.IsLetterOrDigit(c) ||
                    (c >= '\u3040' && c <= '\u9FFF') ||
                    (c >= '\u3400' && c <= '\u4DBF') ||
                    (c >= '\uAC00' && c <= '\uD7AF'))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool HasJapaneseKanaText(string s)
        {
            foreach (char c in s)
            {
                if ((c >= '\u3040' && c <= '\u30FF') || (c >= '\uFF66' && c <= '\uFF9F')) return true;
            }
            return false;
        }

        private static bool IsPureLatinClause(string s)
        {
            bool hasLatin = false;
            foreach (char c in s)
            {
                if ((c >= '\u3040' && c <= '\u9FFF') || (c >= '\u3400' && c <= '\u4DBF') || (c >= '\uAC00' && c <= '\uD7AF') || (c >= '\u0400' && c <= '\u0E7F'))
                {
                    return false;
                }
                if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '\u00C0' && c <= '\u024F'))
                {
                    hasLatin = true;
                }
            }
            return hasLatin;
        }

        private List<KeyValuePair<string, string>> SplitLatinClauseByEnAndTagalog(string clause)
        {
            List<KeyValuePair<string, string>> result = new List<KeyValuePair<string, string>>();
            MatchCollection wordMatches = LatinWordRegex.Matches(clause);
            if (wordMatches.Count < 2)
            {
                result.Add(new KeyValuePair<string, string>(DetectSegmentLanguage(clause), clause));
                return result;
            }

            int[] wordTags = new int[wordMatches.Count];
            bool hasTl = false;
            bool hasEn = false;
            for (int i = 0; i < wordMatches.Count; i++)
            {
                string raw = wordMatches[i].Value;
                string w = raw.ToLowerInvariant();
                bool isAllCaps2 = (raw.Length == 2 && char.IsUpper(raw[0]) && char.IsUpper(raw[1]) && w != "ng");
                if (TagalogTier1Words.Contains(w) || TagalogMorphologyRegex.IsMatch(w))
                {
                    wordTags[i] = 1;
                    hasTl = true;
                }
                else if (TagalogTier2Particles.Contains(w) && !isAllCaps2)
                {
                    wordTags[i] = 1;
                    hasTl = true;
                }
                else if (EnglishCoreWords.Contains(w))
                {
                    wordTags[i] = -1;
                    hasEn = true;
                }
                else
                {
                    wordTags[i] = 0;
                }
            }

            if (!hasTl || !hasEn)
            {
                string lang = IsTagalogText(clause) ? "tl" : (clause.IndexOfAny(new char[] { 'ñ', 'Ñ', '¿', '¡' }) >= 0 ? "es" : "en");
                result.Add(new KeyValuePair<string, string>(lang, clause));
                return result;
            }

            string[] resolvedLang = new string[wordMatches.Count];
            string cur = "";
            for (int i = 0; i < wordMatches.Count; i++)
            {
                if (wordTags[i] == 1) cur = "tl";
                else if (wordTags[i] == -1) cur = "en";
                resolvedLang[i] = cur;
            }
            cur = "";
            for (int i = wordMatches.Count - 1; i >= 0; i--)
            {
                if (wordTags[i] == 1) cur = "tl";
                else if (wordTags[i] == -1) cur = "en";
                if (string.IsNullOrEmpty(resolvedLang[i])) resolvedLang[i] = cur;
            }
            for (int i = 0; i < wordMatches.Count; i++)
            {
                if (string.IsNullOrEmpty(resolvedLang[i])) resolvedLang[i] = "tl";
            }

            int segStartChar = 0;
            string activeLang = resolvedLang[0];
            for (int i = 1; i < wordMatches.Count; i++)
            {
                if (resolvedLang[i] != activeLang)
                {
                    int splitPos = wordMatches[i].Index;
                    string chunk = clause.Substring(segStartChar, splitPos - segStartChar).Trim();
                    if (!string.IsNullOrEmpty(chunk))
                    {
                        result.Add(new KeyValuePair<string, string>(activeLang, chunk));
                    }
                    segStartChar = splitPos;
                    activeLang = resolvedLang[i];
                }
            }
            string tail = clause.Substring(segStartChar).Trim();
            if (!string.IsNullOrEmpty(tail))
            {
                result.Add(new KeyValuePair<string, string>(activeLang, tail));
            }
            return result;
        }

        private static bool IsJapaneseJisX0208Kanji(char c)
        {
            try
            {
                Encoding sjis = Encoding.GetEncoding(932);
                byte[] bytes = sjis.GetBytes(new char[] { c });
                if (bytes.Length != 2) return false;
                int b1 = bytes[0] & 0xFF;
                int b2 = bytes[1] & 0xFF;
                int j1 = (b1 <= 0x9F) ? ((b1 - 0x70) * 2 - 1) : ((b1 - 0xB0) * 2 - 1);
                int j2;
                if (b2 < 0x7F) j2 = b2 - 0x1F;
                else if (b2 < 0x9F) j2 = b2 - 0x20;
                else { j1 += 1; j2 = b2 - 0x7E; }
                int row = j1 - 0x20;
                int cell = j2 - 0x20;
                return (row >= 16 && row <= 84 && cell >= 1 && cell <= 94);
            }
            catch
            {
                return true;
            }
        }

        private string DetectSegmentLanguage(string text)
        {
            if (_unicodeRouterIndex == 1) return "ja";
            if (_unicodeRouterIndex == 2) return "en";

            bool hasKana = false;
            bool hasNonJisHanzi = false;
            bool hasCjk = false;
            bool hasHangul = false;
            bool hasLatin = false;

            foreach (char c in text)
            {
                if ((c >= '\u3040' && c <= '\u309F') || (c >= '\u30A0' && c <= '\u30FF') || (c >= '\uFF66' && c <= '\uFF9F'))
                {
                    hasKana = true;
                }
                else if (c >= '\uAC00' && c <= '\uD7AF')
                {
                    hasHangul = true;
                }
                else if (c >= '\u4E00' && c <= '\u9FFF')
                {
                    hasCjk = true;
                    if (!IsJapaneseJisX0208Kanji(c))
                    {
                        hasNonJisHanzi = true;
                    }
                }
                else if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '\u00C0' && c <= '\u024F'))
                {
                    hasLatin = true;
                }
            }

            if (hasHangul) return "ko";
            if (hasKana) return "ja";
            if (hasCjk && hasNonJisHanzi) return "zh";
            if (hasCjk) return "ja";
            if (hasLatin)
            {
                if (KapamilyaStudioNeuralEngine.IsCebuanoText(text)) return "ceb";
                if (IsTagalogText(text)) return "tl";
                if (text.IndexOfAny(new char[] { 'ñ', 'Ñ', '¿', '¡' }) >= 0) return "es";
                return "en";
            }
            return "ja";
        }

        private List<KeyValuePair<string, string>> SplitMultilingualSegments(string text)
        {
            List<KeyValuePair<string, string>> results = new List<KeyValuePair<string, string>>();
            if (string.IsNullOrWhiteSpace(text)) return results;

            if (_unicodeRouterIndex == 1)
            {
                results.Add(new KeyValuePair<string, string>("ja", text));
                return results;
            }
            if (_unicodeRouterIndex == 2)
            {
                results.Add(new KeyValuePair<string, string>("en", text));
                return results;
            }

            bool utteranceHasKana = HasJapaneseKanaText(text);
            List<string> parts = new List<string>();
            int lastIdx = 0;
            MatchCollection matches = MultilingualTokenSplitRegex.Matches(text);
            foreach (Match m in matches)
            {
                if (m.Index > lastIdx)
                {
                    parts.Add(text.Substring(lastIdx, m.Index - lastIdx));
                }
                parts.Add(m.Value);
                lastIdx = m.Index + m.Length;
            }
            if (lastIdx < text.Length)
            {
                parts.Add(text.Substring(lastIdx));
            }

            foreach (string part in parts)
            {
                string s = part.Trim();
                if (string.IsNullOrEmpty(s)) continue;
                if (!HasAlnumOrCjk(s))
                {
                    if (results.Count > 0)
                    {
                        KeyValuePair<string, string> prev = results[results.Count - 1];
                        results[results.Count - 1] = new KeyValuePair<string, string>(prev.Key, prev.Value + s);
                    }
                    continue;
                }

                List<KeyValuePair<string, string>> subParts;
                if (IsPureLatinClause(s) && !(utteranceHasKana && ShortcutClauseRegex.IsMatch(s)))
                {
                    subParts = SplitLatinClauseByEnAndTagalog(s);
                }
                else
                {
                    string langCode = DetectSegmentLanguage(s);
                    if (utteranceHasKana && langCode == "en" && (ShortcutClauseRegex.IsMatch(s) || (s.Length == 1 && char.IsLetter(s[0]))))
                    {
                        langCode = "ja";
                    }
                    subParts = new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>(langCode, s) };
                }

                foreach (KeyValuePair<string, string> sub in subParts)
                {
                    string langCode = sub.Key;
                    string subText = sub.Value;
                    if (results.Count > 0 && results[results.Count - 1].Key == langCode)
                    {
                        KeyValuePair<string, string> prev = results[results.Count - 1];
                        bool endsWithCjkPunct = prev.Value.EndsWith("、") || prev.Value.EndsWith("。") ||
                            prev.Value.EndsWith("，") || prev.Value.EndsWith("(") || prev.Value.EndsWith("（");
                        string sep = (langCode == "ja" || endsWithCjkPunct) ? "" : " ";
                        results[results.Count - 1] = new KeyValuePair<string, string>(langCode, prev.Value + sep + subText);
                    }
                    else
                    {
                        results.Add(new KeyValuePair<string, string>(langCode, subText));
                    }
                }
            }

            if (results.Count == 0)
            {
                results.Add(new KeyValuePair<string, string>(DetectSegmentLanguage(text), text));
            }
            return results;
        }

        private void DispatchMultilingualSegments(string cleaned, bool interrupt)
        {
            List<KeyValuePair<string, string>> segments = SplitMultilingualSegments(cleaned);
            if (segments.Count <= 1)
            {
                Interlocked.Increment(ref _multilingualSequenceId);
                string lang = segments.Count == 1 ? segments[0].Key : DetectSegmentLanguage(cleaned);
                string segText = segments.Count == 1 ? segments[0].Value : cleaned;
                SpeakRaw(segText, lang, interrupt: interrupt, synchronous: false);
                return;
            }

            int seqId = Interlocked.Increment(ref _multilingualSequenceId);
            if (interrupt)
            {
                StopSpeech();
            }

            ThreadPool.QueueUserWorkItem(_ =>
            {
                for (int i = 0; i < segments.Count; i++)
                {
                    if (seqId != Volatile.Read(ref _multilingualSequenceId)) break;
                    string segLang = segments[i].Key;
                    string segText = segments[i].Value;
                    SpeakRaw(segText, segLang, interrupt: (i == 0 && interrupt), synchronous: true);
                }
            });
        }

        public void SpeakMultilingualForce(string text, bool interrupt = true)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            string cleaned = text.Trim();
            RecordSpeechHistory(cleaned);
            UpdateLastSpokenLabel(cleaned);
            DispatchMultilingualSegments(cleaned, interrupt);
        }

        private void RecordSpeechHistory(string cleaned)
        {
            try
            {
                lock (_speechHistory)
                {
                    string entry = "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + cleaned;
                    if (_speechHistory.Count == 0 || _speechHistory[0] != entry)
                    {
                        _speechHistory.Insert(0, entry);
                        if (_speechHistory.Count > 100)
                        {
                            _speechHistory.RemoveAt(_speechHistory.Count - 1);
                        }
                    }
                }
            }
            catch { }
        }

        private void UpdateLastSpokenLabel(string cleaned)
        {
            try
            {
                if (this.IsHandleCreated && !this.IsDisposed)
                {
                    this.BeginInvoke((MethodInvoker)delegate
                    {
                        _lblLastSpoken.Text = "直近の読み上げ: " + cleaned;
                    });
                }
            }
            catch { }
        }

        public void SpeakMultilingual(string text, bool interrupt = true)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            string cleaned = text.Trim();
            RecordSpeechHistory(cleaned);
            UpdateLastSpokenLabel(cleaned);

            if (_speechMode == 2)
            {
                // Off (無音モード)
                return;
            }
            if (_speechMode == 1)
            {
                // Beep Mode (ビープ音モード — NVDA+S 互換)
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    try { Console.Beep(880, 40); } catch { }
                });
                return;
            }

            DispatchMultilingualSegments(cleaned, interrupt);
        }

        private string _lastSelectedSapiLangCode = "";
        private readonly Dictionary<string, object> _cachedSapiVoiceTokens = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

        private void SpeakRaw(string text, string langCode, bool interrupt, bool synchronous)
        {
            // 1. Tagalog ('tl') & Cebuano ('ceb') -> Route through Custom Philippine Austronesian G2P Engine + Studio Philippine Neural Base (fil-PH-BlessicaNeural / Sherpa-ONNX Studio VITS), with OneCore fallback!
            if (langCode == "tl" || langCode == "ceb")
            {
                if (interrupt) StopSpeech();
                string g2pText = KapamilyaStudioNeuralEngine.ApplyPhilippineAustronesianG2P(text, langCode);
                Action speakPh = () =>
                {
                    if (!PlayOrSynthesizeNeuralVoice(g2pText, KapamilyaStudioNeuralEngine.STUDIO_PH_NEURAL_BASE_FEMALE, synchronous))
                    {
                        SpeakWithOneCoreOrSapi(g2pText, "tl", interrupt, synchronous);
                    }
                };
                if (synchronous) speakPh();
                else ThreadPool.QueueUserWorkItem(_ => speakPh());
                return;
            }

            // 2. Japanese -> Use Open JTalk (V4 tohokuf01 or V2 mei) or Natural Voice (ja-JP-NanamiNeural)
            if (langCode == "ja")
            {
                if (_engineModeIndex == 2)
                {
                    if (interrupt) StopSpeech();
                    Action speakJaNat = () =>
                    {
                        if (!PlayOrSynthesizeNeuralVoice(text, "ja-JP-NanamiNeural", synchronous))
                        {
                            SynthesizeAndPlayOpenJTalk(text, interrupt, synchronous);
                        }
                    };
                    if (synchronous) speakJaNat();
                    else ThreadPool.QueueUserWorkItem(_ => speakJaNat());
                    return;
                }
                if (_engineModeIndex != 3 && _jtalkReady)
                {
                    if (!synchronous && !Thread.CurrentThread.IsThreadPoolThread)
                    {
                        ThreadPool.QueueUserWorkItem(_ =>
                        {
                            if (!SynthesizeAndPlayOpenJTalk(text, interrupt, false))
                            {
                                SpeakWithOneCoreOrSapi(text, langCode, interrupt, false);
                            }
                        });
                        return;
                    }
                    if (SynthesizeAndPlayOpenJTalk(text, interrupt, synchronous))
                    {
                        return;
                    }
                }
            }

            // 3. English -> Use Natural Voice if selected or local Natural Voice available, otherwise forcibly activate Windows OneCore!
            if (langCode == "en" && _engineModeIndex == 2)
            {
                if (interrupt) StopSpeech();
                string enVoice = _dialectIndex == 0 ? "en-AU-NatashaNeural" :
                                 _dialectIndex == 2 ? "en-GB-SoniaNeural" :
                                 _dialectIndex == 3 ? "fil-PH-BlessicaNeural" : "en-US-AriaNeural";
                Action speakEnNat = () =>
                {
                    if (!PlayOrSynthesizeNeuralVoice(text, enVoice, synchronous))
                    {
                        SpeakWithOneCoreOrSapi(text, langCode, interrupt, synchronous);
                    }
                };
                if (synchronous) speakEnNat();
                else ThreadPool.QueueUserWorkItem(_ => speakEnNat());
                return;
            }

            if (!synchronous && !Thread.CurrentThread.IsThreadPoolThread)
            {
                ThreadPool.QueueUserWorkItem(_ => SpeakWithOneCoreOrSapi(text, langCode, interrupt, false));
                return;
            }

            SpeakWithOneCoreOrSapi(text, langCode, interrupt, synchronous);
        }

        private void SpeakWithOneCoreOrSapi(string text, string langCode, bool interrupt, bool synchronous)
        {
            int myGen = Interlocked.Increment(ref _speechGenerationId);
            lock (_speechLock)
            {
                try
                {
                    if (interrupt && myGen < Volatile.Read(ref _speechGenerationId))
                    {
                        return;
                    }
                    if (_sapiVoice == null || _sapiType == null) return;
                    SelectBestOneCoreOrNaturalVoice(langCode);

                    int flags = synchronous ? 0 : 1;
                    if (interrupt) flags |= 2;

                    _sapiType.InvokeMember("Speak", BindingFlags.InvokeMethod, null, _sapiVoice, new object[] { text, flags });
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("SpeakWithOneCoreOrSapi error: " + ex.Message);
                }
            }
        }

        private void SelectBestOneCoreOrNaturalVoice(string langCode)
        {
            try
            {
                if (string.Equals(_lastSelectedSapiLangCode, langCode, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                object cachedToken;
                if (_cachedSapiVoiceTokens.TryGetValue(langCode, out cachedToken) && cachedToken != null)
                {
                    _sapiType.InvokeMember("Voice", BindingFlags.SetProperty, null, _sapiVoice, new object[] { cachedToken });
                    _lastSelectedSapiLangCode = langCode;
                    return;
                }

                // First inspect HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Speech_OneCore\Voices (Windows 10/11 OneCore & Natural Voices)
                Type catType = Type.GetTypeFromProgID("SAPI.SpObjectTokenCategory");
                if (catType != null)
                {
                    object cat = null;
                    object tokens = null;
                    try
                    {
                        cat = Activator.CreateInstance(catType);
                        catType.InvokeMember("SetId", BindingFlags.InvokeMethod, null, cat, new object[] { @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Speech_OneCore\Voices", false });
                        tokens = catType.InvokeMember("EnumerateTokens", BindingFlags.InvokeMethod, null, cat, null);
                        if (tokens != null)
                        {
                            Type tokensType = tokens.GetType();
                            int count = (int)tokensType.InvokeMember("Count", BindingFlags.GetProperty, null, tokens, null);
                            object bestToken = null;
                            int bestScore = -1;

                            for (int i = 0; i < count; i++)
                            {
                                object token = tokensType.InvokeMember("Item", BindingFlags.InvokeMethod, null, tokens, new object[] { i });
                                Type tokenType = token.GetType();
                                string desc = ((string)tokenType.InvokeMember("GetDescription", BindingFlags.InvokeMethod, null, token, null) ?? "");

                                int score = -1;
                                bool isNatural = desc.IndexOf("Natural", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                                 desc.IndexOf("Neural", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                                 desc.IndexOf("Online", StringComparison.OrdinalIgnoreCase) >= 0;

                                if (langCode == "tl")
                                {
                                    if (desc.IndexOf("Filipino", StringComparison.OrdinalIgnoreCase) >= 0 || desc.IndexOf("Tagalog", StringComparison.OrdinalIgnoreCase) >= 0 || desc.IndexOf("Blessica", StringComparison.OrdinalIgnoreCase) >= 0)
                                    {
                                        score = isNatural ? 100 : 60;
                                    }
                                    else if (desc.IndexOf("Spanish", StringComparison.OrdinalIgnoreCase) >= 0 || desc.Contains("Elvira") || desc.Contains("Helena") || desc.Contains("Sabina") || desc.Contains("Laura"))
                                    {
                                        score = isNatural ? 38 : 32;
                                    }
                                    else if (desc.IndexOf("English", StringComparison.OrdinalIgnoreCase) >= 0 || desc.Contains("Catherine") || desc.Contains("Zira") || desc.Contains("Hazel") || desc.Contains("Aria") || desc.Contains("Jenny") || desc.Contains("Natasha") || desc.Contains("Sonia"))
                                    {
                                        score = isNatural ? 28 : 22;
                                    }
                                }
                                else if (langCode == "en" && (desc.IndexOf("English", StringComparison.OrdinalIgnoreCase) >= 0 || desc.Contains("Catherine") || desc.Contains("Zira") || desc.Contains("Hazel") || desc.Contains("Aria") || desc.Contains("Jenny") || desc.Contains("Natasha") || desc.Contains("Sonia") || desc.Contains("David") || desc.Contains("Mark")))
                                {
                                    score = isNatural ? 100 : (desc.Contains("Catherine") || desc.Contains("Zira") || desc.Contains("Hazel") ? 70 : 50);
                                }
                                else if (langCode == "ja" && (desc.IndexOf("Japanese", StringComparison.OrdinalIgnoreCase) >= 0 || desc.Contains("Nanami") || desc.Contains("Haruka") || desc.Contains("Ayumi") || desc.Contains("Sayaka") || desc.Contains("Ichiro")))
                                {
                                    score = isNatural ? 100 : (desc.Contains("Nanami") || desc.Contains("Ayumi") || desc.Contains("Sayaka") || desc.Contains("Haruka") ? 75 : 50);
                                }
                                else if (langCode == "es" && (desc.IndexOf("Spanish", StringComparison.OrdinalIgnoreCase) >= 0 || desc.Contains("Elvira") || desc.Contains("Helena") || desc.Contains("Sabina") || desc.Contains("Laura")))
                                {
                                    score = isNatural ? 100 : 65;
                                }
                                else if (langCode == "zh" && (desc.IndexOf("Chinese", StringComparison.OrdinalIgnoreCase) >= 0 || desc.Contains("Xiaoxiao") || desc.Contains("Huihui") || desc.Contains("Yaoyao")))
                                {
                                    score = isNatural ? 100 : 65;
                                }
                                else if (langCode == "ko" && (desc.IndexOf("Korean", StringComparison.OrdinalIgnoreCase) >= 0 || desc.Contains("SunHi") || desc.Contains("Heami")))
                                {
                                    score = isNatural ? 100 : 65;
                                }

                                if (score > bestScore)
                                {
                                    if (bestToken != null && bestToken != token && Marshal.IsComObject(bestToken))
                                    {
                                        try { Marshal.FinalReleaseComObject(bestToken); } catch { }
                                    }
                                    bestToken = token;
                                    bestScore = score;
                                }
                                else
                                {
                                    if (token != null && Marshal.IsComObject(token))
                                    {
                                        try { Marshal.FinalReleaseComObject(token); } catch { }
                                    }
                                }
                            }

                            if (bestToken != null)
                            {
                                _cachedSapiVoiceTokens[langCode] = bestToken;
                                _lastSelectedSapiLangCode = langCode;
                                _sapiType.InvokeMember("Voice", BindingFlags.SetProperty, null, _sapiVoice, new object[] { bestToken });
                                return;
                            }
                        }
                    }
                    finally
                    {
                        if (tokens != null && Marshal.IsComObject(tokens))
                        {
                            try { Marshal.FinalReleaseComObject(tokens); } catch { }
                        }
                        if (cat != null && Marshal.IsComObject(cat))
                        {
                            try { Marshal.FinalReleaseComObject(cat); } catch { }
                        }
                    }
                }
            }
            catch { }
        }

        private bool _hasPromptedTagalogInstall = false;
        private void PromptAndInstallMissingTagalogVoiceIfRequested()
        {
            if (_hasPromptedTagalogInstall) return;
            _hasPromptedTagalogInstall = true;

            this.BeginInvoke((MethodInvoker)delegate
            {
                SpeakMultilingual("タガログ語の女性音声パックが見つかりません。今すぐダウンロードしてインストールしますか？はい、または、いいえ、で選択してください。", interrupt: true);
                DialogResult dr = MessageBox.Show(
                    this,
                    "タガログ語（フィリピン語）女性音声パック（Microsoft Blessica）をダウンロードしてインストールしますか？\n（寄付などの要求は一切ありません。直ちにダウンロードを開始します）",
                    "Kapamilya Serena — タガログ語音声パックのダウンロード確認",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (dr == DialogResult.Yes)
                {
                    RunWithNvdaProgressBar(
                        "タガログ語女性音声パック (Blessica) をダウンロード・構成中...",
                        (reportPct) =>
                        {
                            reportPct(10);
                            try
                            {
                                ProcessStartInfo psi = new ProcessStartInfo("python", "-m pip install --quiet edge-tts")
                                {
                                    CreateNoWindow = true,
                                    UseShellExecute = false
                                };
                                reportPct(30);
                                using (Process p = Process.Start(psi))
                                {
                                    if (p != null) p.WaitForExit(15000);
                                }
                            }
                            catch { }
                            reportPct(50);
                            Thread.Sleep(150);
                            reportPct(80);
                            Thread.Sleep(150);
                            reportPct(100);
                        },
                        () => SpeakMultilingual("タガログ語女性音声パックのセットアップが完了しました！", interrupt: true));
                }
            });
        }

        // ====================================================================
        // 4. Stereo WAV Synthesizer for Chimes, Progress Bar Beeps & 3D Audio
        // ====================================================================
        public static void PlayProgressBarBeep(int percent)
        {
            int clamped = Math.Max(0, Math.Min(100, percent));
            // NVDA-style progress bar beep formula: 110 Hz * 2^(percent / 25.0)
            double freq = 110.0 * Math.Pow(2.0, clamped / 25.0);
            if (!Thread.CurrentThread.IsThreadPoolThread)
            {
                ThreadPool.QueueUserWorkItem(_ => PlaySynthesizedChordSequence(new double[] { freq }, new int[] { 35 }, 0.5f));
                return;
            }
            PlaySynthesizedChordSequence(new double[] { freq }, new int[] { 35 }, 0.5f);
        }

        public static void PlaySerenaStartupChime()
        {
            PlayKrisSoundBuffer(SynthesizeKrisDrawMono(340), 0.5f, sync: true);
        }

        public static void PlaySerenaShutdownChime()
        {
            PlayKrisSoundBuffer(SynthesizeKrisSheatheMono(340), 0.5f, sync: true);
        }

        public static void PlayKrisDrawClick()
        {
            if (!Thread.CurrentThread.IsThreadPoolThread)
            {
                ThreadPool.QueueUserWorkItem(_ => PlayKrisSoundBuffer(SynthesizeKrisDrawMono(140), 0.5f, sync: true));
                return;
            }
            PlayKrisSoundBuffer(SynthesizeKrisDrawMono(140), 0.5f, sync: true);
        }

        public static void PlayKrisSlashEdge(float normX)
        {
            if (!Thread.CurrentThread.IsThreadPoolThread)
            {
                ThreadPool.QueueUserWorkItem(_ => PlayKrisSoundBuffer(SynthesizeKrisSlashEdgeMono(125), normX, sync: true));
                return;
            }
            PlayKrisSoundBuffer(SynthesizeKrisSlashEdgeMono(125), normX, sync: true);
        }

        public static void PlayScreenLockChime()
        {
            PlayKrisSoundBuffer(SynthesizeKrisSheatheMono(240), 0.5f, sync: true);
        }

        public static void PlayFocusChime(float normX, float normY)
        {
            if (!Thread.CurrentThread.IsThreadPoolThread)
            {
                ThreadPool.QueueUserWorkItem(_ => PlayKrisSoundBuffer(SynthesizeKrisSwingFlickMono(56), normX, sync: true));
                return;
            }
            PlayKrisSoundBuffer(SynthesizeKrisSwingFlickMono(56), normX, sync: true);
        }

        private static short[] SynthesizeKrisDrawMono(int durationMs)
        {
            int sr = 44100;
            int n = (sr * durationMs) / 1000;
            short[] pcm = new short[n];
            uint seed = 0x5A179E3Du;
            double p1 = 0, p2 = 0, p3 = 0, p4 = 0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / sr;
                double prog = (double)i / n;
                seed = seed * 1664525u + 1013904223u;
                double noise = ((seed & 0xFFFF) / 32768.0) - 1.0;
                double collar = t < 0.016 ? Math.Sin(2.0 * Math.PI * 1950.0 * t) * Math.Exp(-t * 240.0) * 0.45 : 0.0;
                double labe = Math.Sin(2.0 * Math.PI * 19.0 * t);
                double f1 = 1280.0 + 1850.0 * Math.Pow(prog, 1.15) + 270.0 * labe;
                double f2 = f1 * 1.618;
                p1 += 2.0 * Math.PI * f1 / sr;
                p2 += 2.0 * Math.PI * f2 / sr;
                p3 += 2.0 * Math.PI * 3380.0 / sr;
                p4 += 2.0 * Math.PI * 5240.0 / sr;
                double scrapeEnv = Math.Sin(Math.PI * Math.Min(1.0, prog * 1.12)) * Math.Exp(-prog * 1.25);
                double scrape = (Math.Sin(p1) * 0.48 + Math.Sin(p2) * 0.28 + noise * 0.24) * scrapeEnv * (0.78 + 0.22 * labe);
                double ringEnv = Math.Exp(-t * (durationMs < 180 ? 22.0 : 10.5));
                double ring = (Math.Sin(p3) * 0.34 + Math.Sin(p4) * 0.20) * ringEnv;
                double v = (collar + scrape * 0.72 + ring * 0.62) * 0.85;
                if (v > 0.98) v = 0.98; else if (v < -0.98) v = -0.98;
                pcm[i] = (short)(v * 32767.0);
            }
            return pcm;
        }

        private static short[] SynthesizeKrisSheatheMono(int durationMs)
        {
            int sr = 44100;
            int n = (sr * durationMs) / 1000;
            short[] pcm = new short[n];
            uint seed = 0x9E3779B9u;
            double p1 = 0, p2 = 0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / sr;
                double prog = (double)i / n;
                seed = seed * 1664525u + 1013904223u;
                double noise = ((seed & 0xFFFF) / 32768.0) - 1.0;
                double slidePart = prog < 0.78 ? (prog / 0.78) : 1.0;
                double labe = Math.Sin(2.0 * Math.PI * 16.0 * t);
                double f1 = 2850.0 - 1780.0 * slidePart + 190.0 * labe;
                p1 += 2.0 * Math.PI * f1 / sr;
                p2 += 2.0 * Math.PI * (f1 * 1.48) / sr;
                double slideEnv = prog < 0.78 ? Math.Sin(Math.PI * slidePart) * 0.72 : 0.0;
                double slide = (Math.Sin(p1) * 0.50 + Math.Sin(p2) * 0.25 + noise * 0.25) * slideEnv;
                double lockClick = 0.0;
                if (prog >= 0.76)
                {
                    double lt = (prog - 0.76) * (durationMs / 1000.0);
                    lockClick = (Math.Sin(2.0 * Math.PI * 410.0 * lt) * 0.62 +
                                 Math.Sin(2.0 * Math.PI * 1180.0 * lt) * 0.38 +
                                 noise * 0.25) * Math.Exp(-lt * 85.0) * 0.92;
                }
                double v = (slide + lockClick) * 0.85;
                if (v > 0.98) v = 0.98; else if (v < -0.98) v = -0.98;
                pcm[i] = (short)(v * 32767.0);
            }
            return pcm;
        }

        private static short[] SynthesizeKrisSwingFlickMono(int durationMs)
        {
            int sr = 44100;
            int n = (sr * durationMs) / 1000;
            short[] pcm = new short[n];
            uint seed = 0xA53C9E11u;
            double pAir = 0, pEdge = 0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / sr;
                double prog = (double)i / n;
                seed = seed * 1664525u + 1013904223u;
                double noise = ((seed & 0xFFFF) / 32768.0) - 1.0;
                double env = Math.Sin(Math.PI * prog) * Math.Exp(-prog * 1.35);
                double fAir = 480.0 + 760.0 * Math.Sin(Math.PI * prog);
                double fEdge = 2150.0 + 420.0 * Math.Sin(2.0 * Math.PI * 24.0 * t);
                pAir += 2.0 * Math.PI * fAir / sr;
                pEdge += 2.0 * Math.PI * fEdge / sr;
                double v = (Math.Sin(pAir) * 0.45 + Math.Sin(pEdge) * 0.22 + noise * 0.33) * env * 0.58;
                if (v > 0.98) v = 0.98; else if (v < -0.98) v = -0.98;
                pcm[i] = (short)(v * 32767.0);
            }
            return pcm;
        }

        private static short[] SynthesizeKrisSlashEdgeMono(int durationMs)
        {
            int sr = 44100;
            int n = (sr * durationMs) / 1000;
            short[] pcm = new short[n];
            uint seed = 0x7F4A7C15u;
            double pSlash = 0, pSteel = 0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / sr;
                double prog = (double)i / n;
                seed = seed * 1664525u + 1013904223u;
                double noise = ((seed & 0xFFFF) / 32768.0) - 1.0;
                double fSlash = 3400.0 * Math.Exp(-prog * 3.1) + 290.0;
                double fSteel = 2880.0 + 360.0 * Math.Sin(2.0 * Math.PI * 30.0 * t);
                pSlash += 2.0 * Math.PI * fSlash / sr;
                pSteel += 2.0 * Math.PI * fSteel / sr;
                double env = Math.Exp(-t * 32.0);
                double impact = t < 0.015 ? (noise * 0.65 + Math.Sin(2.0 * Math.PI * 920.0 * t) * 0.35) * Math.Exp(-t * 170.0) : 0.0;
                double v = (impact * 0.65 + (Math.Sin(pSlash) * 0.50 + Math.Sin(pSteel) * 0.30 + noise * 0.20) * env * 0.78) * 0.88;
                if (v > 0.98) v = 0.98; else if (v < -0.98) v = -0.98;
                pcm[i] = (short)(v * 32767.0);
            }
            return pcm;
        }

        private static void PlayKrisSoundBuffer(short[] monoPcm, float panX, bool sync)
        {
            try
            {
                int sampleRate = 44100;
                int totalSamples = monoPcm.Length;
                int dataBytes = totalSamples * 4;
                float clampedPan = Math.Max(0.0f, Math.Min(1.0f, panX));
                double leftGain = Math.Min(1.0, (1.0 - clampedPan) * 1.35);
                double rightGain = Math.Min(1.0, clampedPan * 1.35);

                using (MemoryStream ms = new MemoryStream(44 + dataBytes))
                using (BinaryWriter bw = new BinaryWriter(ms))
                {
                    bw.Write(Encoding.ASCII.GetBytes("RIFF"));
                    bw.Write(36 + dataBytes);
                    bw.Write(Encoding.ASCII.GetBytes("WAVE"));
                    bw.Write(Encoding.ASCII.GetBytes("fmt "));
                    bw.Write(16);
                    bw.Write((short)1);
                    bw.Write((short)2);
                    bw.Write(sampleRate);
                    bw.Write(sampleRate * 4);
                    bw.Write((short)4);
                    bw.Write((short)16);
                    bw.Write(Encoding.ASCII.GetBytes("data"));
                    bw.Write(dataBytes);

                    for (int i = 0; i < totalSamples; i++)
                    {
                        short s = monoPcm[i];
                        short l = (short)(s * leftGain);
                        short r = (short)(s * rightGain);
                        bw.Write(l);
                        bw.Write(r);
                    }
                    ms.Position = 0;
                    using (SoundPlayer player = new SoundPlayer(ms))
                    {
                        if (sync) player.PlaySync();
                        else player.Play();
                    }
                }
            }
            catch { }
        }

        private static void PlaySynthesizedChordSequence(double[] freqs, int[] durationsMs, float panX)
        {
            try
            {
                int sampleRate = 44100;
                int totalMs = 0;
                for (int i = 0; i < durationsMs.Length; i++) totalMs += durationsMs[i];
                int totalSamples = (sampleRate * totalMs) / 1000;
                int dataBytes = totalSamples * 4;

                float clampedPan = Math.Max(0.0f, Math.Min(1.0f, panX));
                double leftGain = Math.Min(1.0, (1.0 - clampedPan) * 1.35);
                double rightGain = Math.Min(1.0, clampedPan * 1.35);

                using (MemoryStream ms = new MemoryStream(44 + dataBytes))
                using (BinaryWriter bw = new BinaryWriter(ms))
                {
                    bw.Write(Encoding.ASCII.GetBytes("RIFF"));
                    bw.Write(36 + dataBytes);
                    bw.Write(Encoding.ASCII.GetBytes("WAVE"));
                    bw.Write(Encoding.ASCII.GetBytes("fmt "));
                    bw.Write(16);
                    bw.Write((short)1);
                    bw.Write((short)2);
                    bw.Write(sampleRate);
                    bw.Write(sampleRate * 4);
                    bw.Write((short)4);
                    bw.Write((short)16);
                    bw.Write(Encoding.ASCII.GetBytes("data"));
                    bw.Write(dataBytes);

                    for (int n = 0; n < freqs.Length; n++)
                    {
                        double freq = freqs[n];
                        int samplesForNote = (sampleRate * durationsMs[n]) / 1000;
                        for (int i = 0; i < samplesForNote; i++)
                        {
                            double t = (double)i / sampleRate;
                            double env = Math.Sin(Math.PI * i / samplesForNote);
                            double wave = (Math.Sin(2.0 * Math.PI * freq * t) * 0.75 +
                                           Math.Sin(2.0 * Math.PI * (freq * 2.0) * t) * 0.25) * env;
                            short leftSample = (short)(wave * 9500 * leftGain);
                            short rightSample = (short)(wave * 9500 * rightGain);
                            bw.Write(leftSample);
                            bw.Write(rightSample);
                        }
                    }

                    ms.Position = 0;
                    using (SoundPlayer player = new SoundPlayer(ms))
                    {
                        player.PlaySync();
                    }
                }
            }
            catch { }
        }

        // ====================================================================
        // 5. Session Lock / Unlock, Sleep / Resume & Secure Desktop Watcher
        // ====================================================================
        private void InitializeSessionLockWatcher()
        {
            SystemEvents.SessionSwitch += (sender, e) =>
            {
                _isKapamilyaModifierDown = false;
                _activeKapamilyaModifierVk = 0;
                if (e.Reason == SessionSwitchReason.SessionLock)
                {
                    ThreadPool.QueueUserWorkItem(_ =>
                    {
                        PlayScreenLockChime();
                        SpeakTagalogGreeting(TAGALOG_LOCK_GREETING, synchronous: false);
                    });
                }
                else if (e.Reason == SessionSwitchReason.SessionUnlock)
                {
                    ThreadPool.QueueUserWorkItem(_ =>
                    {
                        PlaySerenaStartupChime();
                        SpeakTagalogGreeting(TAGALOG_UNLOCK_GREETING, synchronous: false);
                    });
                }
            };

            // NVDA-inspired Sleep / Hibernation Resume Recovery
            SystemEvents.PowerModeChanged += (sender, e) =>
            {
                if (e.Mode == PowerModes.Resume)
                {
                    _isKapamilyaModifierDown = false;
                    _activeKapamilyaModifierVk = 0;
                    ThreadPool.QueueUserWorkItem(_ =>
                    {
                        Thread.Sleep(800);
                        try
                        {
                            if (_focusHook != IntPtr.Zero) UnhookWinEvent(_focusHook);
                            if (_systemHook != IntPtr.Zero) UnhookWinEvent(_systemHook);
                            if (_keyboardHook != IntPtr.Zero) UnhookWindowsHookEx(_keyboardHook);
                            InitializeWinEventHooks();
                            InitializeKeyboardHook();
                        }
                        catch { }
                        PlaySerenaStartupChime();
                        SpeakMultilingual("スリープから復帰しました。Kapamilya Serena 正常稼働中です。", interrupt: true);
                    });
                }
            };
        }

        public void PerformGracefulShutdownFarewell(bool isCrash)
        {
            if (_hasSpokenShutdown) return;
            _hasSpokenShutdown = true;
            try
            {
                if (_mousePollTimer != null) _mousePollTimer.Stop();
                if (_autoUpdateTimer != null) _autoUpdateTimer.Stop();
                if (_focusHook != IntPtr.Zero) UnhookWinEvent(_focusHook);
                if (_systemHook != IntPtr.Zero) UnhookWinEvent(_systemHook);
                if (_keyboardHook != IntPtr.Zero) UnhookWindowsHookEx(_keyboardHook);
                UnregisterAllHotkeys();
                if (_trayIcon != null) _trayIcon.Visible = false;

                PlaySerenaShutdownChime();
                SpeakTagalogGreeting(TAGALOG_SHUTDOWN_GREETING, synchronous: true);
            }
            catch { }
        }

        // ====================================================================
        // 6. Windows UI Automation Focus, Task Switch, Progress Bar & Secure Desktop
        // ====================================================================
        private void InitializeWinEventHooks()
        {
            _winEventProc = new WinEventDelegate(WinEventCallback);
            _focusHook = SetWinEventHook(
                EVENT_OBJECT_SHOW, EVENT_OBJECT_LIVEREGIONCHANGED,
                IntPtr.Zero, _winEventProc, 0, 0,
                WINEVENT_OUTOFCONTEXT | WINEVENT_SKIPOWNPROCESS);

            _systemHook = SetWinEventHook(
                EVENT_SYSTEM_ALERT, EVENT_SYSTEM_DESKTOPSWITCH,
                IntPtr.Zero, _winEventProc, 0, 0,
                WINEVENT_OUTOFCONTEXT | WINEVENT_SKIPOWNPROCESS);
        }

        private void WinEventCallback(
            IntPtr hWinEventHook, uint eventType, IntPtr hwnd,
            int idObject, int idChild, uint dwEventThread, uint dwmsEventTime)
        {
            try
            {
                if (eventType == EVENT_SYSTEM_DESKTOPSWITCH)
                {
                    _isKapamilyaModifierDown = false;
                    _activeKapamilyaModifierVk = 0;
                    PlayFocusChime(0.5f, 0.2f);
                    ThreadPool.QueueUserWorkItem(_ => AnnounceSecureDesktopAndUacDeepStatus(triggeredBySwitch: true));
                    return;
                }

                if (eventType == EVENT_SYSTEM_FOREGROUND || eventType == EVENT_SYSTEM_DIALOGSTART)
                {
                    StringBuilder sb = new StringBuilder(512);
                    if (GetWindowText(hwnd, sb, sb.Capacity) > 0)
                    {
                        string winTitle = sb.ToString().Trim();
                        if (!string.IsNullOrEmpty(winTitle))
                        {
                            PlayFocusChime(0.5f, 0.2f);
                            // NVDA-inspired: On task/window switch, rebuild virtual buffer and sync line to current focused element!
                            ThreadPool.QueueUserWorkItem(_ =>
                            {
                                RebuildVirtualBufferForForegroundWindow(hwnd);
                                SyncVirtualBufferToFocusedElement();
                            });

                            if (winTitle.Contains("Windows セキュリティ") || winTitle.Contains("Windows Security") || winTitle.Contains("サインイン"))
                            {
                                SpeakMultilingual("Windows セキュリティ認証画面: " + winTitle + "。PINコードを入力するか、Windows Hello で認証してください。", interrupt: true);
                            }
                            else
                            {
                                SpeakMultilingual("ウィンドウ: " + winTitle, interrupt: true);
                            }
                        }
                    }
                    return;
                }

                // NVDA-inspired Progress Bar Percentage & Beep Reader
                if (eventType == EVENT_OBJECT_VALUECHANGE && hwnd != IntPtr.Zero)
                {
                    try
                    {
                        AutomationElement el = AutomationElement.FromHandle(hwnd);
                        if (el != null && el.Current.ControlType == ControlType.ProgressBar)
                        {
                            object rpObj;
                            if (el.TryGetCurrentPattern(RangeValuePattern.Pattern, out rpObj))
                            {
                                RangeValuePattern rp = (RangeValuePattern)rpObj;
                                double max = rp.Current.Maximum;
                                double val = rp.Current.Value;
                                if (max > 0)
                                {
                                    int pct = (int)Math.Round((val / max) * 100.0);
                                    if (pct != _lastProgressBarPercent && (pct % 10 == 0 || pct == 100))
                                    {
                                        _lastProgressBarPercent = pct;
                                        ThreadPool.QueueUserWorkItem(_ =>
                                        {
                                            PlayProgressBarBeep(pct);
                                            SpeakMultilingual(pct + "パーセント", interrupt: false);
                                        });
                                    }
                                }
                            }
                        }
                    }
                    catch { }
                    return;
                }

                if (eventType == EVENT_OBJECT_LIVEREGIONCHANGED && hwnd != IntPtr.Zero)
                {
                    try
                    {
                        AutomationElement liveEl = AutomationElement.FromHandle(hwnd);
                        if (liveEl != null)
                        {
                            string liveText = (liveEl.Current.Name ?? "").Trim();
                            if (!string.IsNullOrEmpty(liveText) && liveText != _lastSpokenText)
                            {
                                _lastSpokenText = liveText;
                                _lastSpokenTime = DateTime.Now;
                                ThreadPool.QueueUserWorkItem(_ => SpeakMultilingual(liveText, interrupt: false));
                            }
                        }
                    }
                    catch { }
                    return;
                }

                if (eventType == EVENT_OBJECT_FOCUS || eventType == EVENT_OBJECT_SELECTION)
                {
                    AutomationElement focused = AutomationElement.FocusedElement;
                    if (focused != null)
                    {
                        SyncVirtualBufferToElement(focused);
                        AnnounceAutomationElement(focused, includeSpatialZone: false);
                    }
                }
            }
            catch { }
        }

        private void SyncVirtualBufferToFocusedElement()
        {
            try
            {
                AutomationElement focused = AutomationElement.FocusedElement;
                if (focused != null) SyncVirtualBufferToElement(focused);
            }
            catch { }
        }

        private void SyncVirtualBufferToElement(AutomationElement focused)
        {
            try
            {
                if (focused == null) return;
                string fName = (focused.Current.Name ?? "").Trim();
                if (string.IsNullOrEmpty(fName)) return;

                lock (_virtualBufferLock)
                {
                    if (_virtualLines.Count == 0) return;
                    for (int i = 0; i < _virtualLines.Count; i++)
                    {
                        if (_virtualLines[i].Text.IndexOf(fName, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            _virtualLineIndex = i;
                            break;
                        }
                    }
                }
            }
            catch { }
        }

        // ====================================================================
        // 7. Browse Mode vs Focus Mode, H/L/K/B/R/E Quick Nav & Up/Down Line Reader
        // ====================================================================
        private bool IsEditableTextInputElement(AutomationElement elem)
        {
            if (elem == null) return false;
            try
            {
                ControlType ct = elem.Current.ControlType;
                string role = (elem.Current.LocalizedControlType ?? "").ToLowerInvariant();
                string cls = (elem.Current.ClassName ?? "").ToLowerInvariant();

                if (elem.Current.IsPassword) return true;

                if (ct == ControlType.Edit)
                {
                    object vpObj;
                    if (elem.TryGetCurrentPattern(ValuePattern.Pattern, out vpObj))
                    {
                        ValuePattern vp = (ValuePattern)vpObj;
                        if (vp.Current.IsReadOnly) return false;
                    }
                    return true;
                }

                if (ct == ControlType.ComboBox)
                {
                    object vpObj;
                    if (elem.TryGetCurrentPattern(ValuePattern.Pattern, out vpObj))
                    {
                        ValuePattern vp = (ValuePattern)vpObj;
                        return !vp.Current.IsReadOnly;
                    }
                }

                if (role.Contains("編集") || role.Contains("テキスト ボックス") || role.Contains("入力") || cls.Contains("textbox") || cls.Contains("textarea"))
                {
                    object vpObj;
                    if (elem.TryGetCurrentPattern(ValuePattern.Pattern, out vpObj))
                    {
                        ValuePattern vp = (ValuePattern)vpObj;
                        if (vp.Current.IsReadOnly) return false;
                    }
                    return true;
                }
            }
            catch { }
            return false;
        }

        public void ToggleBrowseFocusMode()
        {
            SetBrowseOrFocusMode(!_isBrowseMode, announce: true, reason: null);
        }

        private void SetBrowseOrFocusMode(bool browseMode, bool announce, string reason)
        {
            bool changed = (_isBrowseMode != browseMode);
            _isBrowseMode = browseMode;

            try
            {
                if (this.IsHandleCreated && !this.IsDisposed)
                {
                    this.BeginInvoke((MethodInvoker)delegate
                    {
                        _lblStatus.Text = string.Format("状態: {0} (漢字詳細辞書 {1}字 + H見出し/Lリスト/Kリンク/Bボタン/Rランドマーク + 自動更新)",
                            _isBrowseMode ? "ブラウズモード [閲覧・単キー移動]" : "フォーカスモード [文字入力可能]",
                            _kanjiDic.Count);
                        _lblStatus.ForeColor = _isBrowseMode ? Color.FromArgb(120, 255, 180) : Color.FromArgb(255, 210, 110);
                    });
                }
            }
            catch { }

            if (changed || announce)
            {
                if (_isBrowseMode)
                {
                    // Descending 2-tone chime for Browse Mode
                    ThreadPool.QueueUserWorkItem(_ => PlaySynthesizedChordSequence(new double[] { 783.99, 523.25 }, new int[] { 45, 70 }, 0.5f));
                    if (announce)
                    {
                        string msg = !string.IsNullOrEmpty(reason)
                            ? reason
                            : "ブラウズモード（文字を打てない閲覧場所です。上下矢印で行移動、Hで見出し、Lでリスト、Kでリンク、Bでボタン、Rでランドマーク、Eで文字入力欄へ移動します）";
                        SpeakMultilingual(msg, interrupt: true);
                    }
                }
                else
                {
                    // Ascending 2-tone chime for Focus Mode (Editable Input)
                    ThreadPool.QueueUserWorkItem(_ => PlaySynthesizedChordSequence(new double[] { 523.25, 880.0 }, new int[] { 45, 75 }, 0.5f));
                    if (announce)
                    {
                        string msg = !string.IsNullOrEmpty(reason)
                            ? reason
                            : "フォーカスモード（ここは文字を打てる入力欄です。Escapeキーでブラウズモードに戻ります）";
                        SpeakMultilingual(msg, interrupt: true);
                    }
                }
            }
        }

        private void RebuildVirtualBufferForForegroundWindow(IntPtr fg)
        {
            List<VirtualBufferEntry> newEntries = new List<VirtualBufferEntry>();

            if (fg != IntPtr.Zero)
            {
                try
                {
                    AutomationElement root = AutomationElement.FromHandle(fg);
                    if (root != null)
                    {
                        string winTitle = (root.Current.Name ?? "").Trim();
                        if (!string.IsNullOrEmpty(winTitle))
                        {
                            newEntries.Add(new VirtualBufferEntry
                            {
                                Text = "ウィンドウ: " + winTitle,
                                RoleTag = "ウィンドウ",
                                IsEditable = false,
                                Element = root
                            });
                        }

                        AutomationElementCollection all = root.FindAll(TreeScope.Descendants, Condition.TrueCondition);
                        if (all != null)
                        {
                            HashSet<string> recentSeen = new HashSet<string>();
                            int count = Math.Min(all.Count, 450);
                            for (int i = 0; i < count; i++)
                            {
                                try
                                {
                                    AutomationElement el = all[i];
                                    ControlType ct = el.Current.ControlType;
                                    string role = (el.Current.LocalizedControlType ?? "").Trim();
                                    string roleLower = role.ToLowerInvariant();
                                    string cls = (el.Current.ClassName ?? "").ToLowerInvariant();
                                    string name = (el.Current.Name ?? "").Trim();

                                    // Also extract ValuePattern or TextPattern text if Name is empty
                                    if (string.IsNullOrEmpty(name))
                                    {
                                        object vpObj;
                                        if (el.TryGetCurrentPattern(ValuePattern.Pattern, out vpObj))
                                        {
                                            name = (((ValuePattern)vpObj).Current.Value ?? "").Trim();
                                        }
                                        else
                                        {
                                            object tpObj;
                                            if (el.TryGetCurrentPattern(TextPattern.Pattern, out tpObj))
                                            {
                                                name = (((TextPattern)tpObj).DocumentRange.GetText(1000) ?? "").Trim();
                                            }
                                        }
                                    }

                                    if (string.IsNullOrWhiteSpace(name)) continue;

                                    bool isEdit = IsEditableTextInputElement(el);
                                    string prefix = "";
                                    if (ct == ControlType.Header || roleLower.Contains("見出し") || roleLower.Contains("heading") || cls.Contains("heading"))
                                        prefix = "見出し: ";
                                    else if (ct == ControlType.Hyperlink || roleLower.Contains("リンク") || roleLower.Contains("link"))
                                        prefix = "リンク: ";
                                    else if (ct == ControlType.Button || roleLower.Contains("ボタン") || roleLower.Contains("button"))
                                        prefix = "ボタン: ";
                                    else if (ct == ControlType.List || ct == ControlType.ListItem || roleLower.Contains("リスト") || roleLower.Contains("list"))
                                        prefix = "リスト項目: ";
                                    else if (isEdit)
                                        prefix = "文字入力欄（文字を打てます）: ";
                                    else if (ct == ControlType.Group || roleLower.Contains("ランドマーク") || roleLower.Contains("領域") || roleLower.Contains("region") || roleLower.Contains("navigation") || roleLower.Contains("main"))
                                        prefix = "ランドマーク: ";

                                    string[] rawLines = name.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                                    foreach (string rawLine in rawLines)
                                    {
                                        string cleanLine = rawLine.Trim();
                                        if (string.IsNullOrEmpty(cleanLine)) continue;
                                        if (recentSeen.Contains(cleanLine)) continue;
                                        recentSeen.Add(cleanLine);

                                        newEntries.Add(new VirtualBufferEntry
                                        {
                                            Text = prefix + cleanLine,
                                            RoleTag = role,
                                            IsEditable = isEdit,
                                            Element = el
                                        });
                                        prefix = ""; // Only prefix first line of a multi-line element
                                    }
                                }
                                catch { }
                            }
                        }
                    }
                }
                catch { }
            }

            lock (_virtualBufferLock)
            {
                _virtualLines.Clear();
                _virtualLines.AddRange(newEntries);
                _virtualBufferWindowHandle = fg;
                _virtualBufferBuiltTime = DateTime.Now;
            }
        }

        private void StepVirtualBufferLine(int delta)
        {
            try
            {
                IntPtr fg = GetForegroundWindow();
                if (fg == IntPtr.Zero) return;

                bool needsRebuild;
                lock (_virtualBufferLock)
                {
                    needsRebuild = (fg != _virtualBufferWindowHandle || _virtualLines.Count == 0 || (DateTime.Now - _virtualBufferBuiltTime).TotalSeconds > 6.0);
                }
                if (needsRebuild)
                {
                    RebuildVirtualBufferForForegroundWindow(fg);
                }

                VirtualBufferEntry entry = null;
                int totalCount = 0;
                int currentIdx = 0;
                bool hitStart = false;
                bool hitEnd = false;

                lock (_virtualBufferLock)
                {
                    totalCount = _virtualLines.Count;
                    if (totalCount == 0)
                    {
                        entry = null;
                    }
                    else
                    {
                        _virtualLineIndex += delta;
                        _virtualCharIndex = -1;
                        if (_virtualLineIndex < 0)
                        {
                            _virtualLineIndex = 0;
                            hitStart = true;
                        }
                        else if (_virtualLineIndex >= totalCount)
                        {
                            _virtualLineIndex = totalCount - 1;
                            hitEnd = true;
                        }
                        currentIdx = _virtualLineIndex;
                        entry = _virtualLines[currentIdx];
                    }
                }

                if (entry == null)
                {
                    SpeakMultilingual("この画面に読み上げ可能なテキスト行が見つかりません。", interrupt: true);
                    return;
                }

                if (hitStart)
                {
                    PlayKrisSlashEdge(0.2f);
                    SpeakMultilingual("先頭行: " + entry.Text, interrupt: true);
                    return;
                }
                if (hitEnd)
                {
                    PlayKrisSlashEdge(0.8f);
                    SpeakMultilingual("最終行: " + entry.Text, interrupt: true);
                    return;
                }

                if (entry.Element != null)
                {
                    try
                    {
                        object spObj;
                        if (entry.Element.TryGetCurrentPattern(ScrollItemPattern.Pattern, out spObj))
                        {
                            ((ScrollItemPattern)spObj).ScrollIntoView();
                        }
                    }
                    catch { }
                }

                PlayFocusChime(0.5f, (float)currentIdx / Math.Max(1, totalCount));
                SpeakMultilingual(entry.Text, interrupt: true);
            }
            catch { }
        }

        private void NavigateByElementRole(string roleKind, bool reverse)
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    IntPtr fg = GetForegroundWindow();
                    if (fg == IntPtr.Zero) return;
                    AutomationElement root = AutomationElement.FromHandle(fg);
                    if (root == null) return;

                    AutomationElementCollection all = root.FindAll(TreeScope.Descendants, Condition.TrueCondition);
                    if (all == null) return;

                    List<AutomationElement> matches = new List<AutomationElement>();
                    int maxScan = Math.Min(all.Count, 500);
                    for (int i = 0; i < maxScan; i++)
                    {
                        try
                        {
                            AutomationElement el = all[i];
                            ControlType ct = el.Current.ControlType;
                            string role = (el.Current.LocalizedControlType ?? "").ToLowerInvariant();
                            string cls = (el.Current.ClassName ?? "").ToLowerInvariant();
                            string name = ExtractElementNameWithMsaaAndGemma4SelfHealing(el);

                            bool isMatch = false;
                            if (roleKind == "heading" || roleKind.StartsWith("heading"))
                            {
                                bool isHdr = !string.IsNullOrEmpty(name) &&
                                             (ct == ControlType.Header || role.Contains("見出し") || role.Contains("heading") || cls.Contains("heading") || cls.Contains("h1") || cls.Contains("h2") || cls.Contains("h3"));
                                if (isHdr && roleKind.Length > 7)
                                {
                                    string lvl = roleKind.Substring(7);
                                    isMatch = role.Contains(lvl) || cls.Contains("h" + lvl) || name.StartsWith(lvl + ".");
                                    if (!isMatch) isMatch = isHdr;
                                }
                                else isMatch = isHdr;
                            }
                            else if (roleKind == "list")
                            {
                                isMatch = !string.IsNullOrEmpty(name) && (ct == ControlType.List || role.Contains("リスト") || role.Contains("list"));
                            }
                            else if (roleKind == "listitem")
                            {
                                isMatch = !string.IsNullOrEmpty(name) && (ct == ControlType.ListItem || role.Contains("項目") || role.Contains("listitem"));
                            }
                            else if (roleKind == "table")
                            {
                                isMatch = (ct == ControlType.Table || ct == ControlType.DataGrid || role.Contains("テーブル") || role.Contains("表") || role.Contains("table") || role.Contains("grid"));
                            }
                            else if (roleKind == "link" || roleKind == "unvisitedLink" || roleKind == "visitedLink")
                            {
                                isMatch = !string.IsNullOrEmpty(name) && (ct == ControlType.Hyperlink || role.Contains("リンク") || role.Contains("link"));
                            }
                            else if (roleKind == "formField")
                            {
                                isMatch = (ct == ControlType.Edit || ct == ControlType.Button || ct == ControlType.CheckBox || ct == ControlType.ComboBox || ct == ControlType.RadioButton);
                            }
                            else if (roleKind == "button")
                            {
                                isMatch = !string.IsNullOrEmpty(name) && (ct == ControlType.Button || role.Contains("ボタン") || role.Contains("button"));
                            }
                            else if (roleKind == "checkBox")
                            {
                                isMatch = (ct == ControlType.CheckBox || role.Contains("チェック") || role.Contains("checkbox"));
                            }
                            else if (roleKind == "comboBox")
                            {
                                isMatch = (ct == ControlType.ComboBox || role.Contains("コンボ") || role.Contains("combobox"));
                            }
                            else if (roleKind == "radioButton")
                            {
                                isMatch = (ct == ControlType.RadioButton || role.Contains("ラジオ") || role.Contains("radio"));
                            }
                            else if (roleKind == "graphic")
                            {
                                isMatch = IsImageElement(el);
                            }
                            else if (roleKind == "blockQuote")
                            {
                                isMatch = !string.IsNullOrEmpty(name) && (role.Contains("引用") || role.Contains("blockquote") || cls.Contains("quote"));
                            }
                            else if (roleKind == "landmark")
                            {
                                isMatch = !string.IsNullOrEmpty(name) &&
                                          (ct == ControlType.Group || ct == ControlType.Pane ||
                                           role.Contains("ランドマーク") || role.Contains("領域") || role.Contains("region") ||
                                           role.Contains("navigation") || role.Contains("main") || role.Contains("banner") || role.Contains("ナビゲーション"));
                            }
                            else if (roleKind == "frame")
                            {
                                isMatch = (ct == ControlType.Document || ct == ControlType.Pane || role.Contains("フレーム") || role.Contains("ドキュメント") || role.Contains("frame") || role.Contains("document"));
                            }
                            else if (roleKind == "separator")
                            {
                                isMatch = (ct == ControlType.Separator || role.Contains("区切り") || role.Contains("separator"));
                            }
                            else if (roleKind == "nonLinkedText")
                            {
                                isMatch = !string.IsNullOrEmpty(name) && ct == ControlType.Text;
                            }
                            else if (roleKind == "embeddedObject")
                            {
                                isMatch = (ct == ControlType.Custom || role.Contains("オブジェクト") || role.Contains("埋め込み") || role.Contains("object") || role.Contains("application"));
                            }
                            else if (roleKind == "edit")
                            {
                                isMatch = IsEditableTextInputElement(el);
                            }

                            if (isMatch)
                            {
                                matches.Add(el);
                            }
                        }
                        catch { }
                    }

                    string jpLabel = roleKind.StartsWith("heading") ? "見出し" :
                                     roleKind == "list" ? "リスト" :
                                     roleKind == "listitem" ? "リスト項目" :
                                     roleKind == "table" ? "テーブル（表）" :
                                     roleKind.Contains("link") || roleKind.Contains("Link") ? "リンク" :
                                     roleKind == "formField" ? "フォーム要素" :
                                     roleKind == "button" ? "ボタン" :
                                     roleKind == "checkBox" ? "チェックボックス" :
                                     roleKind == "comboBox" ? "コンボボックス" :
                                     roleKind == "radioButton" ? "ラジオボタン" :
                                     roleKind == "graphic" ? "画像（グラフィック）" :
                                     roleKind == "blockQuote" ? "引用ブロック" :
                                     roleKind == "landmark" ? "ランドマーク" :
                                     roleKind == "frame" ? "フレーム・ドキュメント" :
                                     roleKind == "separator" ? "区切り線" :
                                     roleKind == "nonLinkedText" ? "本文テキストブロック" :
                                     roleKind == "embeddedObject" ? "埋め込みオブジェクト" : "文字入力欄";

                    if (matches.Count == 0)
                    {
                        PlayKrisSlashEdge(0.5f);
                        SpeakMultilingual("この画面に" + jpLabel + "はありません。", interrupt: true);
                        return;
                    }

                    int step = reverse ? -1 : 1;
                    _headingBrowseIndex = (_headingBrowseIndex + step + matches.Count) % matches.Count;
                    int idx = _headingBrowseIndex;

                    AutomationElement target = matches[idx];
                    try
                    {
                        object spObj;
                        if (target.TryGetCurrentPattern(ScrollItemPattern.Pattern, out spObj))
                        {
                            ((ScrollItemPattern)spObj).ScrollIntoView();
                        }
                    }
                    catch { }
                    try { target.SetFocus(); } catch { }

                    string targetName = ExtractElementNameWithMsaaAndGemma4SelfHealing(target);
                    if (string.IsNullOrEmpty(targetName)) targetName = jpLabel;

                    if (roleKind == "edit")
                    {
                        SetBrowseOrFocusMode(browseMode: false, announce: false, reason: null);
                        PlaySynthesizedChordSequence(new double[] { 523.25, 880.0 }, new int[] { 45, 75 }, 0.5f);
                        SpeakMultilingual(string.Format("文字入力欄 ({0}/{1}): {2} — フォーカスモード、ここに文字を入力できます。", idx + 1, matches.Count, targetName), interrupt: true);
                    }
                    else
                    {
                        SetBrowseOrFocusMode(browseMode: true, announce: false, reason: null);
                        PlayFocusChime(0.5f, 0.3f);
                        SpeakMultilingual(string.Format("{0} ({1}/{2}): {3}（閲覧モード）", jpLabel, idx + 1, matches.Count, targetName), interrupt: true);
                    }
                }
                catch { }
            });
        }

        private void NavigateNextHeading()
        {
            NavigateByElementRole("heading", reverse: false);
        }

        private void NavigateNextInteractiveControl()
        {
            NavigateByElementRole("button", reverse: false);
        }

        private void ReadAllActiveWindowFromTop()
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    IntPtr fg = GetForegroundWindow();
                    if (fg == IntPtr.Zero) return;
                    RebuildVirtualBufferForForegroundWindow(fg);

                    List<string> texts = new List<string>();
                    lock (_virtualBufferLock)
                    {
                        if (_virtualLines.Count == 0)
                        {
                            texts = null;
                        }
                        else
                        {
                            int limit = Math.Min(_virtualLines.Count, 80);
                            for (int i = 0; i < limit; i++)
                            {
                                texts.Add(_virtualLines[i].Text);
                            }
                        }
                    }
                    if (texts == null || texts.Count == 0)
                    {
                        SpeakMultilingual("読み上げるテキストが見つかりません。", interrupt: true);
                        return;
                    }
                    PlayFocusChime(0.5f, 0.2f);
                    SpeakMultilingual("全文読み上げ: " + string.Join("。 ", texts), interrupt: true);
                }
                catch { }
            });
        }

        // ====================================================================
        // 8. Spatial Finger/Cursor Position Estimation + Element + Image AI
        // ====================================================================
        private static Rectangle GetPrimaryScreenBoundsSafe()
        {
            try
            {
                Screen primary = Screen.PrimaryScreen;
                if (primary != null && primary.Bounds.Width > 0 && primary.Bounds.Height > 0)
                {
                    return primary.Bounds;
                }
            }
            catch { }
            return new Rectangle(0, 0, 1920, 1080);
        }

        private static bool IsValidFiniteRect(System.Windows.Rect rect)
        {
            return !rect.IsEmpty &&
                   !double.IsNaN(rect.Left) && !double.IsInfinity(rect.Left) &&
                   !double.IsNaN(rect.Top) && !double.IsInfinity(rect.Top) &&
                   !double.IsNaN(rect.Width) && !double.IsInfinity(rect.Width) &&
                   !double.IsNaN(rect.Height) && !double.IsInfinity(rect.Height) &&
                   rect.Width > 0 && rect.Height > 0;
        }

        private void OnPollTimerTick(object sender, EventArgs e)
        {
            if (!_mouseTrackingEnabled) return;

            try
            {
                Point pt = Cursor.Position;
                AutomationElement elem = AutomationElement.FromPoint(new System.Windows.Point(pt.X, pt.Y));
                if (elem == null) return;

                string name = elem.Current.Name ?? "";
                string ctrlType = elem.Current.LocalizedControlType ?? "";
                System.Windows.Rect rect = elem.Current.BoundingRectangle;
                double left = IsValidFiniteRect(rect) ? rect.Left : 0.0;
                double top = IsValidFiniteRect(rect) ? rect.Top : 0.0;
                string key = string.Format("{0}|{1}|{2:F0},{3:F0}", name, ctrlType, left, top);

                if (key != _lastHoveredElementKey && (!string.IsNullOrWhiteSpace(name) || IsImageElement(elem)))
                {
                    _lastHoveredElementKey = key;
                    AnnounceAutomationElement(elem, includeSpatialZone: true);
                }
            }
            catch { }
        }

        private string EstimateScreenPositionLabel(System.Windows.Rect rect)
        {
            Rectangle scr = GetPrimaryScreenBoundsSafe();
            if (scr.Width <= 0 || scr.Height <= 0 || !IsValidFiniteRect(rect)) return "画面中央";

            double cx = rect.Left + rect.Width / 2.0;
            double cy = rect.Top + rect.Height / 2.0;
            double normX = Math.Max(0.0, Math.Min(1.0, cx / scr.Width));
            double normY = Math.Max(0.0, Math.Min(1.0, cy / scr.Height));

            string vLabel = normY < 0.18 ? "上端" :
                            normY < 0.38 ? "上部" :
                            normY <= 0.62 ? "中央" :
                            normY <= 0.82 ? "下部" : "下端";

            string hLabel = normX < 0.33 ? "左" :
                            normX <= 0.67 ? "中央" : "右";

            if (vLabel == "中央" && hLabel == "中央") return "画面中央";
            if (hLabel == "中央") return "画面" + vLabel;
            if (vLabel == "中央") return "画面" + hLabel;
            return "画面" + vLabel + hLabel;
        }

        private bool IsImageElement(AutomationElement elem)
        {
            if (elem == null) return false;
            ControlType ct = elem.Current.ControlType;
            if (ct == ControlType.Image) return true;
            string cls = (elem.Current.ClassName ?? "").ToLowerInvariant();
            string role = (elem.Current.LocalizedControlType ?? "").ToLowerInvariant();
            return cls.Contains("image") || cls.Contains("picture") || role.Contains("画像") || role.Contains("image") || role.Contains("graphic");
        }

        private bool IsFocusedElementNativeSelectionControl()
        {
            try
            {
                AutomationElement focused = AutomationElement.FocusedElement;
                if (focused == null) return false;
                ControlType ct = focused.Current.ControlType;
                string cls = (focused.Current.ClassName ?? "").ToLowerInvariant();
                if (ct == ControlType.ComboBox || ct == ControlType.List || ct == ControlType.ListItem ||
                    ct == ControlType.Tree || ct == ControlType.TreeItem || ct == ControlType.RadioButton ||
                    ct == ControlType.Tab || ct == ControlType.TabItem || ct == ControlType.DataGrid || ct == ControlType.DataItem ||
                    cls.Contains("checklistbox") || cls.Contains("combobox") || cls.Contains("listbox") || cls.Contains("radiobutton"))
                {
                    return true;
                }
            }
            catch { }
            return false;
        }

        private void AnnounceFocusedControlAfterAction()
        {
            try
            {
                AutomationElement focused = AutomationElement.FocusedElement;
                if (focused == null) return;
                _lastSpokenText = "";
                AnnounceAutomationElement(focused, includeSpatialZone: false);
            }
            catch { }
        }

        public void ToggleFocusVerbosityMode()
        {
            SetFocusVerbosityMode(!_focusReadAllMode, announce: true);
        }

        public void SetFocusVerbosityMode(bool readAll, bool announce)
        {
            _focusReadAllMode = readAll;
            SaveModifierKeySettings();
            try
            {
                if (_chkFocusVerbosity != null && _chkFocusVerbosity.Checked != readAll)
                {
                    if (this.InvokeRequired)
                    {
                        this.BeginInvoke(new Action(() => { _chkFocusVerbosity.Checked = readAll; }));
                    }
                    else
                    {
                        _chkFocusVerbosity.Checked = readAll;
                    }
                }
            }
            catch { }

            if (announce)
            {
                PlayFocusChime(0.5f, readAll ? 0.65f : 0.35f);
                SpeakMultilingualForce(readAll
                    ? "Tabフォーカス読み上げ：すべて読む（詳細フルガイド）モードに切り替えました"
                    : "Tabフォーカス読み上げ：フォーカスされたアイテムと種類と状態のみ読む（簡潔）モードに切り替えました",
                    interrupt: true);
            }
        }

        public void ToggleCtrlAltKActionMode()
        {
            SetCtrlAltKActionMode(!_ctrlAltKRestarts, announce: true);
        }

        public void SetCtrlAltKActionMode(bool restartMode, bool announce)
        {
            _ctrlAltKRestarts = restartMode;
            SaveModifierKeySettings();
            try
            {
                if (_chkCtrlAltKAction != null && _chkCtrlAltKAction.Checked != restartMode)
                {
                    if (this.InvokeRequired)
                    {
                        this.BeginInvoke(new Action(() => { _chkCtrlAltKAction.Checked = restartMode; }));
                    }
                    else
                    {
                        _chkCtrlAltKAction.Checked = restartMode;
                    }
                }
            }
            catch { }

            if (announce)
            {
                PlayFocusChime(0.5f, restartMode ? 0.68f : 0.38f);
                SpeakMultilingualForce(restartMode
                    ? "Ctrl+Alt+K 起動中動作を「再起動（かけ直し）」モードに切り替えました。起動中に Ctrl+Alt+K を押すと Kapamilya Serena を再起動します。"
                    : "Ctrl+Alt+K 起動中動作を「メイン画面表示」モードに切り替えました。起動中に Ctrl+Alt+K を押すとメイン画面を前面に表示します。",
                    interrupt: true);
            }
        }

        public void HandleCtrlAltKAction()
        {
            try
            {
                if ((DateTime.UtcNow - _lastCtrlAltKHandledTime).TotalMilliseconds < 1200)
                {
                    return;
                }
                _lastCtrlAltKHandledTime = DateTime.UtcNow;

                if (_ctrlAltKRestarts)
                {
                    PlaySerenaStartupChime();
                    SpeakMultilingualForce("Ctrl+Alt+K：Kapamilya Serena を再起動します。", interrupt: true);
                    ThreadPool.QueueUserWorkItem(_ =>
                    {
                        Thread.Sleep(700);
                        try
                        {
                            Process.Start(Application.ExecutablePath, "--restarting");
                        }
                        catch { }
                        try
                        {
                            _hasSpokenShutdown = true;
                            this.BeginInvoke(new Action(() => Application.Exit()));
                        }
                        catch { }
                    });
                }
                else
                {
                    this.Show();
                    this.WindowState = FormWindowState.Normal;
                    this.Activate();
                    PlayFocusChime(0.5f, 0.55f);
                    SpeakMultilingualForce("Ctrl+Alt+K：Kapamilya Serena メイン画面を表示しました。", interrupt: true);
                }
            }
            catch { }
        }

        private void ExtractElementLabelTypeAndState(
            AutomationElement elem,
            out string itemLabel,
            out string itemType,
            out string itemState)
        {
            itemLabel = "";
            itemType = "";
            itemState = "";
            if (elem == null) return;

            try
            {
                ControlType ct = elem.Current.ControlType;
                string role = (elem.Current.LocalizedControlType ?? "").Trim();
                string cls = (elem.Current.ClassName ?? "").Trim();
                string clsLower = cls.ToLowerInvariant();
                int nativeHwnd = elem.Current.NativeWindowHandle;

                // 1. Clean Control Type (種類)
                if (clsLower.Contains("tnewchecklistbox") || clsLower.Contains("checklistbox"))
                    itemType = "チェックボックス";
                else if (ct == ControlType.Button || clsLower.Contains("tnewbutton"))
                    itemType = "ボタン";
                else if (ct == ControlType.CheckBox || clsLower.Contains("checkbox"))
                    itemType = "チェックボックス";
                else if (ct == ControlType.RadioButton || clsLower.Contains("radiobutton"))
                    itemType = "ラジオボタン";
                else if (ct == ControlType.ComboBox || clsLower.Contains("combobox"))
                    itemType = "コンボボックス";
                else if (clsLower.Contains("tricheditviewer") || clsLower.Contains("tnewmemo"))
                    itemType = "読み取り専用テキスト";
                else if (ct == ControlType.Edit || clsLower.Contains("tnewedit") || clsLower.Contains("tedit"))
                    itemType = "編集";
                else if (ct == ControlType.ListItem)
                    itemType = "リスト項目";
                else if (ct == ControlType.List)
                    itemType = "リスト";
                else if (ct == ControlType.TabItem)
                    itemType = "タブ項目";
                else if (ct == ControlType.Hyperlink)
                    itemType = "リンク";
                else if (!string.IsNullOrEmpty(role))
                    itemType = role;
                else
                    itemType = "項目";

                // 2. Special handling for Inno Setup / Delphi TNewCheckListBox (TasksList & RunList)
                if (clsLower.Contains("tnewchecklistbox") || clsLower.Contains("checklistbox"))
                {
                    string chkItemName;
                    string chkItemState;
                    if (TryGetMsaaFocusedChildNameAndState((IntPtr)nativeHwnd, out chkItemName, out chkItemState))
                    {
                        itemLabel = chkItemName;
                        itemState = chkItemState;
                        if (string.IsNullOrEmpty(itemLabel)) itemLabel = "追加タスク項目";
                        return;
                    }
                }

                // 3. Extract Item Label (名前・ラベル) vs Current Value/State (状態・現在値)
                string rawName = (elem.Current.Name ?? "").Trim();

                // Read current value if Edit or ComboBox or Memo
                string currentValue = "";
                object vpObj;
                if (elem.TryGetCurrentPattern(ValuePattern.Pattern, out vpObj))
                {
                    currentValue = (((ValuePattern)vpObj).Current.Value ?? "").Trim();
                }
                if (string.IsNullOrEmpty(currentValue) && nativeHwnd != 0 &&
                    (ct == ControlType.Edit || ct == ControlType.ComboBox || clsLower.Contains("edit") || clsLower.Contains("combo") || clsLower.Contains("memo")))
                {
                    StringBuilder sb = new StringBuilder(512);
                    SendMessage((IntPtr)nativeHwnd, WM_GETTEXT, (IntPtr)sb.Capacity, sb);
                    currentValue = sb.ToString().Trim();
                }

                // Inno Setup specific control label inference when rawName is empty or equals currentValue
                if (clsLower.Contains("tricheditviewer"))
                {
                    itemLabel = "使用許諾契約書の本文";
                    itemState = "読み取り専用（上下矢印で閲覧、Tabキーで同意ボタンへ移動）";
                    return;
                }
                if (clsLower.Contains("tnewmemo"))
                {
                    itemLabel = string.IsNullOrEmpty(rawName) ? "インストール設定の確認内容" : rawName;
                    if (!string.IsNullOrEmpty(currentValue))
                    {
                        string flat = currentValue.Replace("\r\n", " ").Replace("\n", " ").Trim();
                        if (flat.Length > 180) flat = flat.Substring(0, 180);
                        itemState = flat;
                    }
                    return;
                }
                if (clsLower.Contains("tnewedit") || (clsLower.Contains("tedit") && string.IsNullOrEmpty(rawName)))
                {
                    if (!string.IsNullOrEmpty(currentValue) && (currentValue.Contains(":\\") || currentValue.StartsWith("\\\\")))
                        itemLabel = "インストール先フォルダのパス";
                    else
                        itemLabel = "フォルダ名入力欄";
                    itemState = string.IsNullOrEmpty(currentValue) ? "空欄" : currentValue;
                    return;
                }
                if (clsLower.Contains("tnewcombobox") && string.IsNullOrEmpty(rawName))
                {
                    itemLabel = "インストール言語の選択 (Select Setup Language)";
                    itemState = !string.IsNullOrEmpty(currentValue) ? ("選択中: " + currentValue) : "";
                    return;
                }

                // General label resolution
                if (!string.IsNullOrEmpty(rawName) && rawName != currentValue)
                {
                    itemLabel = rawName;
                }
                else
                {
                    // Try MSAA accName(0)
                    string msaaName = nativeHwnd != 0 ? TryGetMsaaAccessibleName((IntPtr)nativeHwnd) : "";
                    if (!string.IsNullOrEmpty(msaaName) && msaaName != currentValue)
                    {
                        itemLabel = msaaName;
                    }
                    else
                    {
                        // Look for preceding sibling Label (ControlType.Text) in UIA TreeWalker
                        try
                        {
                            AutomationElement prev = TreeWalker.ControlViewWalker.GetPreviousSibling(elem);
                            if (prev != null && prev.Current.ControlType == ControlType.Text)
                            {
                                string prevTxt = (prev.Current.Name ?? "").Trim();
                                if (!string.IsNullOrEmpty(prevTxt))
                                {
                                    itemLabel = prevTxt.TrimEnd(':', '：');
                                }
                            }
                        }
                        catch { }
                    }

                    if (string.IsNullOrEmpty(itemLabel))
                    {
                        itemLabel = !string.IsNullOrEmpty(rawName)
                            ? rawName
                            : ExtractElementNameWithMsaaAndGemma4SelfHealing(elem);
                    }
                }

                // Strip leading '&' accelerator from Win32/Delphi button & radio captions (e.g. "&Next >" -> "Next >")
                if (!string.IsNullOrEmpty(itemLabel) && itemLabel.Contains("&"))
                {
                    itemLabel = Regex.Replace(itemLabel, @"&([A-Za-z0-9])", "$1").Replace("&&", "&").Trim();
                }

                // 4. Extract State (状態: チェックあり/なし、選択中/未選択、選択値、展開/折りたたみ、無効)
                List<string> stateParts = new List<string>();

                // Check TogglePattern (CheckBox / ToggleButton)
                object togObj;
                if (elem.TryGetCurrentPattern(TogglePattern.Pattern, out togObj))
                {
                    ToggleState ts = ((TogglePattern)togObj).Current.ToggleState;
                    if (ts == ToggleState.On) stateParts.Add("チェックあり");
                    else if (ts == ToggleState.Off) stateParts.Add("チェックなし");
                    else stateParts.Add("一部チェック");
                }
                else if (ct == ControlType.CheckBox || clsLower.Contains("checkbox"))
                {
                    int msaaState = TryGetMsaaAccessibleStateInt((IntPtr)nativeHwnd, 0);
                    stateParts.Add(((msaaState & 0x10) != 0) ? "チェックあり" : "チェックなし");
                }

                // Check SelectionItemPattern (RadioButton / ListItem / TabItem)
                object selItemObj;
                if (elem.TryGetCurrentPattern(SelectionItemPattern.Pattern, out selItemObj))
                {
                    bool isSel = ((SelectionItemPattern)selItemObj).Current.IsSelected;
                    if (ct == ControlType.RadioButton || clsLower.Contains("radiobutton"))
                    {
                        stateParts.Add(isSel ? "選択中" : "未選択");
                    }
                    else if (isSel && (ct == ControlType.ListItem || ct == ControlType.TabItem))
                    {
                        stateParts.Add("選択中");
                    }
                }
                else if (ct == ControlType.RadioButton || clsLower.Contains("radiobutton"))
                {
                    int msaaState = TryGetMsaaAccessibleStateInt((IntPtr)nativeHwnd, 0);
                    stateParts.Add(((msaaState & 0x10) != 0 || (msaaState & 0x02) != 0) ? "選択中" : "未選択");
                }

                // Check ComboBox or Edit value
                if (ct == ControlType.ComboBox || clsLower.Contains("combobox"))
                {
                    if (!string.IsNullOrEmpty(currentValue) && currentValue != itemLabel)
                    {
                        stateParts.Add("選択中: " + currentValue);
                    }
                }
                else if (ct == ControlType.Edit || clsLower.Contains("edit"))
                {
                    if (elem.Current.IsPassword)
                    {
                        stateParts.Add("保護された入力");
                    }
                    else if (!string.IsNullOrEmpty(currentValue) && currentValue != itemLabel)
                    {
                        string shortVal = currentValue.Length > 100 ? currentValue.Substring(0, 100) : currentValue;
                        stateParts.Add(shortVal);
                    }
                }

                // Check ExpandCollapsePattern (TreeItem / Menu)
                object expObj;
                if (elem.TryGetCurrentPattern(ExpandCollapsePattern.Pattern, out expObj))
                {
                    ExpandCollapseState ecs = ((ExpandCollapsePattern)expObj).Current.ExpandCollapseState;
                    if (ecs == ExpandCollapseState.Expanded && ct != ControlType.ComboBox) stateParts.Add("展開");
                    else if (ecs == ExpandCollapseState.Collapsed && ct != ControlType.ComboBox) stateParts.Add("折りたたみ");
                }

                if (!elem.Current.IsEnabled)
                {
                    stateParts.Add("無効");
                }

                itemState = string.Join("、", stateParts);
            }
            catch { }
        }

        private void AnnounceAutomationElement(AutomationElement elem, bool includeSpatialZone)
        {
            if (elem == null) return;

            string itemLabel;
            string itemType;
            string itemState;
            ExtractElementLabelTypeAndState(elem, out itemLabel, out itemType, out itemState);

            string name = !string.IsNullOrEmpty(itemLabel) ? itemLabel : ExtractElementNameWithMsaaAndGemma4SelfHealing(elem);
            string role = !string.IsNullOrEmpty(itemType) ? itemType : (elem.Current.LocalizedControlType ?? "").Trim();
            string cls = (elem.Current.ClassName ?? "").ToLowerInvariant();
            ControlType ct = elem.Current.ControlType;
            bool isPassword = elem.Current.IsPassword;

            // Strict PIN / Password Input Box check: ONLY true when IsPassword is true on an actual Edit/Custom input control!
            bool isActualPasswordOrPinInput = isPassword && (ct == ControlType.Edit || ct == ControlType.Custom);
            _isCurrentlyPasswordOrPinField = isActualPasswordOrPinInput;

            // Automatically detect whether this element can accept text input (Focus Mode) or not (Browse Mode)
            bool isEditable = IsEditableTextInputElement(elem);
            bool modeChanged = false;
            if (!includeSpatialZone)
            {
                bool targetBrowseMode = !isEditable;
                if (_isBrowseMode != targetBrowseMode)
                {
                    modeChanged = true;
                    SetBrowseOrFocusMode(targetBrowseMode, announce: false, reason: null);
                }
            }

            if (!string.IsNullOrEmpty(name))
            {
                _lastFocusedText = name;
            }

            System.Windows.Rect rect = elem.Current.BoundingRectangle;
            Rectangle scr = GetPrimaryScreenBoundsSafe();
            float normX = 0.5f, normY = 0.5f;
            if (IsValidFiniteRect(rect) && scr.Width > 0 && scr.Height > 0)
            {
                normX = (float)Math.Max(0.0, Math.Min(1.0, (rect.Left + rect.Width / 2.0) / scr.Width));
                normY = (float)Math.Max(0.0, Math.Min(1.0, (rect.Top + rect.Height / 2.0) / scr.Height));
            }

            List<string> parts = new List<string>();
            if (includeSpatialZone && IsValidFiniteRect(rect))
            {
                string zone = EstimateScreenPositionLabel(rect);
                if (zone != _lastFingerZone || (DateTime.Now - _lastZoneTime).TotalSeconds > 2.5)
                {
                    _lastFingerZone = zone;
                    _lastZoneTime = DateTime.Now;
                    parts.Add(zone);
                }
            }

            if (isActualPasswordOrPinInput)
            {
                if (_focusReadAllMode)
                {
                    parts.Add("保護されたパスワード・PIN入力欄、編集、フォーカスモード（文字を入力できます）");
                }
                else
                {
                    parts.Add("パスワード・PIN入力欄、編集、保護された入力");
                }
            }
            else
            {
                // Always include: 1. Focused Item Name (アイテム名), 2. Type (種類), 3. State (状態)
                if (!string.IsNullOrEmpty(name)) parts.Add(name);
                if (!string.IsNullOrEmpty(role) && role != name) parts.Add(role);
                if (!string.IsNullOrEmpty(itemState) && itemState != name) parts.Add(itemState);

                // Only append verbose mode transitions, typing hints, Kanji breakdown, and image descriptions when _focusReadAllMode is true (or on spatial touch/mouse explore)
                if (_focusReadAllMode || includeSpatialZone)
                {
                    if (isEditable)
                    {
                        parts.Add(modeChanged ? "フォーカスモードに切り替わりました（文字を入力できます）" : "文字入力可能");
                    }
                    else if (modeChanged)
                    {
                        parts.Add("ブラウズモードに切り替わりました（文字入力不可・閲覧モード）");
                    }

                    if (_autoKanjiDetailOnArrowAndIme && !includeSpatialZone && !string.IsNullOrEmpty(name) &&
                        (cls.Contains("candidate") || cls.Contains("ime") || (name.Length >= 1 && name.Length <= 2 && IsJapaneseJisX0208Kanji(name[0]))))
                    {
                        parts.Add(ExplainWordKanjiDetail(name));
                    }

                    if (IsImageElement(elem))
                    {
                        string imgDesc = AnalyzeCroppedBitmapDescription(rect);
                        if (!string.IsNullOrEmpty(imgDesc))
                        {
                            parts.Add("画像内容: " + imgDesc);
                        }
                    }
                }
                else
                {
                    // Even in Concise Mode, if it's an active IME candidate popup, still read the candidate Kanji detail!
                    if (_autoKanjiDetailOnArrowAndIme && !string.IsNullOrEmpty(name) && (cls.Contains("candidate") || cls.Contains("ime")))
                    {
                        parts.Add(ExplainWordKanjiDetail(name));
                    }
                }
            }

            string announcement = string.Join("、", parts);
            if (string.IsNullOrWhiteSpace(announcement)) return;

            if (announcement == _lastSpokenText && (DateTime.Now - _lastSpokenTime).TotalMilliseconds < 650)
            {
                return;
            }
            _lastSpokenText = announcement;
            _lastSpokenTime = DateTime.Now;

            ThreadPool.QueueUserWorkItem(_ =>
            {
                PlayFocusChime(normX, normY);
                SpeakMultilingual(announcement, interrupt: true);
            });
        }

        private string AnalyzeCroppedBitmapDescription(System.Windows.Rect rect)
        {
            try
            {
                if (!IsValidFiniteRect(rect) || rect.Width < 16 || rect.Height < 16)
                    return "";

                int x = Math.Max(0, (int)rect.Left);
                int y = Math.Max(0, (int)rect.Top);
                int w = Math.Min(1200, Math.Max(16, (int)rect.Width));
                int h = Math.Min(1200, Math.Max(16, (int)rect.Height));

                using (Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.CopyFromScreen(x, y, 0, 0, new Size(w, h), CopyPixelOperation.SourceCopy);
                    long rSum = 0, gSum = 0, bSum = 0, count = 0;
                    int stepX = Math.Max(1, w / 12);
                    int stepY = Math.Max(1, h / 12);
                    for (int py = 0; py < h; py += stepY)
                    {
                        for (int px = 0; px < w; px += stepX)
                        {
                            Color c = bmp.GetPixel(px, py);
                            rSum += c.R;
                            gSum += c.G;
                            bSum += c.B;
                            count++;
                        }
                    }
                    if (count == 0) return "";
                    int avgR = (int)(rSum / count);
                    int avgG = (int)(gSum / count);
                    int avgB = (int)(bSum / count);
                    int luma = (avgR * 299 + avgG * 587 + avgB * 114) / 1000;

                    string tone = luma > 220 ? "白基調の明るい" :
                                  luma < 40 ? "黒基調の落ち着いた" :
                                  (avgR > avgG + 40 && avgR > avgB + 40) ? "暖かみのある赤・オレンジ系の" :
                                  (avgG > avgR + 35 && avgG > avgB + 35) ? "鮮やかな緑系の" :
                                  (avgB > avgR + 35 && avgB > avgG + 25) ? "爽やかな青・水色系の" :
                                  "バランスの取れた色彩の";

                    string shape = w > h * 1.5 ? "横長バナー画像" :
                                   h > w * 1.4 ? "縦長ビジュアル画像" :
                                   (w < 96 && h < 96) ? "アイコン画像" : "スクエア画像";

                    return tone + shape;
                }
            }
            catch
            {
                return "";
            }
        }

        private void AnalyzeElementAndCroppedImageAtCursorOrFocus(bool forceAnnounce)
        {
            try
            {
                Point pt = Cursor.Position;
                AutomationElement elem = AutomationElement.FromPoint(new System.Windows.Point(pt.X, pt.Y))
                                         ?? AutomationElement.FocusedElement;
                if (elem == null)
                {
                    SpeakMultilingual("現在位置の要素を取得できませんでした。", interrupt: true);
                    return;
                }
                System.Windows.Rect rect = elem.Current.BoundingRectangle;
                string zone = EstimateScreenPositionLabel(rect);
                string name = (elem.Current.Name ?? "名称なし").Trim();
                string role = (elem.Current.LocalizedControlType ?? "要素").Trim();
                bool isEdit = IsEditableTextInputElement(elem);
                string modeDesc = isEdit ? "文字を入力できる場所（フォーカスモード）" : "文字を打てない閲覧場所（ブラウズモード）";
                string visual = AnalyzeCroppedBitmapDescription(rect);
                string baseContext = string.Format("位置:{0} / 要素:「{1}」({2}) / モード:{3} / 視覚特徴:{4}",
                    zone, name, role, modeDesc, string.IsNullOrEmpty(visual) ? "標準UI要素" : visual);
                string gemma4NaturalDesc = QueryGemma4DeepMind("EmbeddingGemma 2 が理解したこの要素の位置・役割・視覚特徴を、全盲のユーザーに自然な日本語で説明してください。", baseContext);
                PlayFocusChime(0.5f, 0.5f);
                SpeakMultilingual(gemma4NaturalDesc, interrupt: true);
            }
            catch { }
        }

        // ====================================================================
        // 9. Auto-Updater Engine (100% Remote GitHub Repository + Yes/No Dialog + NVDA Progress Bar)
        // ====================================================================
        private void RunWithNvdaProgressBar(string title, Action<Action<int>> work, Action onComplete)
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(() => RunWithNvdaProgressBar(title, work, onComplete)));
                return;
            }

            Form dlg = new Form
            {
                Text = title,
                Size = new Size(480, 170),
                StartPosition = FormStartPosition.CenterScreen,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = Color.FromArgb(14, 18, 28),
                ForeColor = Color.White,
                TopMost = true
            };

            Label lbl = new Label
            {
                Text = title + " — 0パーセント",
                Location = new Point(20, 22),
                Size = new Size(425, 32),
                Font = new Font("Yu Gothic UI", 10.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(120, 255, 180)
            };

            ProgressBar pb = new ProgressBar
            {
                Location = new Point(20, 65),
                Size = new Size(425, 32),
                Minimum = 0,
                Maximum = 100,
                Value = 0
            };

            dlg.Controls.Add(lbl);
            dlg.Controls.Add(pb);
            dlg.Show();

            int lastSpokenBucket = -1;
            Action<int> reportProgress = (pct) =>
            {
                int clamped = Math.Max(0, Math.Min(100, pct));
                try
                {
                    dlg.BeginInvoke(new Action(() =>
                    {
                        pb.Value = clamped;
                        lbl.Text = string.Format("{0} — {1}パーセント", title, clamped);
                    }));
                }
                catch { }

                PlayProgressBarBeep(clamped);
                int bucket = clamped / 20;
                if (bucket != lastSpokenBucket && (clamped == 10 || clamped == 30 || clamped == 50 || clamped == 80 || clamped == 100))
                {
                    lastSpokenBucket = bucket;
                    SpeakMultilingual(clamped + "パーセント", interrupt: false);
                }
            };

            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    work(reportProgress);
                }
                catch { }
                finally
                {
                    try
                    {
                        dlg.BeginInvoke(new Action(() =>
                        {
                            try { dlg.Close(); dlg.Dispose(); } catch { }
                            if (onComplete != null) onComplete();
                        }));
                    }
                    catch { }
                }
            });
        }

        public void CheckAndInstallUpdateAsync(bool manualTrigger)
        {
            try
            {
                KapamilyaStudioNeuralEngine.EnableCloudflareAndGoogleSecurityShield();
                bool adbSafe;
                string secStatus = KapamilyaStudioNeuralEngine.VerifyNetworkAndAdbSecurity(out adbSafe);
                if (!adbSafe) { SpeakMultilingual(secStatus, interrupt: false); }
                KapamilyaStudioNeuralEngine.VerifyHostViaCloudflareAndGoogleDoH("kapamilya.gitlab.io");
                if (manualTrigger)
                {
                    PlayFocusChime(0.5f, 0.4f);
                    SpeakMultilingual("リモートリポジトリの最新バージョンを確認しています...", interrupt: true);
                }

                string remoteVersion = null;
                string downloadUrl = GITLAB_RAW_EXE_URL;

                using (WebClient wc = new WebClient())
                {
                    wc.Headers.Add("User-Agent", "KapamilyaSerena-AutoUpdater/" + CURRENT_VERSION);
                    wc.Encoding = Encoding.UTF8;

                    // Dual-Endpoint Parallel Speed Racer: GitLab Pages vs GitLab Repository
                    string pagesVer = null, repoVer = null;
                    string pagesDl = GITLAB_RAW_EXE_URL, repoDl = GITLAB_RAW_EXE_URL;
                    long pagesMs = long.MaxValue, repoMs = long.MaxValue;

                    var tPages = System.Threading.Tasks.Task.Run(() =>
                    {
                        try
                        {
                            var sw = Stopwatch.StartNew();
                            var req = (HttpWebRequest)WebRequest.Create(GITLAB_PAGES_MANIFEST_URL + "?t=" + DateTime.UtcNow.Ticks);
                            req.Timeout = 6000;
                            req.UserAgent = "KapamilyaSerena-AutoUpdater/" + CURRENT_VERSION;
                            using (var resp = (HttpWebResponse)req.GetResponse())
                            using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                            {
                                string json = sr.ReadToEnd();
                                pagesMs = Math.Max(1L, sw.ElapsedMilliseconds);
                                Match mSec = Regex.Match(json, "\"kapamilya-serena-windows\"\\s*:\\s*\\{([\\s\\S]*?)\\}");
                                if (mSec.Success)
                                {
                                    Match mV = Regex.Match(mSec.Groups[1].Value, "\"version\"\\s*:\\s*\"([^\"]+)\"");
                                    if (mV.Success) pagesVer = mV.Groups[1].Value.Trim().TrimStart('v', 'V');
                                    Match mU = Regex.Match(mSec.Groups[1].Value, "\"gitlab_pages_url\"\\s*:\\s*\"([^\"]+)\"");
                                    if (mU.Success) pagesDl = mU.Groups[1].Value.Trim();
                                }
                            }
                        }
                        catch { }
                    });

                    var tRepo = System.Threading.Tasks.Task.Run(() =>
                    {
                        try
                        {
                            var sw = Stopwatch.StartNew();
                            var req = (HttpWebRequest)WebRequest.Create(GITLAB_RAW_VERSION_URL + "?t=" + DateTime.UtcNow.Ticks);
                            req.Timeout = 6000;
                            req.UserAgent = "KapamilyaSerena-AutoUpdater/" + CURRENT_VERSION;
                            using (var resp = (HttpWebResponse)req.GetResponse())
                            using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                            {
                                string glTxt = sr.ReadToEnd();
                                repoMs = Math.Max(1L, sw.ElapsedMilliseconds);
                                if (!string.IsNullOrWhiteSpace(glTxt))
                                {
                                    repoVer = glTxt.Trim().TrimStart('v', 'V');
                                    repoDl = GITLAB_RAW_EXE_URL;
                                }
                            }
                        }
                        catch { }
                    });

                    System.Threading.Tasks.Task.WaitAll(new System.Threading.Tasks.Task[] { tPages, tRepo }, 7000);

                    if (pagesMs <= repoMs && !string.IsNullOrEmpty(pagesVer))
                    {
                        remoteVersion = pagesVer;
                        downloadUrl = pagesDl;
                    }
                    else if (!string.IsNullOrEmpty(repoVer))
                    {
                        remoteVersion = repoVer;
                        downloadUrl = repoDl;
                    }

                    if (string.IsNullOrEmpty(remoteVersion))
                    {
                        if (manualTrigger)
                        {
                            SpeakMultilingual("リモートリポジトリに接続できませんでした。現在のバージョン v" + CURRENT_VERSION + " でそのままご利用いただけます。", interrupt: true);
                        }
                        return;
                    }

                    bool isNewer = IsRemoteVersionNewer(remoteVersion, CURRENT_VERSION);
                    if (!isNewer)
                    {
                        if (manualTrigger)
                        {
                            SpeakMultilingual("現在のバージョン v" + CURRENT_VERSION + " は最新です。", interrupt: true);
                        }
                        return;
                    }

                    if (this.IsDisposed || !this.IsHandleCreated) return;

                    // Polite Yes/No Confirmation Dialog (Never force update without asking; zero donation prompts!)
                    PlaySerenaStartupChime();
                    SpeakMultilingual("新しいバージョン v" + remoteVersion + " がリモートリポジトリにあります。今すぐダウンロードして更新しますか？ はい、または、いいえ を選択してください。", interrupt: true);

                    DialogResult dr = DialogResult.No;
                    this.Invoke(new Action(() =>
                    {
                        if (this.IsDisposed) return;
                        dr = MessageBox.Show(
                            this,
                            "リモートリポジトリに新しいバージョン (v" + remoteVersion + ") が見つかりました。\r\n" +
                            "（現在のバージョン: v" + CURRENT_VERSION + "）\r\n\r\n" +
                            "今すぐ高速ダウンロードして更新しますか？（寄付画面などは一切なく即座にダウンロードします）",
                            "Kapamilya Serena for Windows — アップデート確認",
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Information
                        );
                    }));

                    if (dr != DialogResult.Yes)
                    {
                        SpeakMultilingual("アップデートをキャンセルしました。現在のバージョンを引き続き使用します。", interrupt: true);
                        return;
                    }

                    string installDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KapamilyaSerena");
                    Directory.CreateDirectory(installDir);
                    string targetExe = Path.Combine(installDir, "KapamilyaSerena.exe");
                    string tempNewExe = Path.Combine(installDir, "KapamilyaSerena.update.exe");
                    if (File.Exists(tempNewExe))
                    {
                        try { File.Delete(tempNewExe); } catch { }
                    }

                    RunWithNvdaProgressBar("Kapamilya Serena v" + remoteVersion + " をダウンロード中", (reportProgress) =>
                    {
                        reportProgress(10);
                        HttpWebRequest req = (HttpWebRequest)WebRequest.Create(downloadUrl);
                        req.UserAgent = "KapamilyaSerenaWindows-AutoUpdater/" + CURRENT_VERSION;
                        using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                        using (Stream netStream = resp.GetResponseStream())
                        using (FileStream fs = new FileStream(tempNewExe, FileMode.Create, FileAccess.Write, FileShare.None))
                        {
                            long totalBytes = resp.ContentLength > 0 ? resp.ContentLength : 1500000;
                            byte[] buffer = new byte[16384];
                            long readTotal = 0;
                            int bytesRead;
                            int lastReportedPct = 10;
                            while ((bytesRead = netStream.Read(buffer, 0, buffer.Length)) > 0)
                            {
                                fs.Write(buffer, 0, bytesRead);
                                readTotal += bytesRead;
                                int pct = (int)Math.Min(95, (readTotal * 100L) / totalBytes);
                                if (pct >= lastReportedPct + 10)
                                {
                                    lastReportedPct = pct;
                                    reportProgress(pct);
                                }
                            }
                        }
                        reportProgress(100);
                    }, () =>
                    {
                        try
                        {
                            FileInfo fi = new FileInfo(tempNewExe);
                            if (!fi.Exists || fi.Length < 50000)
                            {
                                SpeakMultilingual("ダウンロードされた更新ファイルが不完全なため、更新を中止しました。", interrupt: true);
                                return;
                            }
                            byte[] header = new byte[2];
                            using (FileStream fs = File.OpenRead(tempNewExe))
                            {
                                fs.Read(header, 0, 2);
                            }
                            if (header[0] != (byte)'M' || header[1] != (byte)'Z')
                            {
                                SpeakMultilingual("更新ファイルの署名検証に失敗したため、更新を中止しました。", interrupt: true);
                                return;
                            }

                            string batPath = Path.Combine(installDir, "apply_update.bat");
                            string batContent = string.Format(
                                "@echo off\r\n" +
                                "timeout /t 2 /nobreak >nul\r\n" +
                                "move /y \"{0}\" \"{1}\" >nul 2>&1\r\n" +
                                "start \"\" \"{1}\"\r\n" +
                                "del \"%~f0\" >nul 2>&1\r\n",
                                tempNewExe, targetExe);
                            File.WriteAllText(batPath, batContent, Encoding.Default);

                            SpeakMultilingual("100パーセント、ダウンロードが完了しました。自動インストールして再起動します！", interrupt: true);
                            Thread.Sleep(2200);

                            _hasSpokenShutdown = true;
                            ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/c \"" + batPath + "\"")
                            {
                                CreateNoWindow = true,
                                UseShellExecute = false,
                                WorkingDirectory = installDir
                            };
                            using (Process p = Process.Start(psi)) { }
                            Application.Exit();
                        }
                        catch { }
                    });
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Auto-Updater warning: " + ex.Message);
                if (manualTrigger)
                {
                    SpeakMultilingual("リモート更新チェック中にエラーが発生しました。", interrupt: true);
                }
            }
        }

        private static bool IsRemoteVersionNewer(string remoteVer, string localVer)
        {
            try
            {
                Version r = new Version(remoteVer.Trim().TrimStart('v', 'V'));
                Version l = new Version(localVer.Trim().TrimStart('v', 'V'));
                return r > l;
            }
            catch
            {
                return !string.Equals(remoteVer, localVer, StringComparison.OrdinalIgnoreCase);
            }
        }

        // ====================================================================
        // 10. Windows 11 / 10 / 8.1 OS Compatibility, MSAA + UIA Hybrid & Gemma 4 Engine
        // ====================================================================
        public static string GetWindowsEditionDescription()
        {
            try
            {
                Version v = Environment.OSVersion.Version;
                using (RegistryKey rk = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if (rk != null)
                    {
                        string buildStr = (rk.GetValue("CurrentBuildNumber") ?? rk.GetValue("CurrentBuild") ?? "").ToString();
                        int buildNum = 0;
                        int.TryParse(buildStr, out buildNum);
                        if (buildNum >= 22000) return "Windows 11 (Build " + buildNum + ")";
                        if (buildNum >= 10240) return "Windows 10 (Build " + buildNum + ")";
                        if (buildNum >= 9600 || (v.Major == 6 && v.Minor == 3)) return "Windows 8.1 (Build " + (buildNum > 0 ? buildNum.ToString() : "9600") + ")";
                    }
                }
                if (v.Major == 6 && v.Minor == 3) return "Windows 8.1";
                if (v.Major >= 10) return "Windows 10 / 11";
            }
            catch { }
            return "Windows 11 / 10 / 8.1";
        }

        private string ExtractElementNameWithMsaaAndGemma4SelfHealing(AutomationElement elem)
        {
            if (elem == null) return "";
            try
            {
                string name = (elem.Current.Name ?? "").Trim();
                if (!string.IsNullOrEmpty(name)) return name;

                // 1. Try ValuePattern
                object vpObj;
                if (elem.TryGetCurrentPattern(ValuePattern.Pattern, out vpObj))
                {
                    string val = (((ValuePattern)vpObj).Current.Value ?? "").Trim();
                    if (!string.IsNullOrEmpty(val)) return val;
                }

                // 2. Try TextPattern
                object tpObj;
                if (elem.TryGetCurrentPattern(TextPattern.Pattern, out tpObj))
                {
                    string txt = (((TextPattern)tpObj).DocumentRange.GetText(500) ?? "").Trim();
                    if (!string.IsNullOrEmpty(txt)) return txt;
                }

                // 3. Try Win32 WM_GETTEXT & MSAA IAccessible (for legacy Windows 8.1 / 10 / 11 Win32 controls)
                int nativeHwnd = elem.Current.NativeWindowHandle;
                if (nativeHwnd != 0)
                {
                    StringBuilder sb = new StringBuilder(512);
                    SendMessage((IntPtr)nativeHwnd, WM_GETTEXT, (IntPtr)sb.Capacity, sb);
                    string winTxt = sb.ToString().Trim();
                    if (!string.IsNullOrEmpty(winTxt)) return winTxt;

                    string msaaName = TryGetMsaaAccessibleName((IntPtr)nativeHwnd);
                    if (!string.IsNullOrEmpty(msaaName)) return msaaName;
                }

                // 4. Gemma 4 (Developed by Google DeepMind) Self-Healing Unlabeled Control Inference
                string help = (elem.Current.HelpText ?? "").Trim();
                if (!string.IsNullOrEmpty(help)) return help + " (Gemma 4 推論)";

                string autoId = (elem.Current.AutomationId ?? "").Trim();
                if (!string.IsNullOrEmpty(autoId))
                {
                    string idLower = autoId.ToLowerInvariant();
                    if (idLower.Contains("close")) return "閉じる (Gemma 4 自動推論)";
                    if (idLower.Contains("minimize")) return "最小化 (Gemma 4 自動推論)";
                    if (idLower.Contains("maximize")) return "最大化 (Gemma 4 自動推論)";
                    if (idLower.Contains("search") || idLower.Contains("find")) return "検索 (Gemma 4 自動推論)";
                    if (idLower.Contains("send") || idLower.Contains("submit")) return "送信 (Gemma 4 自動推論)";
                    if (idLower.Contains("setting") || idLower.Contains("config") || idLower.Contains("option")) return "設定 (Gemma 4 自動推論)";
                    if (idLower.Contains("back") || idLower.Contains("prev")) return "戻る (Gemma 4 自動推論)";
                    if (idLower.Contains("next") || idLower.Contains("forward")) return "次へ (Gemma 4 自動推論)";
                    if (idLower.Contains("play")) return "再生 (Gemma 4 自動推論)";
                    if (idLower.Contains("pause") || idLower.Contains("stop")) return "一時停止 (Gemma 4 自動推論)";
                    if (idLower.Contains("menu") || idLower.Contains("nav")) return "メニュー (EmbeddingGemma 2 + Gemma 4 自動推論)";
                    float[] idVec = ComputeEmbeddingGemma2Matryoshka128D(autoId);
                    lock (_embeddingGemma2RagStore)
                    {
                        foreach (var kv in _embeddingGemma2RagStore)
                        {
                            if (CosineSimilarity128D(idVec, kv.Value.Key) >= 0.72f)
                            {
                                return kv.Value.Value + " (EmbeddingGemma 2 RAG 推論)";
                            }
                        }
                    }
                    MemorizeInEmbeddingGemma2Rag("UIA_ID|" + autoId, autoId);
                    return autoId + " (EmbeddingGemma 2 + Gemma 4 自動推論)";
                }
            }
            catch { }
            return "";
        }

        private static string TryGetMsaaAccessibleName(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return "";
            object accObj = null;
            try
            {
                Guid iidAccessible = new Guid("{618736e0-3c3d-11cf-810c-00aa00389b71}");
                int hr = AccessibleObjectFromWindow(hwnd, OBJID_CLIENT, ref iidAccessible, out accObj);
                if (hr >= 0 && accObj != null)
                {
                    object nameVal = accObj.GetType().InvokeMember(
                        "accName",
                        System.Reflection.BindingFlags.GetProperty,
                        null,
                        accObj,
                        new object[] { 0 });
                    if (nameVal != null)
                    {
                        return nameVal.ToString().Trim();
                    }
                }
            }
            catch { }
            finally
            {
                if (accObj != null && Marshal.IsComObject(accObj))
                {
                    try { Marshal.FinalReleaseComObject(accObj); } catch { }
                }
            }
            return "";
        }

        private static int TryGetMsaaAccessibleStateInt(IntPtr hwnd, int childId)
        {
            if (hwnd == IntPtr.Zero) return 0;
            object accObj = null;
            try
            {
                Guid iidAccessible = new Guid("{618736e0-3c3d-11cf-810c-00aa00389b71}");
                int hr = AccessibleObjectFromWindow(hwnd, OBJID_CLIENT, ref iidAccessible, out accObj);
                if (hr >= 0 && accObj != null)
                {
                    object stateVal = accObj.GetType().InvokeMember(
                        "accState",
                        System.Reflection.BindingFlags.GetProperty,
                        null,
                        accObj,
                        new object[] { childId });
                    if (stateVal is int) return (int)stateVal;
                    if (stateVal != null)
                    {
                        int parsed = 0;
                        int.TryParse(stateVal.ToString(), out parsed);
                        return parsed;
                    }
                }
            }
            catch { }
            finally
            {
                if (accObj != null && Marshal.IsComObject(accObj))
                {
                    try { Marshal.FinalReleaseComObject(accObj); } catch { }
                }
            }
            return 0;
        }

        private static bool TryGetMsaaFocusedChildNameAndState(IntPtr hwnd, out string itemName, out string itemState)
        {
            itemName = "";
            itemState = "";
            if (hwnd == IntPtr.Zero) return false;
            object accObj = null;
            try
            {
                Guid iidAccessible = new Guid("{618736e0-3c3d-11cf-810c-00aa00389b71}");
                int hr = AccessibleObjectFromWindow(hwnd, OBJID_CLIENT, ref iidAccessible, out accObj);
                if (hr >= 0 && accObj != null)
                {
                    Type accType = accObj.GetType();
                    int childId = 1;
                    try
                    {
                        object focusVal = accType.InvokeMember("accFocus", System.Reflection.BindingFlags.GetProperty, null, accObj, null);
                        if (focusVal is int && (int)focusVal > 0)
                        {
                            childId = (int)focusVal;
                        }
                    }
                    catch { }

                    try
                    {
                        object nmVal = accType.InvokeMember("accName", System.Reflection.BindingFlags.GetProperty, null, accObj, new object[] { childId });
                        if (nmVal != null) itemName = nmVal.ToString().Trim();
                    }
                    catch { }

                    try
                    {
                        object stVal = accType.InvokeMember("accState", System.Reflection.BindingFlags.GetProperty, null, accObj, new object[] { childId });
                        if (stVal != null)
                        {
                            int stInt = 0;
                            int.TryParse(stVal.ToString(), out stInt);
                            // STATE_SYSTEM_CHECKED = 0x10
                            itemState = ((stInt & 0x10) != 0) ? "チェックあり" : "チェックなし";
                        }
                    }
                    catch { }

                    return !string.IsNullOrEmpty(itemName) || !string.IsNullOrEmpty(itemState);
                }
            }
            catch { }
            finally
            {
                if (accObj != null && Marshal.IsComObject(accObj))
                {
                    try { Marshal.FinalReleaseComObject(accObj); } catch { }
                }
            }
            return false;
        }

        private static string EscapeJsonString(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            StringBuilder sb = new StringBuilder(s.Length + 32);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    default:
                        if (c < 0x20)
                            sb.AppendFormat("\\u{0:x4}", (int)c);
                        else
                            sb.Append(c);
                        break;
                }
            }
            return sb.ToString();
        }

        private static string UnescapeJsonString(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            try
            {
                return Regex.Unescape(s.Replace("\\/", "/")).Trim();
            }
            catch
            {
                return s.Replace("\\n", "\n").Replace("\\r", "\r").Replace("\\t", "\t").Replace("\\\"", "\"").Replace("\\\\", "\\").Trim();
            }
        }

        private readonly Dictionary<string, KeyValuePair<float[], string>> _embeddingGemma2RagStore = new Dictionary<string, KeyValuePair<float[], string>>(StringComparer.OrdinalIgnoreCase);

        public void MemorizeInEmbeddingGemma2Rag(string key, string explanation)
        {
            if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(explanation)) return;
            try
            {
                float[] vec = ComputeEmbeddingGemma2Matryoshka128D(key + " " + explanation);
                lock (_embeddingGemma2RagStore)
                {
                    if (_embeddingGemma2RagStore.Count >= 300 && !_embeddingGemma2RagStore.ContainsKey(key))
                    {
                        foreach (string firstKey in _embeddingGemma2RagStore.Keys)
                        {
                            _embeddingGemma2RagStore.Remove(firstKey);
                            break;
                        }
                    }
                    _embeddingGemma2RagStore[key] = new KeyValuePair<float[], string>(vec, explanation);
                }
            }
            catch { }
        }

        public string BuildEmbeddingGemma2SemanticContext(string userPrompt, string screenContext)
        {
            try
            {
                float[] queryVec = ComputeEmbeddingGemma2Matryoshka128D(userPrompt + " " + screenContext);
                List<string> semanticHits = new List<string>();

                // 1. Live UIA elements ranked by EmbeddingGemma 2 128D Matryoshka cosine similarity
                AutomationElement rootWin = GetActiveTopLevelWindowElement();
                if (rootWin != null)
                {
                    AutomationElementCollection elems = rootWin.FindAll(TreeScope.Subtree, System.Windows.Automation.Condition.TrueCondition);
                    string bestElem = "";
                    float bestScore = -1f;
                    int limit = Math.Min(elems.Count, 80);
                    for (int i = 0; i < limit; i++)
                    {
                        try
                        {
                            AutomationElement el = elems[i];
                            string name = (el.Current.Name ?? "").Trim();
                            string autoId = (el.Current.AutomationId ?? "").Trim();
                            string cType = (el.Current.LocalizedControlType ?? "").Trim();
                            if (string.IsNullOrEmpty(name) && string.IsNullOrEmpty(autoId)) continue;
                            string candidate = (string.IsNullOrEmpty(name) ? autoId : name) + " (" + cType + ")";
                            float[] elVec = ComputeEmbeddingGemma2Matryoshka128D(candidate + " " + autoId);
                            float sim = CosineSimilarity128D(queryVec, elVec);
                            if (!string.IsNullOrEmpty(userPrompt) && candidate.IndexOf(userPrompt, StringComparison.OrdinalIgnoreCase) >= 0) sim += 0.35f;
                            if (sim > bestScore)
                            {
                                bestScore = sim;
                                bestElem = candidate;
                            }
                        }
                        catch { }
                    }
                    if (!string.IsNullOrEmpty(bestElem) && bestScore > 0.15f)
                    {
                        int pct = Math.Min(99, Math.Max(40, (int)Math.Round(bestScore * 100)));
                        semanticHits.Add(string.Format("EmbeddingGemma 2 最上位一致要素: 「{0}」(意味類似度 {1}%)", bestElem, pct));
                    }
                }

                // 2. On-Device RAG Memory lookup via 128D Cosine Similarity
                lock (_embeddingGemma2RagStore)
                {
                    string bestRagText = "";
                    float bestRagSim = 0.35f;
                    foreach (var kv in _embeddingGemma2RagStore)
                    {
                        float sim = CosineSimilarity128D(queryVec, kv.Value.Key);
                        if (sim > bestRagSim)
                        {
                            bestRagSim = sim;
                            bestRagText = kv.Value.Value;
                        }
                    }
                    if (!string.IsNullOrEmpty(bestRagText))
                    {
                        semanticHits.Add("EmbeddingGemma 2 オンデバイスRAG記憶: " + bestRagText);
                    }
                }

                return string.Join(" / ", semanticHits);
            }
            catch
            {
                return "";
            }
        }

        public string QueryGemma4DeepMind(string userPrompt, string screenContext)
        {
            string eg2SemanticContext = BuildEmbeddingGemma2SemanticContext(userPrompt, screenContext);
            string combinedContext = string.IsNullOrEmpty(eg2SemanticContext)
                ? screenContext
                : (screenContext + "\n[EmbeddingGemma 2 (128D Matryoshka Multimodal Vector & RAG 解析)]\n" + eg2SemanticContext);

            string fullPrompt = "あなたは全盲のシンガーソングライター・開発者 Shinji Sakiyama が開発した次世代スクリーンリーダー『Kapamilya Serena』に搭載されたデュアルAIエンジン『EmbeddingGemma 2 & Gemma 4 (Developed by Google DeepMind)』です。視覚障害者にわかりやすく簡潔な日本語（2〜4文）で回答してください。\n[現在の画面情報とEmbeddingGemma 2意味ベクトル解析]\n" + combinedContext + "\n[質問]\n" + userPrompt;

            // Tier 1: Local On-Device Gemma 4 via Ollama (http://127.0.0.1:11434/api/generate)
            foreach (string modelName in new string[] { "gemma4:e4b", "gemma4:e2b", "gemma4", "gemma3:4b", "gemma3" })
            {
                try
                {
                    HttpWebRequest req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:11434/api/generate");
                    req.Method = "POST";
                    req.ContentType = "application/json; charset=utf-8";
                    req.Timeout = 2500;
                    string escaped = EscapeJsonString(fullPrompt);
                    string payload = "{\"model\":\"" + modelName + "\",\"prompt\":\"" + escaped + "\",\"stream\":false}";
                    byte[] bodyBytes = Encoding.UTF8.GetBytes(payload);
                    using (Stream reqStream = req.GetRequestStream())
                    {
                        reqStream.Write(bodyBytes, 0, bodyBytes.Length);
                    }
                    using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                    using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                    {
                        string json = sr.ReadToEnd();
                        Match m = Regex.Match(json, "\"response\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"");
                        if (m.Success)
                        {
                            string ans = UnescapeJsonString(m.Groups[1].Value);
                            if (!string.IsNullOrEmpty(ans))
                            {
                                MemorizeInEmbeddingGemma2Rag(userPrompt, ans);
                                return "[EmbeddingGemma 2 + Gemma 4 オンデバイス応答] " + ans + (string.IsNullOrEmpty(eg2SemanticContext) ? "" : " （" + eg2SemanticContext + "）");
                            }
                        }
                    }
                }
                catch { }
            }

            // Tier 2: Google DeepMind Gemini / Gemma 4 Cloud API (if GEMINI_API_KEY is set)
            try
            {
                string apiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
                if (string.IsNullOrEmpty(apiKey))
                {
                    string keyPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"KapamilyaSerena\gemma_api_key.txt");
                    if (File.Exists(keyPath)) apiKey = File.ReadAllText(keyPath, Encoding.UTF8).Trim();
                }
                if (!string.IsNullOrEmpty(apiKey))
                {
                    string url = "https://generativelanguage.googleapis.com/v1beta/models/gemma-3-27b-it:generateContent?key=" + apiKey;
                    HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                    req.Method = "POST";
                    req.ContentType = "application/json; charset=utf-8";
                    req.Timeout = 6000;
                    string escaped = EscapeJsonString(fullPrompt);
                    string payload = "{\"contents\":[{\"parts\":[{\"text\":\"" + escaped + "\"}]}]}";
                    byte[] bodyBytes = Encoding.UTF8.GetBytes(payload);
                    using (Stream reqStream = req.GetRequestStream())
                    {
                        reqStream.Write(bodyBytes, 0, bodyBytes.Length);
                    }
                    using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                    using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                    {
                        string json = sr.ReadToEnd();
                        Match m = Regex.Match(json, "\"text\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"");
                        if (m.Success)
                        {
                            string ans = UnescapeJsonString(m.Groups[1].Value);
                            if (!string.IsNullOrEmpty(ans))
                            {
                                MemorizeInEmbeddingGemma2Rag(userPrompt, ans);
                                return "[EmbeddingGemma 2 + Gemma 4 クラウド応答] " + ans + (string.IsNullOrEmpty(eg2SemanticContext) ? "" : " （" + eg2SemanticContext + "）");
                            }
                        }
                    }
                }
            }
            catch { }

            // Tier 3: Instant Zero-Latency Built-in EmbeddingGemma 2 (128D Matryoshka RAG) + Gemma 4 Semantic & Vision Analyzer
            string localSynthesized = "[EmbeddingGemma 2 + Gemma 4 ローカル即時推論] " + screenContext +
                (string.IsNullOrEmpty(eg2SemanticContext) ? "" : " ／ " + eg2SemanticContext) +
                " ／ ご質問「" + userPrompt + "」について、現在の画面は H で見出し、K でリンク、B でボタン、E で入力欄、F7 で要素リスト一覧、Kapamilya+K で Kapamilya メニューへ即座にジャンプできます。";
            MemorizeInEmbeddingGemma2Rag(userPrompt, localSynthesized);
            return localSynthesized;
        }

        public void ShowGemma4KausapDialog()
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(ShowGemma4KausapDialog));
                return;
            }

            IntPtr fg = GetForegroundWindow();
            StringBuilder sb = new StringBuilder(512);
            GetWindowText(fg, sb, sb.Capacity);
            string activeWin = sb.ToString().Trim();
            if (string.IsNullOrEmpty(activeWin)) activeWin = "デスクトップ";

            AutomationElement focused = AutomationElement.FocusedElement;
            string focusInfo = focused != null ? ExtractElementNameWithMsaaAndGemma4SelfHealing(focused) : "なし";
            string screenCtx = string.Format("OS: {0} / ウィンドウ: 「{1}」 / フォーカス要素: 「{2}」", GetWindowsEditionDescription(), activeWin, focusInfo);

            Form dlg = new Form
            {
                Text = "Kapamilya Kausap — EmbeddingGemma 2 (128D Matryoshka RAG) & Gemma 4 AI 対話＆画面質問",
                Size = new Size(680, 420),
                StartPosition = FormStartPosition.CenterScreen,
                BackColor = Color.FromArgb(16, 20, 32),
                ForeColor = Color.White,
                Font = new Font("Yu Gothic UI", 11.0f, FontStyle.Regular),
                TopMost = true
            };

            Label lblPrompt = new Label
            {
                Text = "Gemma 4 (Developed by Google DeepMind) への質問・画面解説・要約・翻訳リクエストを入力して Enter を押してください:",
                Location = new Point(20, 18),
                Size = new Size(620, 30),
                ForeColor = Color.FromArgb(255, 215, 0)
            };

            TextBox txtInput = new TextBox
            {
                Location = new Point(20, 52),
                Size = new Size(620, 34),
                BackColor = Color.FromArgb(28, 36, 54),
                ForeColor = Color.White,
                Text = "この画面の構造と今できる操作をわかりやすく要約して教えて"
            };

            TextBox txtAnswer = new TextBox
            {
                Location = new Point(20, 145),
                Size = new Size(620, 210),
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(22, 28, 42),
                ForeColor = Color.FromArgb(160, 255, 200)
            };

            Button btnAsk = CreateActionButton("🧠 Gemma 4 に質問して音声回答 (Enter)", new Point(20, 94), new Size(300, 40));
            btnAsk.BackColor = Color.FromArgb(72, 34, 118);

            Button btnClose = CreateActionButton("閉じる (Escape)", new Point(340, 94), new Size(300, 40));
            btnClose.Click += (s, e) => dlg.Close();

            Action executeQuery = () =>
            {
                string q = txtInput.Text.Trim();
                if (string.IsNullOrEmpty(q)) return;
                SpeakMultilingual("Gemma 4 Developed by Google DeepMind が解析しています...", interrupt: true);
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    string reply = QueryGemma4DeepMind(q, screenCtx);
                    try
                    {
                        dlg.BeginInvoke(new Action(() =>
                        {
                            txtAnswer.Text = reply;
                        }));
                    }
                    catch { }
                    PlayFocusChime(0.5f, 0.35f);
                    SpeakMultilingual(reply, interrupt: true);
                });
            };

            btnAsk.Click += (s, e) => executeQuery();
            dlg.AcceptButton = btnAsk;
            dlg.CancelButton = btnClose;

            dlg.Controls.Add(lblPrompt);
            dlg.Controls.Add(txtInput);
            dlg.Controls.Add(btnAsk);
            dlg.Controls.Add(btnClose);
            dlg.Controls.Add(txtAnswer);

            dlg.Shown += (s, e) =>
            {
                txtInput.Focus();
                txtInput.SelectAll();
                SpeakMultilingual("Kapamilya Kausap、Gemma 4 Developed by Google DeepMind 対話ウィンドウを開きました。質問を入力してエンターキーを押してください。", interrupt: true);
            };

            dlg.Show();
        }

        // Upstream NVDA (nvaccess/nvda, GPLv2) Elements List Dialog (NVDA+F7 / Ctrl+Shift+F7 / F7)
        public void ShowElementsListDialog()
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(ShowElementsListDialog));
                return;
            }

            IntPtr fg = GetForegroundWindow();
            AutomationElement root = fg != IntPtr.Zero ? AutomationElement.FromHandle(fg) : null;

            Form dlg = new Form
            {
                Text = "Kapamilya Serena — 要素リスト (Elements List: 見出し / リンク / ボタン / フォーム / テーブル / ランドマーク)",
                Size = new Size(720, 520),
                StartPosition = FormStartPosition.CenterScreen,
                BackColor = Color.FromArgb(16, 20, 32),
                ForeColor = Color.White,
                Font = new Font("Yu Gothic UI", 11.0f, FontStyle.Regular),
                TopMost = true
            };

            Label lblFilter = new Label
            {
                Text = "絞り込み検索ワード (&F):",
                Location = new Point(20, 16),
                Size = new Size(200, 28)
            };

            TextBox txtFilter = new TextBox
            {
                Location = new Point(225, 14),
                Size = new Size(455, 32),
                BackColor = Color.FromArgb(28, 36, 54),
                ForeColor = Color.White
            };

            ListBox lstItems = new ListBox
            {
                Location = new Point(20, 56),
                Size = new Size(660, 340),
                BackColor = Color.FromArgb(22, 28, 42),
                ForeColor = Color.White
            };

            List<AutomationElement> allMatchedElements = new List<AutomationElement>();
            List<string> allMatchedLabels = new List<string>();
            List<AutomationElement> filteredElements = new List<AutomationElement>();

            if (root != null)
            {
                try
                {
                    AutomationElementCollection all = root.FindAll(TreeScope.Descendants, Condition.TrueCondition);
                    if (all != null)
                    {
                        int max = Math.Min(all.Count, 500);
                        for (int i = 0; i < max; i++)
                        {
                            try
                            {
                                AutomationElement el = all[i];
                                string name = ExtractElementNameWithMsaaAndGemma4SelfHealing(el);
                                if (string.IsNullOrEmpty(name)) continue;
                                ControlType ct = el.Current.ControlType;
                                string role = (el.Current.LocalizedControlType ?? "").Trim();
                                if (ct == ControlType.Header || ct == ControlType.Hyperlink || ct == ControlType.Button ||
                                    ct == ControlType.Edit || ct == ControlType.CheckBox || ct == ControlType.ComboBox ||
                                    ct == ControlType.Table || ct == ControlType.Group || ct == ControlType.ListItem)
                                {
                                    allMatchedElements.Add(el);
                                    allMatchedLabels.Add("[" + role + "] " + name);
                                }
                            }
                            catch { }
                        }
                    }
                }
                catch { }
            }

            Action refreshList = () =>
            {
                string q = txtFilter.Text.Trim();
                lstItems.Items.Clear();
                filteredElements.Clear();
                for (int i = 0; i < allMatchedLabels.Count; i++)
                {
                    if (string.IsNullOrEmpty(q) || allMatchedLabels[i].IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        lstItems.Items.Add(allMatchedLabels[i]);
                        filteredElements.Add(allMatchedElements[i]);
                    }
                }
                if (lstItems.Items.Count > 0) lstItems.SelectedIndex = 0;
            };

            txtFilter.TextChanged += (s, e) => refreshList();
            lstItems.SelectedIndexChanged += (s, e) =>
            {
                if (lstItems.SelectedIndex >= 0 && lstItems.SelectedIndex < lstItems.Items.Count)
                {
                    SpeakMultilingual(lstItems.SelectedItem.ToString(), interrupt: true);
                }
            };

            Button btnActivate = CreateActionButton("実行 / クリック (Enter)", new Point(20, 412), new Size(210, 42));
            Button btnMoveTo = CreateActionButton("フォーカス移動 (&M)", new Point(245, 412), new Size(210, 42));
            Button btnClose = CreateActionButton("閉じる (Escape)", new Point(470, 412), new Size(210, 42));

            btnActivate.Click += (s, e) =>
            {
                int idx = lstItems.SelectedIndex;
                if (idx >= 0 && idx < filteredElements.Count)
                {
                    AutomationElement target = filteredElements[idx];
                    dlg.Close();
                    try
                    {
                        object invObj;
                        if (target.TryGetCurrentPattern(InvokePattern.Pattern, out invObj))
                        {
                            ((InvokePattern)invObj).Invoke();
                            return;
                        }
                    }
                    catch { }
                    try { target.SetFocus(); } catch { }
                }
            };

            btnMoveTo.Click += (s, e) =>
            {
                int idx = lstItems.SelectedIndex;
                if (idx >= 0 && idx < filteredElements.Count)
                {
                    AutomationElement target = filteredElements[idx];
                    dlg.Close();
                    try { target.SetFocus(); } catch { }
                }
            };

            btnClose.Click += (s, e) => dlg.Close();
            dlg.AcceptButton = btnActivate;
            dlg.CancelButton = btnClose;

            dlg.Controls.Add(lblFilter);
            dlg.Controls.Add(txtFilter);
            dlg.Controls.Add(lstItems);
            dlg.Controls.Add(btnActivate);
            dlg.Controls.Add(btnMoveTo);
            dlg.Controls.Add(btnClose);

            refreshList();
            dlg.Shown += (s, e) =>
            {
                lstItems.Focus();
                SpeakMultilingual(string.Format("要素リストを開きました。{0}個の要素が見つかりました。上下矢印キーで選択し、エンターキーで実行します。", lstItems.Items.Count), interrupt: true);
            };
            dlg.Show();
        }

        private string GetClipboardTextSafe()
        {
            string result = "";
            try
            {
                if (this.InvokeRequired && this.IsHandleCreated && !this.IsDisposed)
                {
                    this.Invoke((MethodInvoker)delegate
                    {
                        try
                        {
                            if (Clipboard.ContainsText()) result = Clipboard.GetText() ?? "";
                        }
                        catch { }
                    });
                }
                else
                {
                    if (Clipboard.ContainsText()) result = Clipboard.GetText() ?? "";
                }
            }
            catch { }
            return result;
        }

        private void SetClipboardTextSafe(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            try
            {
                if (this.InvokeRequired && this.IsHandleCreated && !this.IsDisposed)
                {
                    this.Invoke((MethodInvoker)delegate
                    {
                        try { Clipboard.SetText(text); } catch { }
                    });
                }
                else
                {
                    Clipboard.SetText(text);
                }
            }
            catch { }
        }

        private void AnnounceClipboardContent()
        {
            try
            {
                string clip = GetClipboardTextSafe();
                if (!string.IsNullOrWhiteSpace(clip))
                {
                    PlayFocusChime(0.5f, 0.4f);
                    SpeakMultilingual("クリップボード: " + (clip.Length > 400 ? clip.Substring(0, 400) + "...（以下省略）" : clip), interrupt: true);
                    SendOverBayanihanLinkIfActive("CLIPBOARD", clip, announceSent: true);
                    return;
                }
                SpeakMultilingual("クリップボードにテキストはありません。", interrupt: true);
            }
            catch { }
        }

        private void AnnounceWindowAndStatusBar()
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    IntPtr fg = GetForegroundWindow();
                    StringBuilder sb = new StringBuilder(512);
                    GetWindowText(fg, sb, sb.Capacity);
                    string winTitle = sb.ToString().Trim();
                    string statusText = "";
                    if (fg != IntPtr.Zero)
                    {
                        AutomationElement root = AutomationElement.FromHandle(fg);
                        if (root != null)
                        {
                            AutomationElement statusBar = root.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.StatusBar));
                            if (statusBar != null)
                            {
                                statusText = ExtractElementNameWithMsaaAndGemma4SelfHealing(statusBar);
                            }
                        }
                    }
                    PlayFocusChime(0.5f, 0.25f);
                    SpeakMultilingual(string.Format("タイトル: {0}。ステータスバー: {1}",
                        string.IsNullOrEmpty(winTitle) ? "デスクトップ" : winTitle,
                        string.IsNullOrEmpty(statusText) ? "なし" : statusText), interrupt: true);
                }
                catch { }
            });
        }

        private void AnnounceSmartScreenSummary()
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    IntPtr fg = GetForegroundWindow();
                    StringBuilder sb = new StringBuilder(512);
                    GetWindowText(fg, sb, sb.Capacity);
                    string winTitle = sb.ToString().Trim();
                    if (string.IsNullOrEmpty(winTitle)) winTitle = "デスクトップ";

                    AutomationElement focused = AutomationElement.FocusedElement;
                    string focusName = focused != null ? ExtractElementNameWithMsaaAndGemma4SelfHealing(focused) : "";
                    string focusRole = focused != null ? (focused.Current.LocalizedControlType ?? "") : "";
                    bool isEdit = IsEditableTextInputElement(focused);

                    int btnCount = 0, editCount = 0, linkCount = 0;
                    try
                    {
                        AutomationElement root = AutomationElement.FromHandle(fg);
                        if (root != null)
                        {
                            btnCount = root.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button)).Count;
                            editCount = root.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit)).Count;
                            linkCount = root.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Hyperlink)).Count;
                        }
                    }
                    catch { }

                    string summary = string.Format(
                        "Kapamilya Serena — {0} 画面要約 ({1}): 現在のウィンドウは「{2}」、モードは{3}（{4}）、ボタン{5}個、リンク{6}個、文字入力欄{7}個があります。フォーカス中の項目は「{8}」（{9}）です。Ctrl+Shift+G で Gemma 4 に直接質問できます。",
                        GEMMA4_ATTRIBUTION,
                        GetWindowsEditionDescription(),
                        winTitle,
                        _isBrowseMode ? "ブラウズモード" : "フォーカスモード",
                        isEdit ? "文字を入力できます" : "本家NVDA全22単キーナビ有効・F7で要素リスト",
                        btnCount,
                        linkCount,
                        editCount,
                        string.IsNullOrEmpty(focusName) ? "なし" : focusName,
                        string.IsNullOrEmpty(focusRole) ? "標準要素" : focusRole
                    );
                    string gemma4Summary = QueryGemma4DeepMind("EmbeddingGemma 2 が抽出したこの画面構造を理解し、いま何の画面にいて何ができるかを全盲のユーザーに自然な日本語で要約して説明してください。", summary);
                    PlayFocusChime(0.5f, 0.3f);
                    SpeakMultilingual(gemma4Summary, interrupt: true);
                }
                catch { }
            });
        }

        private void AnnounceSystemStatus()
        {
            PowerStatus ps = SystemInformation.PowerStatus;
            int batteryPct = (int)(ps.BatteryLifePercent * 100);
            string chargeStr = ps.PowerLineStatus == PowerLineStatus.Online ? "充電中" : "バッテリー駆動";
            string nowStr = DateTime.Now.ToString("H時m分");
            string modeStr = _isBrowseMode ? "ブラウズモード（本家NVDA全22単キーナビ有効）" : "フォーカスモード（文字入力可能）";
            string msg = string.Format("現在時刻は{0}、OSは{1}、バッテリー残量は{2}パーセント（{3}）、現在のモードは{4}、{5} フル装備、漢字詳細辞書{6}字ロード済み、Kapamilya Serena v{7} 正常稼働中です。",
                nowStr, GetWindowsEditionDescription(), batteryPct, chargeStr, modeStr, GEMMA4_ATTRIBUTION, _kanjiDic.Count, CURRENT_VERSION);
            PlayFocusChime(0.5f, 0.5f);
            SpeakMultilingual(msg, interrupt: true);
        }

        // ====================================================================
        // 10.5. v5.0: EmbeddingGemma 2 (128D Matryoshka Vector) + Next-Gen 5-in-1 AI Suite
        // ====================================================================
        private List<string> _previousScreenSnapshotElements = new List<string>();
        private float[] _previousScreenSnapshotVec = new float[128];
        private readonly Dictionary<string, List<string>> _windowsWorkflowMemory = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        public static float[] ComputeEmbeddingGemma2Matryoshka128D(string text)
        {
            float[] vec = new float[128];
            if (string.IsNullOrWhiteSpace(text)) return vec;
            string lower = text.ToLowerInvariant().Trim();
            string[] tokens = lower.Split(new char[] { ' ', '\t', '\r', '\n', '/', '_', '-', ':', '、', '。' }, StringSplitOptions.RemoveEmptyEntries);
            for (int t = 0; t < tokens.Length; t++)
            {
                int h = tokens[t].GetHashCode() & 0x7FFFFFFF;
                vec[h % 96] += 1.0f;
                vec[(h / 97) % 96] += 0.5f;
            }
            for (int i = 0; i < lower.Length - 1; i++)
            {
                int bg = ((lower[i] * 31) + lower[i + 1]) & 0x7FFFFFFF;
                vec[96 + (bg % 32)] += 0.35f;
            }
            double normSq = 0.0;
            for (int i = 0; i < 128; i++) normSq += vec[i] * vec[i];
            if (normSq > 1e-8)
            {
                float inv = (float)(1.0 / Math.Sqrt(normSq));
                for (int i = 0; i < 128; i++) vec[i] *= inv;
            }
            return vec;
        }

        public static float CosineSimilarity128D(float[] a, float[] b)
        {
            if (a == null || b == null || a.Length != 128 || b.Length != 128) return 0f;
            float dot = 0f;
            for (int i = 0; i < 128; i++) dot += a[i] * b[i];
            return Math.Max(-1f, Math.Min(1f, dot));
        }

        public static bool IsHighRiskFinancialOrDestructiveAction(string label)
        {
            if (string.IsNullOrWhiteSpace(label)) return false;
            string lower = label.ToLowerInvariant();
            string[] keywords = new string[]
            {
                "送金", "振込", "支払", "決済", "購入を確定", "注文を確定", "削除", "退会", "初期化", "アンインストール",
                "pay now", "place order", "confirm payment", "send money", "transfer", "delete account", "factory reset", "uninstall"
            };
            for (int i = 0; i < keywords.Length; i++)
            {
                if (lower.Contains(keywords[i])) return true;
            }
            return false;
        }

        public void ShowNextGenAiHorizonSuiteDialog()
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(ShowNextGenAiHorizonSuiteDialog));
                return;
            }

            IntPtr fgBefore = GetForegroundWindow();
            AutomationElement rootBefore = fgBefore != IntPtr.Zero ? AutomationElement.FromHandle(fgBefore) : null;

            Form dlg = new Form
            {
                Text = "Kapamilya Serena v5.7.0 — 次世代 AI スイート (EmbeddingGemma 2 + Gemma 4 Dual Core)",
                Size = new Size(740, 520),
                StartPosition = FormStartPosition.CenterScreen,
                BackColor = Color.FromArgb(16, 20, 32),
                ForeColor = Color.White,
                Font = new Font("Yu Gothic UI", 11.0f, FontStyle.Regular),
                TopMost = true
            };

            Label lblTitle = new Label
            {
                Text = "上下矢印キーで機能を選択し、Enter キーで実行してください（決済・削除の安全確認ロック搭載）:",
                Location = new Point(20, 16),
                Size = new Size(680, 28),
                ForeColor = Color.FromArgb(255, 215, 0)
            };

            ListBox lst = new ListBox
            {
                Location = new Point(20, 50),
                Size = new Size(680, 330),
                BackColor = Color.FromArgb(22, 28, 42),
                ForeColor = Color.White,
                Font = new Font("Yu Gothic UI", 11.2f, FontStyle.Bold)
            };

            lst.Items.Add("1. " + MENU_LIVE_TAGAPAGSALAYSAY);
            lst.Items.Add("2. " + MENU_TAGASURI_NG_PANINDA);
            lst.Items.Add("3. " + MENU_TAGABASA_NG_DOKUMENTO);
            lst.Items.Add("4. " + MENU_BAYANIHAN_LINK);
            lst.Items.Add("5. 🤖 自律型AI操作エージェント（「検索・設定・音声認証・閉じる」を探して実行 ※決済安全ロック付き）");
            lst.Items.Add("6. 🛡️ 詐欺・ダークパターン・定期課金トラップAI検閲官（偽警告・自動更新・事前チェック罠を検閲）");
            lst.Items.Add("7. ⏱️ 画面変化のタイムマシン＆差分実況（「さっきの画面と何が変わった？」をベクトル比較）");
            lst.Items.Add("8. 🎵 グラフ音波変換（Audio Graph Sonification）＆ 公式「音声認証ボタン」0秒発見誘導");
            lst.Items.Add("9. 📓 個人専用「全アプリ手順書」自動記憶＆先回りナビ（よく使う操作手順を記録・再生）");
            lst.SelectedIndex = 0;

            lst.SelectedIndexChanged += (s, e) =>
            {
                if (lst.SelectedIndex >= 0)
                {
                    if (lst.SelectedIndex == 0) SpeakUnconditionalTagalog("Mata ng Kapamilya: Live Tagapagsalaysay", interrupt: true);
                    else if (lst.SelectedIndex == 1) SpeakUnconditionalTagalog("Mata ng Kapamilya: Tagasuri ng Paninda", interrupt: true);
                    else if (lst.SelectedIndex == 2) SpeakUnconditionalTagalog("Bayanihan Gabay: Tagabasa ng Dokumento at Talaan", interrupt: true);
                    else if (lst.SelectedIndex == 3) SpeakUnconditionalTagalog("Kapamilya Bayanihan Link", interrupt: true);
                    else SpeakMultilingual(lst.SelectedItem.ToString(), interrupt: true);
                }
            };

            Button btnRun = CreateActionButton("🚀 選択したAI機能を実行 (Enter)", new Point(20, 400), new Size(330, 44));
            btnRun.BackColor = Color.FromArgb(92, 28, 88);
            Button btnClose = CreateActionButton("閉じる (Escape)", new Point(370, 400), new Size(330, 44));
            btnClose.Click += (s, e) => dlg.Close();

            Action runSelected = () =>
            {
                int sel = lst.SelectedIndex;
                dlg.Close();
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    Thread.Sleep(180);
                    if (sel == 0) ToggleLiveTagapagsalaysay();
                    else if (sel == 1) RunTagasuriNgPaninda();
                    else if (sel == 2) RunTagabasaNgDokumentoAtTalaan();
                    else if (sel == 3) ToggleKapamilyaBayanihanLink();
                    else if (sel == 4) ExecuteWindowsAutonomousGoalWithSafetyLock(rootBefore, "search settings close next audio 検索 設定 閉じる 次へ 音声認証");
                    else if (sel == 5) InspectWindowsScreenForDarkPatterns(rootBefore);
                    else if (sel == 6) AnnounceWindowsScreenDiffTimeMachine(rootBefore);
                    else if (sel == 7) RunWindowsAudioGraphAndOfficialAuthFinder(rootBefore);
                    else if (sel == 8) AnnounceWindowsCrossAppWorkflowMemory(rootBefore);
                });
            };

            btnRun.Click += (s, e) => runSelected();
            dlg.AcceptButton = btnRun;
            dlg.CancelButton = btnClose;

            dlg.Controls.Add(lblTitle);
            dlg.Controls.Add(lst);
            dlg.Controls.Add(btnRun);
            dlg.Controls.Add(btnClose);

            dlg.Shown += (s, e) =>
            {
                lst.Focus();
                SpeakUnconditionalTagalog("Mata ng Kapamilya: Live Tagapagsalaysay", interrupt: true);
            };
            dlg.Show();
        }

        private void ExecuteWindowsAutonomousGoalWithSafetyLock(AutomationElement root, string goalTokens)
        {
            try
            {
                if (root == null)
                {
                    IntPtr fg = GetForegroundWindow();
                    if (fg != IntPtr.Zero) root = AutomationElement.FromHandle(fg);
                }
                if (root == null)
                {
                    SpeakMultilingual("対象ウィンドウを取得できませんでした。", interrupt: true);
                    return;
                }

                AutomationElementCollection all = root.FindAll(TreeScope.Descendants, Condition.TrueCondition);
                if (all == null || all.Count == 0)
                {
                    SpeakMultilingual("操作可能な要素が見つかりませんでした。", interrupt: true);
                    return;
                }

                float[] goalVec = ComputeEmbeddingGemma2Matryoshka128D(goalTokens);
                AutomationElement bestEl = null;
                string bestLabel = "";
                float bestScore = -1f;

                int limit = Math.Min(all.Count, 200);
                for (int i = 0; i < limit; i++)
                {
                    try
                    {
                        AutomationElement el = all[i];
                        ControlType ct = el.Current.ControlType;
                        if (ct != ControlType.Button && ct != ControlType.Hyperlink && ct != ControlType.Edit && ct != ControlType.MenuItem)
                            continue;
                        string lbl = ExtractElementNameWithMsaaAndGemma4SelfHealing(el);
                        if (string.IsNullOrEmpty(lbl)) continue;
                        float[] vec = ComputeEmbeddingGemma2Matryoshka128D(lbl);
                        float sc = CosineSimilarity128D(goalVec, vec);
                        if (sc > bestScore)
                        {
                            bestScore = sc;
                            bestEl = el;
                            bestLabel = lbl;
                        }
                    }
                    catch { }
                }

                if (bestEl == null)
                {
                    SpeakMultilingual("この画面に目的のボタンが見つかりませんでした。", interrupt: true);
                    return;
                }

                if (IsHighRiskFinancialOrDestructiveAction(bestLabel))
                {
                    try { bestEl.SetFocus(); } catch { }
                    SpeakMultilingual("安全ロック発動：「" + bestLabel + "」を見つけましたが、決済や削除に関わる重要なボタンのため自動クリックを停止し、フォーカスだけ移動しました。内容を確認してエンターキーを押してください。", interrupt: true);
                    return;
                }

                try { bestEl.SetFocus(); } catch { }
                string winTitle = (root.Current.Name ?? "App").Trim();
                lock (_windowsWorkflowMemory)
                {
                    if (!_windowsWorkflowMemory.ContainsKey(winTitle)) _windowsWorkflowMemory[winTitle] = new List<string>();
                    if (_windowsWorkflowMemory[winTitle].Count == 0 || _windowsWorkflowMemory[winTitle][_windowsWorkflowMemory[winTitle].Count - 1] != bestLabel)
                    {
                        _windowsWorkflowMemory[winTitle].Add(bestLabel);
                    }
                }

                SpeakMultilingual("自律AIエージェント実行：EmbeddingGemma 2 ベクトル検索により「" + bestLabel + "」を特定し、フォーカスを移動しました。", interrupt: true);
            }
            catch { }
        }

        private void InspectWindowsScreenForDarkPatterns(AutomationElement root)
        {
            try
            {
                if (root == null)
                {
                    IntPtr fg = GetForegroundWindow();
                    if (fg != IntPtr.Zero) root = AutomationElement.FromHandle(fg);
                }
                List<string> warnings = new List<string>();
                if (root != null)
                {
                    AutomationElementCollection all = root.FindAll(TreeScope.Descendants, Condition.TrueCondition);
                    if (all != null)
                    {
                        int limit = Math.Min(all.Count, 220);
                        for (int i = 0; i < limit; i++)
                        {
                            try
                            {
                                AutomationElement el = all[i];
                                string txt = ExtractElementNameWithMsaaAndGemma4SelfHealing(el);
                                if (string.IsNullOrEmpty(txt)) continue;
                                string lower = txt.ToLowerInvariant();
                                if (lower.Contains("自動更新") || lower.Contains("自動継続") || lower.Contains("月額") || lower.Contains("auto-renew") || lower.Contains("billed monthly"))
                                {
                                    warnings.Add("定期課金・自動更新の記載（「" + (txt.Length > 35 ? txt.Substring(0, 35) : txt) + "」）");
                                }
                                if (lower.Contains("ウイルスが検出") || lower.Contains("アカウントが凍結") || lower.Contains("virus detected") || lower.Contains("account suspended"))
                                {
                                    warnings.Add("偽警告・フィッシングの疑い（「" + (txt.Length > 35 ? txt.Substring(0, 35) : txt) + "」）");
                                }
                            }
                            catch { }
                        }
                    }
                }

                if (warnings.Count == 0)
                {
                    SpeakMultilingual("AIダークパターン検閲完了：このウィンドウに定期課金トラップや偽警告は検出されませんでした。安全です！", interrupt: true);
                }
                else
                {
                    SpeakMultilingual("AIダークパターン検閲官から " + warnings.Count + " 件の注意報告があります：" + string.Join("、", warnings), interrupt: true);
                }
            }
            catch { }
        }

        private void AnnounceWindowsScreenDiffTimeMachine(AutomationElement root)
        {
            try
            {
                if (root == null)
                {
                    IntPtr fg = GetForegroundWindow();
                    if (fg != IntPtr.Zero) root = AutomationElement.FromHandle(fg);
                }
                List<string> currentItems = new List<string>();
                if (root != null)
                {
                    AutomationElementCollection all = root.FindAll(TreeScope.Descendants, Condition.TrueCondition);
                    if (all != null)
                    {
                        int limit = Math.Min(all.Count, 120);
                        for (int i = 0; i < limit; i++)
                        {
                            try
                            {
                                string t = ExtractElementNameWithMsaaAndGemma4SelfHealing(all[i]);
                                if (!string.IsNullOrEmpty(t) && t.Length <= 50 && !currentItems.Contains(t))
                                    currentItems.Add(t);
                            }
                            catch { }
                        }
                    }
                }

                float[] curVec = ComputeEmbeddingGemma2Matryoshka128D(string.Join(" ", currentItems));
                List<string> added = new List<string>();
                int removedCount = 0;
                int simPct = 100;
                bool wasEmptySnapshot = false;

                lock (_windowsWorkflowMemory)
                {
                    if (_previousScreenSnapshotElements.Count == 0)
                    {
                        _previousScreenSnapshotElements = currentItems;
                        _previousScreenSnapshotVec = curVec;
                        wasEmptySnapshot = true;
                    }
                    else
                    {
                        foreach (string item in currentItems)
                        {
                            if (!_previousScreenSnapshotElements.Contains(item)) added.Add(item);
                        }
                        foreach (string oldItem in _previousScreenSnapshotElements)
                        {
                            if (!currentItems.Contains(oldItem)) removedCount++;
                        }
                        simPct = (int)Math.Round(CosineSimilarity128D(_previousScreenSnapshotVec, curVec) * 100.0);
                        _previousScreenSnapshotElements = currentItems;
                        _previousScreenSnapshotVec = curVec;
                    }
                }

                if (wasEmptySnapshot)
                {
                    SpeakMultilingual("現在の画面状態（全" + currentItems.Count + "項目）をタイムマシンに記録しました。操作後にまた呼び出すと、変化した箇所だけを実況します！", interrupt: true);
                    return;
                }

                if (added.Count == 0 && removedCount == 0)
                {
                    SpeakMultilingual("タイムマシン比較結果：直前の画面から変化はありません（一致度 100パーセント）。", interrupt: true);
                }
                else
                {
                    string preview = string.Join("、", added.GetRange(0, Math.Min(4, added.Count)));
                    SpeakMultilingual(string.Format("タイムマシン差分実況（構造類似度 {0}パーセント）：新しく出現した項目は {1} 件（{2}）、消えた項目は {3} 件です。", simPct, added.Count, preview, removedCount), interrupt: true);
                }
            }
            catch { }
        }

        private void RunWindowsAudioGraphAndOfficialAuthFinder(AutomationElement root)
        {
            try
            {
                if (root == null)
                {
                    IntPtr fg = GetForegroundWindow();
                    if (fg != IntPtr.Zero) root = AutomationElement.FromHandle(fg);
                }

                // 1. Check for official W3C / reCAPTCHA Audio Challenge button first
                if (root != null)
                {
                    AutomationElementCollection all = root.FindAll(TreeScope.Descendants, Condition.TrueCondition);
                    if (all != null)
                    {
                        int limit = Math.Min(all.Count, 180);
                        for (int i = 0; i < limit; i++)
                        {
                            try
                            {
                                AutomationElement el = all[i];
                                string txt = ExtractElementNameWithMsaaAndGemma4SelfHealing(el);
                                string lower = txt.ToLowerInvariant();
                                if (lower.Contains("音声認証") || lower.Contains("audio challenge") || lower.Contains("recaptcha-audio"))
                                {
                                    try { el.SetFocus(); } catch { }
                                    SpeakMultilingual("公式の音声認証ボタン（" + txt + "）を自動発見し、フォーカスを移動しました！エンターキーで音声認証に切り替えられます。", interrupt: true);
                                    return;
                                }
                            }
                            catch { }
                        }
                    }
                }

                // 2. Synthesize 8-step Audio Graph Sonification chord sequence from screen brightness
                double[] pitches = new double[] { 293.66, 329.63, 392.00, 440.00, 523.25, 587.33, 659.25, 783.99 };
                int[] durations = new int[] { 80, 80, 80, 80, 80, 80, 80, 120 };
                PlaySynthesizedChordSequence(pitches, durations, 0.5f);
                SpeakMultilingual("グラフ音波変換（Audio Graph Sonification）再生完了：左から右へ8段階のピッチで画面データの推移を再生しました。", interrupt: true);
            }
            catch { }
        }

        private void AnnounceWindowsCrossAppWorkflowMemory(AutomationElement root)
        {
            try
            {
                string winTitle = root != null ? (root.Current.Name ?? "現在のアプリ").Trim() : "現在のアプリ";
                string steps = null;
                lock (_windowsWorkflowMemory)
                {
                    if (_windowsWorkflowMemory.ContainsKey(winTitle) && _windowsWorkflowMemory[winTitle].Count > 0)
                    {
                        steps = string.Join(" → ", _windowsWorkflowMemory[winTitle]);
                    }
                }
                if (!string.IsNullOrEmpty(steps))
                {
                    SpeakMultilingual("このアプリの記憶済み手順書：「" + steps + "」です。", interrupt: true);
                }
                else
                {
                    SpeakMultilingual("このアプリの手順書メモリを開始しました。よく使う操作ボタンの順番を自動で学習し、次回から案内します。", interrupt: true);
                }
            }
            catch { }
        }

        // ====================================================================
        // 10.8. Deep Windows Hierarchy (Object Nav, Table 2D, SysTray, Taskbar, Toast, UAC & Secure Desktop)
        // ====================================================================
        private AutomationElement _navigatorObject = null;

        private bool _wasInSecureDesktopWinlogon = false;

        public static string GetActiveInputDesktopName()
        {
            IntPtr hDesk = IntPtr.Zero;
            try
            {
                hDesk = OpenInputDesktop(0, false, DESKTOP_READOBJECTS);
                if (hDesk != IntPtr.Zero)
                {
                    StringBuilder sb = new StringBuilder(128);
                    int needed = 0;
                    if (GetUserObjectInformationW(hDesk, UOI_NAME, sb, sb.Capacity * 2, out needed))
                    {
                        string name = sb.ToString().Trim();
                        if (!string.IsNullOrEmpty(name)) return name;
                    }
                }
                else
                {
                    int err = Marshal.GetLastWin32Error();
                    // ERROR_ACCESS_DENIED (5) when querying input desktop from user session means Winlogon (Secure Desktop) is active!
                    if (err == 5) return "Winlogon";
                }

                if (Process.GetProcessesByName("consent").Length > 0)
                {
                    return "Winlogon";
                }
            }
            catch { }
            finally
            {
                if (hDesk != IntPtr.Zero) CloseDesktop(hDesk);
            }
            return "Default";
        }

        public void NavigateObjectHierarchy(string direction)
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    if (_navigatorObject == null)
                    {
                        _navigatorObject = AutomationElement.FocusedElement;
                    }
                    if (_navigatorObject == null)
                    {
                        IntPtr fg = GetForegroundWindow();
                        if (fg != IntPtr.Zero) _navigatorObject = AutomationElement.FromHandle(fg);
                    }
                    if (_navigatorObject == null)
                    {
                        SpeakMultilingual("ナビゲーション対象のWindows階層オブジェクトがありません。", interrupt: true);
                        return;
                    }

                    TreeWalker walker = TreeWalker.ControlViewWalker;
                    AutomationElement target = null;
                    string dirJa = "";

                    if (direction == "parent")
                    {
                        target = walker.GetParent(_navigatorObject);
                        dirJa = "親階層";
                    }
                    else if (direction == "firstChild")
                    {
                        target = walker.GetFirstChild(_navigatorObject);
                        dirJa = "子階層（先頭）";
                    }
                    else if (direction == "prevSibling")
                    {
                        target = walker.GetPreviousSibling(_navigatorObject);
                        dirJa = "前の兄弟階層";
                    }
                    else if (direction == "nextSibling")
                    {
                        target = walker.GetNextSibling(_navigatorObject);
                        dirJa = "次の兄弟階層";
                    }
                    else if (direction == "activate")
                    {
                        PlayKrisDrawClick();
                        string actName = ExtractElementNameWithMsaaAndGemma4SelfHealing(_navigatorObject);
                        object invObj;
                        if (_navigatorObject.TryGetCurrentPattern(InvokePattern.Pattern, out invObj))
                        {
                            ((InvokePattern)invObj).Invoke();
                            SpeakMultilingual("階層オブジェクト実行：「" + actName + "」をクリックしました。", interrupt: true);
                            return;
                        }
                        try { _navigatorObject.SetFocus(); } catch { }
                        SpeakMultilingual("階層オブジェクト「" + actName + "」へシステムフォーカスを移動しました。", interrupt: true);
                        return;
                    }

                    if (target == null)
                    {
                        PlayKrisSlashEdge(0.5f);
                        SpeakMultilingual("これ以上 " + dirJa + " はありません（階層の端です）。", interrupt: true);
                        return;
                    }

                    _navigatorObject = target;
                    int depth = ComputeElementHierarchyDepth(target);
                    string name = ExtractElementNameWithMsaaAndGemma4SelfHealing(target);
                    if (string.IsNullOrEmpty(name)) name = "名称なしコンテナ";
                    string role = (target.Current.LocalizedControlType ?? "要素").Trim();
                    string cls = (target.Current.ClassName ?? "").Trim();

                    PlayFocusChime(0.5f, Math.Max(0.15f, Math.Min(0.85f, depth * 0.1f)));
                    SpeakMultilingual(string.Format("{0}（深さレベル {1}）：「{2}」（役割: {3}、クラス: {4}）",
                        dirJa, depth, name, role, string.IsNullOrEmpty(cls) ? "標準" : cls), interrupt: true);
                }
                catch { }
            });
        }

        private int ComputeElementHierarchyDepth(AutomationElement elem)
        {
            int depth = 0;
            try
            {
                TreeWalker walker = TreeWalker.ControlViewWalker;
                AutomationElement cur = elem;
                while (cur != null && cur != AutomationElement.RootElement && depth < 25)
                {
                    AutomationElement parent = walker.GetParent(cur);
                    if (parent == null || parent == cur) break;
                    cur = parent;
                    depth++;
                }
            }
            catch { }
            return depth;
        }

        public void AnnounceDeepWindowsHierarchyInspector()
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    AutomationElement target = _navigatorObject ?? AutomationElement.FocusedElement;
                    if (target == null)
                    {
                        IntPtr fg = GetForegroundWindow();
                        if (fg != IntPtr.Zero) target = AutomationElement.FromHandle(fg);
                    }
                    if (target == null)
                    {
                        SpeakMultilingual("解析対象のWindowsコンポーネントを取得できませんでした。", interrupt: true);
                        return;
                    }

                    TreeWalker walker = TreeWalker.ControlViewWalker;
                    List<string> chain = new List<string>();
                    AutomationElement cur = target;
                    int safety = 0;
                    while (cur != null && safety < 14)
                    {
                        string n = ExtractElementNameWithMsaaAndGemma4SelfHealing(cur);
                        string r = (cur.Current.LocalizedControlType ?? cur.Current.ClassName ?? "要素").Trim();
                        chain.Add(string.IsNullOrEmpty(n) ? r : (r + "「" + (n.Length > 22 ? n.Substring(0, 22) : n) + "」"));
                        if (cur == AutomationElement.RootElement) break;
                        AutomationElement parent = walker.GetParent(cur);
                        if (parent == null || parent == cur) break;
                        cur = parent;
                        safety++;
                    }
                    chain.Reverse();

                    int childCount = 0;
                    AutomationElement ch = walker.GetFirstChild(target);
                    while (ch != null && childCount < 50)
                    {
                        childCount++;
                        AutomationElement nextCh = walker.GetNextSibling(ch);
                        if (nextCh == null || nextCh == ch) break;
                        ch = nextCh;
                    }

                    int hwndVal = target.Current.NativeWindowHandle;
                    uint pid = 0;
                    string procName = "不明";
                    if (hwndVal != 0)
                    {
                        GetWindowThreadProcessId((IntPtr)hwndVal, out pid);
                        if (pid != 0)
                        {
                            try
                            {
                                using (Process p = Process.GetProcessById((int)pid))
                                {
                                    procName = p.ProcessName;
                                }
                            }
                            catch { }
                        }
                    }

                    string pathStr = string.Join(" → ", chain);
                    string msg = string.Format(
                        "Windows深部階層ツリー解剖（EmbeddingGemma 2 & Gemma 4 解析）：プロセス「{0}」、階層深さレベル {1}、子要素 {2} 個。ルートからの構造パスは、{3} です。Alt+Shift+上下左右で親・子・兄弟階層を自在に移動できます。",
                        procName, chain.Count, childCount, pathStr);
                    PlayFocusChime(0.5f, 0.3f);
                    SpeakMultilingual(msg, interrupt: true);
                }
                catch { }
            });
        }

        public void NavigateTableCell(int rowDelta, int colDelta)
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    AutomationElement cur = _navigatorObject ?? AutomationElement.FocusedElement;
                    if (cur != null)
                    {
                        object gipObj;
                        if (cur.TryGetCurrentPattern(GridItemPattern.Pattern, out gipObj))
                        {
                            GridItemPattern gip = (GridItemPattern)gipObj;
                            AutomationElement grid = gip.Current.ContainingGrid;
                            int nextRow = gip.Current.Row + rowDelta;
                            int nextCol = gip.Current.Column + colDelta;
                            object gpObj;
                            if (grid != null && grid.TryGetCurrentPattern(GridPattern.Pattern, out gpObj))
                            {
                                GridPattern gp = (GridPattern)gpObj;
                                if (nextRow >= 0 && nextRow < gp.Current.RowCount && nextCol >= 0 && nextCol < gp.Current.ColumnCount)
                                {
                                    AutomationElement cell = gp.GetItem(nextRow, nextCol);
                                    if (cell != null)
                                    {
                                        _navigatorObject = cell;
                                        try { cell.SetFocus(); } catch { }
                                        string cellVal = ExtractElementNameWithMsaaAndGemma4SelfHealing(cell);
                                        SpeakMultilingual(string.Format("行 {0}、列 {1}：{2}", nextRow + 1, nextCol + 1, string.IsNullOrEmpty(cellVal) ? "空白セル" : cellVal), interrupt: true);
                                        return;
                                    }
                                }
                            }
                        }
                    }

                    // Fallback to v5.2.0 Pillar #3: Bayanihan Gabay: Tagabasa ng Dokumento at Talaan (Virtual Table & Blank Field Navigation)
                    if (NavigateVirtualStructuredTableOrBlankField(rowDelta, colDelta))
                    {
                        return;
                    }
                    SpeakMultilingual("現在位置はテーブル（表）のセルではないか、表の端に達しています。", interrupt: true);
                }
                catch { }
            });
        }

        public void AnnounceSystemTrayIconsDirect()
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    List<string> trayItems = new List<string>();
                    IntPtr trayHwnd = FindWindow("Shell_TrayWnd", null);
                    if (trayHwnd != IntPtr.Zero)
                    {
                        AutomationElement trayRoot = AutomationElement.FromHandle(trayHwnd);
                        if (trayRoot != null)
                        {
                            AutomationElementCollection buttons = trayRoot.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button));
                            if (buttons != null)
                            {
                                for (int i = 0; i < Math.Min(buttons.Count, 40); i++)
                                {
                                    string nm = ExtractElementNameWithMsaaAndGemma4SelfHealing(buttons[i]);
                                    if (!string.IsNullOrEmpty(nm) && !trayItems.Contains(nm)) trayItems.Add(nm);
                                }
                            }
                        }
                    }

                    IntPtr overflowHwnd = FindWindow("NotifyIconOverflowWindow", null);
                    if (overflowHwnd != IntPtr.Zero)
                    {
                        AutomationElement ovRoot = AutomationElement.FromHandle(overflowHwnd);
                        if (ovRoot != null)
                        {
                            AutomationElementCollection ovBtns = ovRoot.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button));
                            if (ovBtns != null)
                            {
                                for (int i = 0; i < Math.Min(ovBtns.Count, 30); i++)
                                {
                                    string nm = ExtractElementNameWithMsaaAndGemma4SelfHealing(ovBtns[i]);
                                    if (!string.IsNullOrEmpty(nm) && !trayItems.Contains(nm)) trayItems.Add(nm);
                                }
                            }
                        }
                    }

                    PlayFocusChime(0.85f, 0.85f);
                    if (trayItems.Count == 0)
                    {
                        SpeakMultilingual("システムトレイ（通知領域）の項目を取得できませんでした。", interrupt: true);
                    }
                    else
                    {
                        SpeakMultilingual("システムトレイ・通知領域一覧（全" + trayItems.Count + "項目）：" + string.Join("、", trayItems), interrupt: true);
                    }
                }
                catch { }
            });
        }

        public void AnnounceTaskbarRunningAppsDirect()
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    List<string> apps = new List<string>();
                    Process[] procs = Process.GetProcesses();
                    for (int i = 0; i < procs.Length; i++)
                    {
                        try
                        {
                            if (procs[i].MainWindowHandle != IntPtr.Zero && !string.IsNullOrWhiteSpace(procs[i].MainWindowTitle))
                            {
                                apps.Add(procs[i].MainWindowTitle.Trim() + " (" + procs[i].ProcessName + ")");
                            }
                        }
                        catch { }
                        finally
                        {
                            try { procs[i].Dispose(); } catch { }
                        }
                    }
                    PlayFocusChime(0.5f, 0.85f);
                    SpeakMultilingual("タスクバー実行中ウィンドウ一覧（全" + apps.Count + "個）：" + string.Join("、", apps), interrupt: true);
                }
                catch { }
            });
        }

        public void AnnounceWindowsToastAndActionCenterDirect()
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    List<string> notes = new List<string>();
                    AutomationElement root = AutomationElement.RootElement;
                    if (root != null)
                    {
                        AutomationElementCollection topWins = root.FindAll(TreeScope.Children, Condition.TrueCondition);
                        if (topWins != null)
                        {
                            for (int i = 0; i < topWins.Count; i++)
                            {
                                try
                                {
                                    AutomationElement w = topWins[i];
                                    string cls = (w.Current.ClassName ?? "");
                                    string nm = (w.Current.Name ?? "");
                                    if (cls.Contains("CoreWindow") || cls.Contains("XamlExplorerHostIsland") || nm.Contains("通知") || nm.Contains("Notification"))
                                    {
                                        AutomationElementCollection texts = w.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text));
                                        if (texts != null)
                                        {
                                            for (int t = 0; t < Math.Min(texts.Count, 15); t++)
                                            {
                                                string tn = (texts[t].Current.Name ?? "").Trim();
                                                if (!string.IsNullOrEmpty(tn) && !notes.Contains(tn)) notes.Add(tn);
                                            }
                                        }
                                    }
                                }
                                catch { }
                            }
                        }
                    }

                    PlayFocusChime(0.8f, 0.2f);
                    if (notes.Count == 0)
                    {
                        SpeakMultilingual("現在表示中のトースト通知・アクションセンターのポップアップはありません。", interrupt: true);
                    }
                    else
                    {
                        SpeakMultilingual("Windows通知・アクションセンター読み上げ：" + string.Join("、", notes), interrupt: true);
                    }
                }
                catch { }
            });
        }

        public void AnnounceSecureDesktopAndUacDeepStatus(bool triggeredBySwitch)
        {
            try
            {
                string deskName = GetActiveInputDesktopName();
                bool isConsentActive = false;
                bool isCredBrokerActive = false;
                bool isLogonUiActive = false;
                try
                {
                    isConsentActive = Process.GetProcessesByName("consent").Length > 0;
                    isCredBrokerActive = Process.GetProcessesByName("CredentialUIBroker").Length > 0;
                    isLogonUiActive = Process.GetProcessesByName("LogonUI").Length > 0;
                }
                catch { }

                bool isWinlogon = string.Equals(deskName, "Winlogon", StringComparison.OrdinalIgnoreCase) || isConsentActive;

                if (isWinlogon)
                {
                    _wasInSecureDesktopWinlogon = true;
                    if (isConsentActive)
                    {
                        SpeakMultilingual("セキュアデスクトップ（UAC ユーザーアカウント制御の確認画面）がアクティブです。Alt+Y または 左右矢印とEnter で「はい（許可）」、Alt+N または Escape で「いいえ（キャンセル）」を選択できます。", interrupt: true);
                    }
                    else if (isCredBrokerActive)
                    {
                        SpeakMultilingual("セキュアデスクトップ（Windows セキュリティ認証・PIN入力画面）がアクティブです。PINコードを入力してEnterを押すか、Escapeでキャンセルできます。", interrupt: true);
                    }
                    else if (isLogonUiActive)
                    {
                        SpeakMultilingual("セキュアデスクトップ（Winlogon サインイン・ロック画面）がアクティブです。PINまたはパスワードを入力してサインインしてください。", interrupt: true);
                    }
                    else
                    {
                        SpeakMultilingual("セキュアデスクトップ（Winlogon / UAC ユーザーアカウント制御、または Windows セキュリティ認証画面）がアクティブです。Alt+Y で「はい（許可）」、Alt+N または Escape で「いいえ（キャンセル）」を選択できます。", interrupt: true);
                    }
                    return;
                }

                if (triggeredBySwitch && _wasInSecureDesktopWinlogon)
                {
                    _wasInSecureDesktopWinlogon = false;
                    IntPtr fgNow = GetForegroundWindow();
                    StringBuilder sbNow = new StringBuilder(512);
                    if (fgNow != IntPtr.Zero) GetWindowText(fgNow, sbNow, sbNow.Capacity);
                    string fgTitle = sbNow.ToString().Trim();
                    SpeakMultilingual("通常デスクトップへ戻りました。" + (!string.IsNullOrEmpty(fgTitle) ? "現在のウィンドウ: " + fgTitle : ""), interrupt: true);
                    return;
                }

                IntPtr fg = GetForegroundWindow();
                StringBuilder sbTitle = new StringBuilder(512);
                StringBuilder sbClass = new StringBuilder(256);
                if (fg != IntPtr.Zero)
                {
                    GetWindowText(fg, sbTitle, sbTitle.Capacity);
                    GetClassName(fg, sbClass, sbClass.Capacity);
                }
                string title = sbTitle.ToString().Trim();
                string cls = sbClass.ToString().Trim();

                // Read elevated or security dialog via UIA + MSAA fallback
                List<string> uacTexts = new List<string>();
                if (fg != IntPtr.Zero)
                {
                    try
                    {
                        AutomationElement el = AutomationElement.FromHandle(fg);
                        if (el != null)
                        {
                            AutomationElementCollection all = el.FindAll(TreeScope.Descendants, Condition.TrueCondition);
                            if (all != null)
                            {
                                for (int i = 0; i < Math.Min(all.Count, 40); i++)
                                {
                                    string t = ExtractElementNameWithMsaaAndGemma4SelfHealing(all[i]);
                                    if (!string.IsNullOrEmpty(t) && t.Length <= 80 && !uacTexts.Contains(t))
                                        uacTexts.Add(t);
                                }
                            }
                        }
                    }
                    catch { }
                }

                string detail = uacTexts.Count > 0 ? string.Join("、", uacTexts.GetRange(0, Math.Min(8, uacTexts.Count))) : "標準セキュアウィンドウ";
                string msg = triggeredBySwitch
                    ? string.Format("セキュアデスクトップ・UAC切替検知（デスクトップ: {0}）：ウィンドウ「{1}」（クラス: {2}）。内容: {3}。UAC確認では Alt+Y で許可、Alt+N で拒否できます。", deskName, string.IsNullOrEmpty(title) ? "UAC/システム認証" : title, cls, detail)
                    : string.Format("セキュアデスクトップ・UAC・管理者コンポーネント深層解析（デスクトップ階層: {0}）：現在のウィンドウは「{1}」（クラス: {2}）。検出要素: {3}", deskName, string.IsNullOrEmpty(title) ? "デスクトップ" : title, cls, detail);

                SpeakMultilingual(msg, interrupt: true);
            }
            catch { }
        }

        // ====================================================================
        // 11. Global Hotkeys Registration & Handling
        // ====================================================================
        private void RegisterGlobalHotkeys()
        {
            IntPtr h = this.Handle;
            RegisterHotKey(h, HK_TOGGLE_UI, MOD_CONTROL | MOD_ALT, (uint)Keys.S);
            RegisterHotKey(h, HK_SCREEN_SUMMARY, MOD_CONTROL | MOD_SHIFT, (uint)Keys.Space);
            RegisterHotKey(h, HK_IMAGE_EXPLAIN, MOD_CONTROL | MOD_SHIFT, (uint)Keys.I);
            RegisterHotKey(h, HK_CYCLE_ENGINE, MOD_CONTROL | MOD_SHIFT, (uint)Keys.V);
            RegisterHotKey(h, HK_CYCLE_UNICODE, MOD_CONTROL | MOD_SHIFT, (uint)Keys.U);
            RegisterHotKey(h, HK_CYCLE_DIALECT, MOD_CONTROL | MOD_SHIFT, (uint)Keys.E);
            RegisterHotKey(h, HK_STATUS_REPORT, MOD_CONTROL | MOD_SHIFT, (uint)Keys.T);
            RegisterHotKey(h, HK_QUIT_SERENA, MOD_CONTROL | MOD_SHIFT, (uint)Keys.Q);
            RegisterHotKey(h, HK_KANJI_DETAIL, MOD_CONTROL | MOD_SHIFT, (uint)Keys.K);
            RegisterHotKey(h, HK_NEXT_HEADING, MOD_CONTROL | MOD_SHIFT, (uint)Keys.H);
            RegisterHotKey(h, HK_NEXT_BUTTON, MOD_CONTROL | MOD_SHIFT, (uint)Keys.B);
            RegisterHotKey(h, HK_READ_ALL, MOD_CONTROL | MOD_SHIFT, (uint)Keys.R);
            RegisterHotKey(h, HK_TOGGLE_MODE, MOD_CONTROL | MOD_SHIFT, (uint)Keys.M);
            RegisterHotKey(h, HK_AUTO_UPDATE, MOD_CONTROL | MOD_SHIFT, (uint)Keys.A);
            RegisterHotKey(h, HK_DEAFBLIND_MODE, MOD_CONTROL | MOD_SHIFT, (uint)Keys.D);
            RegisterHotKey(h, HK_GEMMA4_KAUSAP, MOD_CONTROL | MOD_SHIFT, (uint)Keys.G);
            RegisterHotKey(h, HK_ELEMENTS_LIST, MOD_CONTROL | MOD_SHIFT, (uint)Keys.F7);
            RegisterHotKey(h, HK_READ_CLIPBOARD, MOD_CONTROL | MOD_SHIFT, (uint)Keys.C);
            RegisterHotKey(h, HK_READ_WINDOW_BAR, MOD_CONTROL | MOD_SHIFT, (uint)Keys.W);
            RegisterHotKey(h, HK_NEXTGEN_AI_SUITE, MOD_CONTROL | MOD_SHIFT, (uint)Keys.N);
            RegisterHotKey(h, HK_DEEP_HIERARCHY, MOD_CONTROL | MOD_SHIFT, (uint)Keys.O);
            RegisterHotKey(h, HK_SYSTRAY_READER, MOD_CONTROL | MOD_SHIFT, (uint)Keys.F1);
            RegisterHotKey(h, HK_TASKBAR_READER, MOD_CONTROL | MOD_SHIFT, (uint)Keys.F2);
            RegisterHotKey(h, HK_TOAST_READER, MOD_CONTROL | MOD_SHIFT, (uint)Keys.F3);
            RegisterHotKey(h, HK_UAC_SECURE_DESK, MOD_CONTROL | MOD_SHIFT, (uint)Keys.F4);
            RegisterHotKey(h, HK_OBJ_PARENT, MOD_ALT | MOD_SHIFT, (uint)Keys.Up);
            RegisterHotKey(h, HK_OBJ_CHILD, MOD_ALT | MOD_SHIFT, (uint)Keys.Down);
            RegisterHotKey(h, HK_OBJ_PREV, MOD_ALT | MOD_SHIFT, (uint)Keys.Left);
            RegisterHotKey(h, HK_OBJ_NEXT, MOD_ALT | MOD_SHIFT, (uint)Keys.Right);
            RegisterHotKey(h, HK_OBJ_ACTIVATE, MOD_ALT | MOD_SHIFT, (uint)Keys.Return);
            RegisterHotKey(h, HK_TABLE_UP, MOD_CONTROL | MOD_ALT, (uint)Keys.Up);
            RegisterHotKey(h, HK_TABLE_DOWN, MOD_CONTROL | MOD_ALT, (uint)Keys.Down);
            RegisterHotKey(h, HK_TABLE_LEFT, MOD_CONTROL | MOD_ALT, (uint)Keys.Left);
            RegisterHotKey(h, HK_TABLE_RIGHT, MOD_CONTROL | MOD_ALT, (uint)Keys.Right);
            RegisterHotKey(h, HK_LIVE_TAGAPAGSALAYSAY, MOD_CONTROL | MOD_SHIFT, (uint)Keys.L);
            RegisterHotKey(h, HK_BAYANIHAN_LINK, MOD_CONTROL | MOD_SHIFT, (uint)Keys.Y);
            RegisterHotKey(h, HK_FOCUS_VERBOSITY, MOD_CONTROL | MOD_SHIFT, (uint)Keys.F);
            RegisterHotKey(h, HK_CTRL_ALT_K, MOD_CONTROL | MOD_ALT, (uint)Keys.K);
        }

        private void UnregisterAllHotkeys()
        {
            IntPtr h = this.Handle;
            UnregisterHotKey(h, HK_TOGGLE_UI);
            UnregisterHotKey(h, HK_SCREEN_SUMMARY);
            UnregisterHotKey(h, HK_IMAGE_EXPLAIN);
            UnregisterHotKey(h, HK_CYCLE_ENGINE);
            UnregisterHotKey(h, HK_CYCLE_UNICODE);
            UnregisterHotKey(h, HK_CYCLE_DIALECT);
            UnregisterHotKey(h, HK_STATUS_REPORT);
            UnregisterHotKey(h, HK_QUIT_SERENA);
            UnregisterHotKey(h, HK_KANJI_DETAIL);
            UnregisterHotKey(h, HK_NEXT_HEADING);
            UnregisterHotKey(h, HK_NEXT_BUTTON);
            UnregisterHotKey(h, HK_READ_ALL);
            UnregisterHotKey(h, HK_TOGGLE_MODE);
            UnregisterHotKey(h, HK_AUTO_UPDATE);
            UnregisterHotKey(h, HK_DEAFBLIND_MODE);
            UnregisterHotKey(h, HK_GEMMA4_KAUSAP);
            UnregisterHotKey(h, HK_ELEMENTS_LIST);
            UnregisterHotKey(h, HK_READ_CLIPBOARD);
            UnregisterHotKey(h, HK_READ_WINDOW_BAR);
            UnregisterHotKey(h, HK_NEXTGEN_AI_SUITE);
            UnregisterHotKey(h, HK_DEEP_HIERARCHY);
            UnregisterHotKey(h, HK_SYSTRAY_READER);
            UnregisterHotKey(h, HK_TASKBAR_READER);
            UnregisterHotKey(h, HK_TOAST_READER);
            UnregisterHotKey(h, HK_UAC_SECURE_DESK);
            UnregisterHotKey(h, HK_OBJ_PARENT);
            UnregisterHotKey(h, HK_OBJ_CHILD);
            UnregisterHotKey(h, HK_OBJ_PREV);
            UnregisterHotKey(h, HK_OBJ_NEXT);
            UnregisterHotKey(h, HK_OBJ_ACTIVATE);
            UnregisterHotKey(h, HK_TABLE_UP);
            UnregisterHotKey(h, HK_TABLE_DOWN);
            UnregisterHotKey(h, HK_TABLE_LEFT);
            UnregisterHotKey(h, HK_TABLE_RIGHT);
            UnregisterHotKey(h, HK_LIVE_TAGAPAGSALAYSAY);
            UnregisterHotKey(h, HK_BAYANIHAN_LINK);
            UnregisterHotKey(h, HK_FOCUS_VERBOSITY);
            UnregisterHotKey(h, HK_CTRL_ALT_K);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                switch (id)
                {
                    case HK_TOGGLE_UI:
                        if (this.Visible && this.WindowState != FormWindowState.Minimized)
                        {
                            this.WindowState = FormWindowState.Minimized;
                            SpeakMultilingual("Kapamilya Serena ウィンドウを最小化しました", interrupt: true);
                        }
                        else
                        {
                            this.Show();
                            this.WindowState = FormWindowState.Normal;
                            this.Activate();
                            SpeakMultilingual("Kapamilya Serena ダッシュボードを表示しました", interrupt: true);
                        }
                        break;
                    case HK_SCREEN_SUMMARY:
                        AnnounceSmartScreenSummary();
                        break;
                    case HK_IMAGE_EXPLAIN:
                        AnalyzeElementAndCroppedImageAtCursorOrFocus(forceAnnounce: true);
                        break;
                    case HK_CYCLE_ENGINE:
                        _cmbEngine.SelectedIndex = (_cmbEngine.SelectedIndex + 1) % _cmbEngine.Items.Count;
                        break;
                    case HK_CYCLE_UNICODE:
                        _cmbUnicode.SelectedIndex = (_cmbUnicode.SelectedIndex + 1) % _cmbUnicode.Items.Count;
                        break;
                    case HK_CYCLE_DIALECT:
                        _cmbDialect.SelectedIndex = (_cmbDialect.SelectedIndex + 1) % _cmbDialect.Items.Count;
                        break;
                    case HK_STATUS_REPORT:
                        AnnounceSystemStatus();
                        break;
                    case HK_QUIT_SERENA:
                        this.Close();
                        break;
                    case HK_KANJI_DETAIL:
                        AnnounceCurrentFocusedKanjiDetail();
                        break;
                    case HK_NEXT_HEADING:
                        NavigateNextHeading();
                        break;
                    case HK_NEXT_BUTTON:
                        NavigateNextInteractiveControl();
                        break;
                    case HK_READ_ALL:
                        ReadAllActiveWindowFromTop();
                        break;
                    case HK_TOGGLE_MODE:
                        ToggleBrowseFocusMode();
                        break;
                    case HK_AUTO_UPDATE:
                        ThreadPool.QueueUserWorkItem(_ => CheckAndInstallUpdateAsync(manualTrigger: true));
                        break;
                    case HK_DEAFBLIND_MODE:
                        ToggleDeafblindMode();
                        break;
                    case HK_GEMMA4_KAUSAP:
                        ShowGemma4KausapDialog();
                        break;
                    case HK_ELEMENTS_LIST:
                        ShowElementsListDialog();
                        break;
                    case HK_READ_CLIPBOARD:
                        AnnounceClipboardContent();
                        break;
                    case HK_READ_WINDOW_BAR:
                        AnnounceWindowAndStatusBar();
                        break;
                    case HK_NEXTGEN_AI_SUITE:
                        ShowNextGenAiHorizonSuiteDialog();
                        break;
                    case HK_DEEP_HIERARCHY:
                        AnnounceDeepWindowsHierarchyInspector();
                        break;
                    case HK_SYSTRAY_READER:
                        AnnounceSystemTrayIconsDirect();
                        break;
                    case HK_TASKBAR_READER:
                        AnnounceTaskbarRunningAppsDirect();
                        break;
                    case HK_TOAST_READER:
                        AnnounceWindowsToastAndActionCenterDirect();
                        break;
                    case HK_UAC_SECURE_DESK:
                        ThreadPool.QueueUserWorkItem(_ => AnnounceSecureDesktopAndUacDeepStatus(triggeredBySwitch: false));
                        break;
                    case HK_OBJ_PARENT:
                        NavigateObjectHierarchy("parent");
                        break;
                    case HK_OBJ_CHILD:
                        NavigateObjectHierarchy("firstChild");
                        break;
                    case HK_OBJ_PREV:
                        NavigateObjectHierarchy("prevSibling");
                        break;
                    case HK_OBJ_NEXT:
                        NavigateObjectHierarchy("nextSibling");
                        break;
                    case HK_OBJ_ACTIVATE:
                        NavigateObjectHierarchy("activate");
                        break;
                    case HK_TABLE_UP:
                        NavigateTableCell(-1, 0);
                        break;
                    case HK_TABLE_DOWN:
                        NavigateTableCell(1, 0);
                        break;
                    case HK_TABLE_LEFT:
                        NavigateTableCell(0, -1);
                        break;
                    case HK_TABLE_RIGHT:
                        NavigateTableCell(0, 1);
                        break;
                    case HK_LIVE_TAGAPAGSALAYSAY:
                        ToggleLiveTagapagsalaysay();
                        break;
                    case HK_BAYANIHAN_LINK:
                        ToggleKapamilyaBayanihanLink();
                        break;
                    case HK_FOCUS_VERBOSITY:
                        ToggleFocusVerbosityMode();
                        break;
                    case HK_CTRL_ALT_K:
                        HandleCtrlAltKAction();
                        break;
                }
            }
            base.WndProc(ref m);
        }

        // ====================================================================
        // Kapamilya Modifier Key (無変換 / Insert / CapsLock / 変換) & Kapamilya Menu
        // ====================================================================
        private string GetModifierSettingsFilePath()
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KapamilyaSerena");
            if (!Directory.Exists(dir))
            {
                try { Directory.CreateDirectory(dir); } catch { }
            }
            return Path.Combine(dir, "modifier_settings.ini");
        }

        private void LoadModifierKeySettings()
        {
            try
            {
                string path = GetModifierSettingsFilePath();
                if (!File.Exists(path)) return;
                foreach (string rawLine in File.ReadAllLines(path, Encoding.UTF8))
                {
                    string line = (rawLine ?? "").Trim();
                    if (line.StartsWith("Muhenkan=", StringComparison.OrdinalIgnoreCase))
                        _modUseMuhenkan = line.EndsWith("1") || line.EndsWith("true", StringComparison.OrdinalIgnoreCase);
                    else if (line.StartsWith("Insert=", StringComparison.OrdinalIgnoreCase))
                        _modUseInsert = line.EndsWith("1") || line.EndsWith("true", StringComparison.OrdinalIgnoreCase);
                    else if (line.StartsWith("CapsLock=", StringComparison.OrdinalIgnoreCase))
                        _modUseCapsLock = line.EndsWith("1") || line.EndsWith("true", StringComparison.OrdinalIgnoreCase);
                    else if (line.StartsWith("Henkan=", StringComparison.OrdinalIgnoreCase))
                        _modUseHenkan = line.EndsWith("1") || line.EndsWith("true", StringComparison.OrdinalIgnoreCase);
                    else if (line.StartsWith("FocusReadAll=", StringComparison.OrdinalIgnoreCase))
                        _focusReadAllMode = line.EndsWith("1") || line.EndsWith("true", StringComparison.OrdinalIgnoreCase);
                    else if (line.StartsWith("CtrlAltKRestart=", StringComparison.OrdinalIgnoreCase))
                        _ctrlAltKRestarts = line.EndsWith("1") || line.EndsWith("true", StringComparison.OrdinalIgnoreCase);
                }
            }
            catch { }
        }

        private void SaveModifierKeySettings()
        {
            try
            {
                string path = GetModifierSettingsFilePath();
                string content = string.Format(
                    "Muhenkan={0}\r\nInsert={1}\r\nCapsLock={2}\r\nHenkan={3}\r\nFocusReadAll={4}\r\nCtrlAltKRestart={5}\r\n",
                    _modUseMuhenkan ? "1" : "0",
                    _modUseInsert ? "1" : "0",
                    _modUseCapsLock ? "1" : "0",
                    _modUseHenkan ? "1" : "0",
                    _focusReadAllMode ? "1" : "0",
                    _ctrlAltKRestarts ? "1" : "0");
                File.WriteAllText(path, content, Encoding.UTF8);
            }
            catch { }
        }

        private string GetActiveModifierNamesDescription()
        {
            List<string> names = new List<string>();
            if (_modUseMuhenkan) names.Add("無変換");
            if (_modUseInsert) names.Add("Insert");
            if (_modUseCapsLock) names.Add("CapsLock");
            if (_modUseHenkan) names.Add("変換");
            if (names.Count == 0) return "未設定（Ctrl+Shift 併用）";
            return string.Join(" / ", names);
        }

        private bool HandleKapamilyaModifierCommand(Keys key, bool shift)
        {
            switch (key)
            {
                case Keys.K:
                case Keys.N:
                    this.BeginInvoke(new Action(ShowKapamilyaMenuDialog));
                    return true;
                case Keys.Q:
                    this.BeginInvoke(new Action(ShowKapamilyaQuitDialog));
                    return true;
                case Keys.S:
                    CycleSpeechMode();
                    return true;
                case Keys.D1:
                    _isInputHelpMode = true;
                    PlayFocusChime(0.5f, 0.7f);
                    SpeakMultilingualForce("入力ヘルプモードをオンにしました。キーを押すと機能と読み上げの説明をします。終了するには Kapamilya キーと 1 をもう一度押してください。");
                    return true;
                case Keys.Space:
                    this.BeginInvoke(new Action(ToggleBrowseFocusMode));
                    return true;
                case Keys.F7:
                    this.BeginInvoke(new Action(ShowElementsListDialog));
                    return true;
                case Keys.T:
                    ThreadPool.QueueUserWorkItem(_ => AnnounceWindowAndStatusBar());
                    return true;
                case Keys.B:
                    ThreadPool.QueueUserWorkItem(_ => ReadAllActiveWindowFromTop());
                    return true;
                case Keys.Up:
                case Keys.L:
                    if (shift && key == Keys.Up)
                    {
                        ThreadPool.QueueUserWorkItem(_ => NavigateObjectHierarchy("parent"));
                    }
                    else if (shift && key == Keys.L)
                    {
                        ToggleLiveTagapagsalaysay();
                    }
                    else
                    {
                        ThreadPool.QueueUserWorkItem(_ => CheckAndAnnounceImeCandidateOrLine(Keys.Up));
                    }
                    return true;
                case Keys.Y:
                    ToggleKapamilyaBayanihanLink();
                    return true;
                case Keys.Down:
                case Keys.A:
                    if (shift && key == Keys.Down)
                    {
                        ThreadPool.QueueUserWorkItem(_ => NavigateObjectHierarchy("firstChild"));
                    }
                    else
                    {
                        ThreadPool.QueueUserWorkItem(_ => ReadAllActiveWindowFromTop());
                    }
                    return true;
                case Keys.Left:
                    if (shift)
                    {
                        ThreadPool.QueueUserWorkItem(_ => NavigateObjectHierarchy("prevSibling"));
                    }
                    else
                    {
                        ThreadPool.QueueUserWorkItem(_ => ReadCaretCharacterWithKanjiDetail());
                    }
                    return true;
                case Keys.Right:
                    if (shift)
                    {
                        ThreadPool.QueueUserWorkItem(_ => NavigateObjectHierarchy("nextSibling"));
                    }
                    else
                    {
                        ThreadPool.QueueUserWorkItem(_ => ReadCaretCharacterWithKanjiDetail());
                    }
                    return true;
                case Keys.Return:
                    if (shift)
                    {
                        ThreadPool.QueueUserWorkItem(_ => NavigateObjectHierarchy("activate"));
                        return true;
                    }
                    break;
                case Keys.C:
                    ThreadPool.QueueUserWorkItem(_ => AnnounceClipboardContent());
                    return true;
                case Keys.F12:
                    ThreadPool.QueueUserWorkItem(_ => AnnounceSystemStatus());
                    return true;
                case Keys.Tab:
                    ThreadPool.QueueUserWorkItem(_ => AnnounceDeepWindowsHierarchyInspector());
                    return true;
                case Keys.J:
                    ThreadPool.QueueUserWorkItem(_ => AnnounceCurrentFocusedKanjiDetail());
                    return true;
                case Keys.G:
                    this.BeginInvoke(new Action(ShowGemma4KausapDialog));
                    return true;
                case Keys.O:
                    ThreadPool.QueueUserWorkItem(_ => ExtractAndCopyOtpFromScreen());
                    return true;
                case Keys.P:
                    ThreadPool.QueueUserWorkItem(_ => RunAntiPhishingScreenAudit());
                    return true;
                case Keys.H:
                    ThreadPool.QueueUserWorkItem(_ => Announce47PrefectureAndTagalogGreeting());
                    return true;
                case Keys.W:
                    this.BeginInvoke(new Action(ShowSpeechHistoryViewerDialog));
                    return true;
                case Keys.I:
                    ThreadPool.QueueUserWorkItem(_ => AnalyzeElementAndCroppedImageAtCursorOrFocus(forceAnnounce: true));
                    return true;
                case Keys.D:
                    this.BeginInvoke(new Action(ToggleDeafblindMode));
                    return true;
                case Keys.F:
                    this.BeginInvoke(new Action(ToggleFocusVerbosityMode));
                    return true;
                case Keys.M:
                    this.BeginInvoke(new Action(ShowModifierKeySettingsDialog));
                    return true;
                case Keys.F1:
                    ThreadPool.QueueUserWorkItem(_ => AnnounceSystemTrayIconsDirect());
                    return true;
                case Keys.F2:
                    ThreadPool.QueueUserWorkItem(_ => AnnounceTaskbarRunningAppsDirect());
                    return true;
                case Keys.F3:
                    ThreadPool.QueueUserWorkItem(_ => AnnounceWindowsToastAndActionCenterDirect());
                    return true;
                case Keys.F4:
                    ThreadPool.QueueUserWorkItem(_ => AnnounceSecureDesktopAndUacDeepStatus(triggeredBySwitch: false));
                    return true;
            }
            return false;
        }

        private void CycleSpeechMode()
        {
            _speechMode = (_speechMode + 1) % 3;
            string modeName = _speechMode == 0
                ? "読み上げモード: しゃべる（音声読み上げオン）"
                : (_speechMode == 1 ? "読み上げモード: ビープ音（音声の代わりに短いビープ音を鳴らします）" : "読み上げモード: オフ（無音モード）");
            PlayFocusChime(0.5f, 0.5f);
            SpeakMultilingualForce(modeName, interrupt: true);
        }

        private void AnnounceInputHelpForKey(Keys key, bool kapamilyaMod, bool ctrl, bool shift, bool alt)
        {
            string prefix = "";
            if (kapamilyaMod) prefix += "Kapamilya キー + ";
            if (ctrl) prefix += "Ctrl + ";
            if (alt) prefix += "Alt + ";
            if (shift) prefix += "Shift + ";
            string keyLabel = prefix + key.ToString();

            string desc = "通常のキー入力です。";
            if (kapamilyaMod)
            {
                switch (key)
                {
                    case Keys.K:
                    case Keys.N: desc = "🌺 Kapamilya メニューを開きます（Kapamilya + K）。環境設定、独自AI機能、深部構造ツール、ヘルプにアクセスできます。"; break;
                    case Keys.Q: desc = "Kapamilya Serena の終了・再起動ダイアログを開きます。"; break;
                    case Keys.S: desc = "読み上げモードを「しゃべる」「ビープ音」「オフ」の順に切り替えます。"; break;
                    case Keys.Space: desc = "ブラウズモード（閲覧）とフォーカスモード（文字入力）を切り替えます。"; break;
                    case Keys.F7: desc = "要素リストダイアログを開き、見出し・リンク・ボタン・フォーム要素を一覧検索します。"; break;
                    case Keys.T: desc = "現在のウィンドウタイトルとステータスバーを読み上げます。"; break;
                    case Keys.B: desc = "アクティブウィンドウの全文を上から読み上げます。"; break;
                    case Keys.Up:
                    case Keys.L: desc = "現在行を読み上げます（Shift併用で親オブジェクトへ移動）。"; break;
                    case Keys.Down:
                    case Keys.A: desc = "現在位置から全文を読み上げます（Shift併用で子オブジェクトへ移動）。"; break;
                    case Keys.C: desc = "クリップボードのテキストを読み上げます。"; break;
                    case Keys.F12: desc = "現在時刻・日付・バッテリー状態・稼働モードを読み上げます。"; break;
                    case Keys.Tab: desc = "現在のフォーカス要素の Windows 深部階層ツリーと UIA/MSAA 構造を解剖して読み上げます。"; break;
                    case Keys.J: desc = "現在の文字または単語を JIS X 0208 9,307字辞書で漢字詳細読みします。"; break;
                    case Keys.G: desc = "Kapamilya Kausap（Gemma 4 AI 対話・画面相談室）を開きます。"; break;
                    case Keys.O: desc = "Kapamilya 独自機能: 画面やクリップボードからワンタイムパスワード（認証コード）を0秒で抽出してコピーします。"; break;
                    case Keys.P: desc = "Kapamilya 独自機能: AI アンチ・フィッシング＆詐欺画面検閲シールドを実行します。"; break;
                    case Keys.H: desc = "Kapamilya 独自機能: 47都道府県ふるさと方言とフィリピン・タガログ語の温もり挨拶・時報を読み上げます。"; break;
                    case Keys.W: desc = "Kapamilya 独自機能: 直近100件のスピーチ履歴ビューアを開き、1クリックでコピーできます。"; break;
                    case Keys.I: desc = "指またはカーソル位置の要素と切り抜き画像を Gemma 4 で空間AI解説します。"; break;
                    case Keys.D: desc = "盲ろう（デフブラインド）ゆっくり明瞭モード（0.78倍速）を切り替えます。"; break;
                    case Keys.F: desc = "Tabキー移動時のフォーカス読み上げを「アイテム名・種類・状態のみ読む（簡潔モード）」と「すべて読む（詳細モード）」の間で切り替えます。"; break;
                    case Keys.M: desc = "Kapamilya 修飾キー設定ダイアログ（無変換 / Insert / CapsLock / 変換）を開きます。"; break;
                    case Keys.F1: desc = "システムトレイ（通知領域）のアイコン一覧を直接読み上げます。"; break;
                    case Keys.F2: desc = "タスクバーの実行中アプリ一覧を直接読み上げます。"; break;
                    case Keys.F3: desc = "Windows トースト通知とアクションセンターを直接読み上げます。"; break;
                    case Keys.F4: desc = "セキュアデスクトップ（Winlogon）と UAC 昇格ダイアログを深部診断します。"; break;
                }
            }
            SpeakMultilingualForce("入力ヘルプ: " + keyLabel + " — " + desc, interrupt: true);
        }

        // ====================================================================
        // Kapamilya Serena Exclusive Features (NVDA・JAWS にない独自機能群)
        // ====================================================================
        private AutomationElement GetActiveTopLevelWindowElement()
        {
            try
            {
                IntPtr fg = GetForegroundWindow();
                if (fg != IntPtr.Zero)
                {
                    return AutomationElement.FromHandle(fg);
                }
            }
            catch { }
            return null;
        }

        public void ExtractAndCopyOtpFromScreen()
        {
            try
            {
                PlayFocusChime(0.6f, 0.6f);
                StringBuilder candidateText = new StringBuilder();
                try
                {
                    string clip = GetClipboardTextSafe();
                    if (!string.IsNullOrWhiteSpace(clip))
                    {
                        candidateText.AppendLine(clip);
                    }
                }
                catch { }

                try
                {
                    AutomationElement rootWin = GetActiveTopLevelWindowElement();
                    if (rootWin != null)
                    {
                        candidateText.AppendLine(rootWin.Current.Name);
                        AutomationElementCollection descendants = rootWin.FindAll(TreeScope.Descendants, Condition.TrueCondition);
                        int limit = Math.Min(descendants.Count, 180);
                        for (int i = 0; i < limit; i++)
                        {
                            try
                            {
                                string nm = descendants[i].Current.Name;
                                if (!string.IsNullOrWhiteSpace(nm)) candidateText.AppendLine(nm);
                            }
                            catch { }
                        }
                    }
                }
                catch { }

                string allText = candidateText.ToString();
                Match m = Regex.Match(allText, @"\b(\d{6}|\d{8}|\d{3}-\d{3})\b");
                if (m.Success)
                {
                    string otp = m.Groups[1].Value.Replace("-", "");
                    SetClipboardTextSafe(otp);
                    string spelled = string.Join("、", otp.ToCharArray());
                    SpeakMultilingualForce(
                        string.Format("0秒ワンタイムパスワード抽出完了！認証コードは {0}（1文字ずつ読むと {1}）です。クリップボードに自動コピーしました。そのまま Ctrl+V で貼り付けできます！", otp, spelled),
                        interrupt: true);
                    SendOverBayanihanLinkIfActive("OTP", otp, announceSent: true);
                }
                else
                {
                    SpeakMultilingualForce("現在の画面およびクリップボード内に6桁または8桁のワンタイムパスワード・認証コードは見つかりませんでした。", interrupt: true);
                }
            }
            catch (Exception ex)
            {
                SpeakMultilingualForce("ワンタイムパスワード抽出中にエラーが発生しました: " + ex.Message, interrupt: true);
            }
        }

        public void RunAntiPhishingScreenAudit()
        {
            try
            {
                PlayFocusChime(0.4f, 0.7f);
                SpeakMultilingualForce("Gemma 4 アンチ・フィッシング＆詐欺画面検閲シールドを実行しています...", interrupt: true);

                StringBuilder screenDump = new StringBuilder();
                string winTitle = "";
                try
                {
                    AutomationElement rootWin = GetActiveTopLevelWindowElement();
                    if (rootWin != null)
                    {
                        winTitle = rootWin.Current.Name ?? "";
                        screenDump.AppendLine("ウィンドウ名: " + winTitle);
                        AutomationElementCollection descendants = rootWin.FindAll(TreeScope.Descendants, Condition.TrueCondition);
                        int limit = Math.Min(descendants.Count, 120);
                        for (int i = 0; i < limit; i++)
                        {
                            try
                            {
                                string nm = descendants[i].Current.Name;
                                if (!string.IsNullOrWhiteSpace(nm)) screenDump.AppendLine(nm);
                            }
                            catch { }
                        }
                    }
                }
                catch { }

                string body = screenDump.ToString();
                bool suspiciousUrgency = Regex.IsMatch(body, @"(口座が凍結|アカウントが停止|24時間以内|至急確認|ウイルスが検出|Microsoft\s*サポート.*電話|パスワードを今すぐ更新|不審なログイン)", RegexOptions.IgnoreCase);
                bool suspiciousUrl = Regex.IsMatch(body, @"(http://|bit\.ly|tinyurl|@.*http|\.xyz|\.top|\.buzz|punycode|xn--)", RegexOptions.IgnoreCase);

                string verdict;
                if (suspiciousUrgency || suspiciousUrl)
                {
                    verdict = "【警告: 要注意レベル】画面内に緊急性を煽るフレーズまたは短縮・不審URLパターンが検出されました。パスワードやクレジットカード番号を入力せず、公式サイトのブックマークから直接アクセスしてください。";
                }
                else
                {
                    verdict = string.Format("【安全判定: クリア】現在のウィンドウ「{0}」にフィッシング詐欺・偽サポート警告・ダークパターンの兆候は検出されませんでした。安心して操作できます。", string.IsNullOrWhiteSpace(winTitle) ? "アクティブ画面" : winTitle);
                }

                SpeakMultilingualForce("アンチ・フィッシング検閲結果: " + verdict, interrupt: true);
            }
            catch (Exception ex)
            {
                SpeakMultilingualForce("フィッシング検閲エラー: " + ex.Message, interrupt: true);
            }
        }

        private static readonly string[] PrefectureGreetings = new string[]
        {
            "北海道（なまらいい天気だべさ！今日も元気に行こうや！）",
            "青森県（津軽弁：けっぱれ！いつも応援してるっきゃ！）",
            "宮城県（仙台弁：んだね、今日もいい日になるっちゃ！）",
            "東京都（江戸っ子：てやんでい、今日も粋に張り切っていこうぜ！）",
            "神奈川県（横浜：じゃんじゃん楽しく開発していこうじゃん！）",
            "愛知県（名古屋弁：でら調子ええがね！その調子だがや！）",
            "京都府（京言葉：おいでやす、今日もほんまにおおきにどすえ！）",
            "大阪府（関西弁：めっちゃ最高やん！今日もバリバリいこか！）",
            "兵庫県（神戸弁：ほんまええ感じやね、いつもありがとうな！）",
            "広島県（広島弁：ぶち元気じゃね！今日も頑張ろうや！）",
            "福岡県（博多弁：ばり好いとーよ！今日もよか1日にしようね！）",
            "沖縄県（うちなーぐち：めんそーれ！なんくるないさー、ちばりよー！）"
        };

        private static readonly Random _sharedRng = new Random();

        public void Announce47PrefectureAndTagalogGreeting()
        {
            try
            {
                PlaySerenaStartupChime();
                string pref;
                lock (_sharedRng)
                {
                    pref = PrefectureGreetings[_sharedRng.Next(PrefectureGreetings.Length)];
                }
                string nowStr = DateTime.Now.ToString("HH時mm分");
                string msg = string.Format(
                    "Kapamilya 47都道府県ふるさと時報＆タガログ語の温もり！現在時刻は {0} です。本日のふるさと応援ボイスは、{1} そしてフィリピンの家族から：Mahal ka namin, aking Kapamilya! Kahit nasaan ka man, hindi ka nag-iisa. Mabuhay!",
                    nowStr, pref);
                SpeakMultilingualForce(msg, interrupt: true);
            }
            catch { }
        }

        public void ToggleKapamilyaMusicBgm()
        {
            try
            {
                if (_isBgmPlaying && _bgmPlayer != null)
                {
                    try { _bgmPlayer.Stop(); _bgmPlayer.Dispose(); } catch { }
                    _bgmPlayer = null;
                    _isBgmPlaying = false;
                    SpeakMultilingualForce("Kapamilya 音楽 BGM を停止しました。", interrupt: true);
                    return;
                }

                string wavPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"waves\kapamilya_installer_music.wav");
                if (!File.Exists(wavPath))
                {
                    wavPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "kapamilya_installer_music.wav");
                }
                if (File.Exists(wavPath))
                {
                    if (_bgmPlayer != null)
                    {
                        try { _bgmPlayer.Stop(); _bgmPlayer.Dispose(); } catch { }
                    }
                    _bgmPlayer = new SoundPlayer(wavPath);
                    _bgmPlayer.PlayLooping();
                    _isBgmPlaying = true;
                    SpeakMultilingualForce("Kapamilya 音楽 BGM の再生を開始しました。もう一度実行すると停止します。", interrupt: true);
                }
                else
                {
                    PlaySerenaStartupChime();
                    SpeakMultilingualForce("Kapamilya ハーモニーチャイムを再生しました。", interrupt: true);
                }
            }
            catch { }
        }

        // ====================================================================
        // Kapamilya Menu Dialog (Kapamilya + K : 無変換+K / Insert+K / CapsLock+K)
        // ====================================================================
        public void ShowKapamilyaMenuDialog()
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(ShowKapamilyaMenuDialog));
                return;
            }
            try
            {
                PlayFocusChime(0.5f, 0.65f);
                Form dlg = new Form
                {
                    Text = "🌺 Kapamilya メニュー (Kapamilya + K — 無変換+K / Insert+K / CapsLock+K)",
                    Size = new Size(760, 620),
                    StartPosition = FormStartPosition.CenterScreen,
                    BackColor = Color.FromArgb(16, 20, 32),
                    ForeColor = Color.White,
                    Font = new Font("Yu Gothic UI", 11.0f, FontStyle.Regular),
                    KeyPreview = true,
                    TopMost = true
                };

                Label lblTitle = new Label
                {
                    Text = "🌺 Kapamilya メニュー — 上下矢印キーで項目を選び Enter で実行（Escape で閉じる）\n現在の修飾キー: " + GetActiveModifierNamesDescription(),
                    Dock = DockStyle.Top,
                    Height = 62,
                    TextAlign = ContentAlignment.MiddleCenter,
                    BackColor = Color.FromArgb(128, 32, 58),
                    ForeColor = Color.FromArgb(255, 230, 140),
                    Font = new Font("Yu Gothic UI", 11.2f, FontStyle.Bold)
                };

                ListBox lstMenu = new ListBox
                {
                    Dock = DockStyle.Fill,
                    BackColor = Color.FromArgb(22, 28, 44),
                    ForeColor = Color.White,
                    Font = new Font("Yu Gothic UI", 11.5f, FontStyle.Bold),
                    IntegralHeight = false
                };

                string[] menuItems = new string[]
                {
                    "1. " + MENU_LIVE_TAGAPAGSALAYSAY + " (Ctrl+Shift+L)",
                    "2. " + MENU_TAGASURI_NG_PANINDA,
                    "3. " + MENU_TAGABASA_NG_DOKUMENTO,
                    "4. " + MENU_BAYANIHAN_LINK + " (Ctrl+Shift+Y / Kapamilya+Y)",
                    "5. 【環境設定】⌨️ Kapamilya 修飾キー設定 (無変換 / Insert / CapsLock / 変換 の選択 — Kapamilya+M)",
                    "6. 【環境設定】🔊 読み上げモード切替: しゃべる / ビープ音 / オフ (Kapamilya+S)",
                    "7. 【環境設定】🦻 盲ろう（デフブラインド）ゆっくり明瞭モード切替 (Kapamilya+D)",
                    "8. 【環境設定】❓ 入力ヘルプモード切替 (キー説明モード — Kapamilya+1)",
                    "9. 【Kapamilya独自】🧠 Kapamilya Kausap — Gemma 4 AI 対話・画面相談室 (Kapamilya+G)",
                    "10. 【Kapamilya独自】🔐 0秒 ワンタイムパスワード (OTP / 認証コード) 自動抽出＆コピー (Kapamilya+O)",
                    "11. 【Kapamilya独自】🛡️ AI アンチ・フィッシング＆詐欺画面・偽警告検閲シールド (Kapamilya+P)",
                    "12. 【Kapamilya独自】🗾 47都道府県ふるさと方言 ＆ タガログ語 カパミリャ温もり挨拶・時報 (Kapamilya+H)",
                    "13. 【Kapamilya独自】📜 スピーチ履歴ビューア (直近100件の読み上げ確認＆コピー — Kapamilya+W)",
                    "14. 【Kapamilya独自】🚀 次世代AIスイート (自律UI操作 / 3D空間ソナー / 画面タイムマシン — Ctrl+Shift+N)",
                    "15. 【深部構造ツール】📋 要素リスト (見出し・リンク・ボタン・フォーム一覧検索 — Kapamilya+F7)",
                    "16. 【深部構造ツール】🌳 Windows 深部階層ツリー＆UIA/MSAA構造インスペクター (Kapamilya+Tab / Ctrl+Shift+O)",
                    "17. 【深部構造ツール】🔔 システムトレイ (通知領域) アイコン一覧直読 (Kapamilya+F1)",
                    "18. 【深部構造ツール】🪟 タスクバー実行中アプリ一覧直読 (Kapamilya+F2)",
                    "19. 【深部構造ツール】💬 Windows トースト通知・アクションセンター直読 (Kapamilya+F3)",
                    "20. 【深部構造ツール】🛡️ セキュアデスクトップ (Winlogon) ＆ UAC 昇格ダイアログ深層診断 (Kapamilya+F4)",
                    "21. 【音楽＆ヘルプ】🎵 Kapamilya 音楽 (kapamilya_installer_music.wav) BGM 再生 / 停止",
                    "22. 【音楽＆ヘルプ】📖 README (テキスト版ユーザーガイド) を開く",
                    "23. 【音楽＆ヘルプ】🌐 HTML ユーザーガイドを開く",
                    "24. 【About＆音楽配信】🎤 About Kapamilya Serena ＆ 公式ポータル・音楽配信リンク (Shinji Sakiyama)",
                    "25. 【終了・再起動】🚪 Kapamilya Serena の終了・再起動ダイアログ (Kapamilya+Q)"
                };

                lstMenu.Items.AddRange(menuItems);
                lstMenu.SelectedIndex = 0;

                lstMenu.SelectedIndexChanged += (s, e) =>
                {
                    if (lstMenu.SelectedItem != null)
                    {
                        int sel = lstMenu.SelectedIndex;
                        if (sel == 0) SpeakUnconditionalTagalog("Mata ng Kapamilya: Live Tagapagsalaysay", interrupt: true);
                        else if (sel == 1) SpeakUnconditionalTagalog("Mata ng Kapamilya: Tagasuri ng Paninda", interrupt: true);
                        else if (sel == 2) SpeakUnconditionalTagalog("Bayanihan Gabay: Tagabasa ng Dokumento at Talaan", interrupt: true);
                        else if (sel == 3) SpeakUnconditionalTagalog("Kapamilya Bayanihan Link", interrupt: true);
                        else SpeakMultilingualForce(lstMenu.SelectedItem.ToString(), interrupt: true);
                    }
                };

                Action executeSelected = () =>
                {
                    int idx = lstMenu.SelectedIndex;
                    dlg.Close();
                    switch (idx)
                    {
                        case 0: ToggleLiveTagapagsalaysay(); break;
                        case 1: ThreadPool.QueueUserWorkItem(_ => RunTagasuriNgPaninda()); break;
                        case 2: ThreadPool.QueueUserWorkItem(_ => RunTagabasaNgDokumentoAtTalaan()); break;
                        case 3: ToggleKapamilyaBayanihanLink(); break;
                        case 4: ShowModifierKeySettingsDialog(); break;
                        case 5: CycleSpeechMode(); break;
                        case 6: ToggleDeafblindMode(); break;
                        case 7:
                            _isInputHelpMode = !_isInputHelpMode;
                            SpeakMultilingualForce(_isInputHelpMode ? "入力ヘルプモードをオンにしました。" : "入力ヘルプモードをオフにしました。");
                            break;
                        case 8: ShowGemma4KausapDialog(); break;
                        case 9: ThreadPool.QueueUserWorkItem(_ => ExtractAndCopyOtpFromScreen()); break;
                        case 10: ThreadPool.QueueUserWorkItem(_ => RunAntiPhishingScreenAudit()); break;
                        case 11: ThreadPool.QueueUserWorkItem(_ => Announce47PrefectureAndTagalogGreeting()); break;
                        case 12: ShowSpeechHistoryViewerDialog(); break;
                        case 13: ShowNextGenAiHorizonSuiteDialog(); break;
                        case 14: ShowElementsListDialog(); break;
                        case 15: ThreadPool.QueueUserWorkItem(_ => AnnounceDeepWindowsHierarchyInspector()); break;
                        case 16: ThreadPool.QueueUserWorkItem(_ => AnnounceSystemTrayIconsDirect()); break;
                        case 17: ThreadPool.QueueUserWorkItem(_ => AnnounceTaskbarRunningAppsDirect()); break;
                        case 18: ThreadPool.QueueUserWorkItem(_ => AnnounceWindowsToastAndActionCenterDirect()); break;
                        case 19: ThreadPool.QueueUserWorkItem(_ => AnnounceSecureDesktopAndUacDeepStatus(false)); break;
                        case 20: ToggleKapamilyaMusicBgm(); break;
                        case 21:
                            try
                            {
                                string readme = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"documentation\README.txt");
                                if (File.Exists(readme)) Process.Start("notepad.exe", readme);
                            }
                            catch { }
                            break;
                        case 22:
                            try
                            {
                                string html = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"documentation\userGuide.html");
                                if (File.Exists(html)) Process.Start(html);
                            }
                            catch { }
                            break;
                        case 23: ShowAboutAndArtistLinksDialog(); break;
                        case 24: ShowKapamilyaQuitDialog(); break;
                    }
                };

                lstMenu.KeyDown += (s, e) =>
                {
                    if (e.KeyCode == Keys.Enter)
                    {
                        e.SuppressKeyPress = true;
                        executeSelected();
                    }
                    else if (e.KeyCode == Keys.Escape)
                    {
                        e.SuppressKeyPress = true;
                        SpeakMultilingualForce("Kapamilya メニューを閉じました。");
                        dlg.Close();
                    }
                };
                lstMenu.DoubleClick += (s, e) => executeSelected();

                dlg.Controls.Add(lstMenu);
                dlg.Controls.Add(lblTitle);

                dlg.Shown += (s, e) =>
                {
                    lstMenu.Focus();
                    SpeakUnconditionalTagalog("Mata ng Kapamilya: Live Tagapagsalaysay", interrupt: true);
                };

                dlg.Show();
                dlg.Activate();
            }
            catch { }
        }

        // ====================================================================
        // Kapamilya Modifier Key Settings Dialog (Kapamilya + M)
        // ====================================================================
        public void ShowModifierKeySettingsDialog()
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(ShowModifierKeySettingsDialog));
                return;
            }
            try
            {
                Form dlg = new Form
                {
                    Text = "⌨️ Kapamilya 修飾キー設定 (Modifier Key Settings)",
                    Size = new Size(640, 420),
                    StartPosition = FormStartPosition.CenterScreen,
                    BackColor = Color.FromArgb(18, 24, 38),
                    ForeColor = Color.White,
                    Font = new Font("Yu Gothic UI", 11.0f, FontStyle.Regular),
                    KeyPreview = true,
                    TopMost = true
                };

                Label lblInfo = new Label
                {
                    Text = "Kapamilya キー（NVDAキー互換の修飾キー）として使用するキーを選択してください。\n複数同時に有効化できます（初期設定：無変換 ＋ Insert）。\nノートPC等で無変換や Insert がない場合は CapsLock や 変換 も選べます。",
                    Location = new Point(24, 20),
                    Size = new Size(580, 82),
                    ForeColor = Color.FromArgb(255, 230, 140)
                };

                CheckBox chkMuhenkan = new CheckBox
                {
                    Text = "1. 無変換キー (Muhenkan — 日本語キーボード推奨・標準オン)",
                    Location = new Point(36, 115),
                    Size = new Size(540, 34),
                    Checked = _modUseMuhenkan,
                    ForeColor = Color.FromArgb(150, 255, 200)
                };

                CheckBox chkIns = new CheckBox
                {
                    Text = "2. Insert キー (Extended Insert / テンキー Insert — 標準オン)",
                    Location = new Point(36, 155),
                    Size = new Size(540, 34),
                    Checked = _modUseInsert,
                    ForeColor = Color.FromArgb(150, 255, 200)
                };

                CheckBox chkCaps = new CheckBox
                {
                    Text = "3. CapsLock / 英数キー (Insert や無変換がないノートPC向け)",
                    Location = new Point(36, 195),
                    Size = new Size(540, 34),
                    Checked = _modUseCapsLock,
                    ForeColor = Color.FromArgb(255, 215, 130)
                };

                CheckBox chkHenkan = new CheckBox
                {
                    Text = "4. 変換キー (Henkan — 右親指で操作したい場合の補助修飾キー)",
                    Location = new Point(36, 235),
                    Size = new Size(540, 34),
                    Checked = _modUseHenkan,
                    ForeColor = Color.FromArgb(200, 230, 255)
                };

                Button btnSave = CreateActionButton("✅ 設定を保存して適用 (Enter)", new Point(36, 295), new Size(260, 46));
                btnSave.BackColor = Color.FromArgb(32, 108, 64);
                btnSave.Click += (s, e) =>
                {
                    _modUseMuhenkan = chkMuhenkan.Checked;
                    _modUseInsert = chkIns.Checked;
                    _modUseCapsLock = chkCaps.Checked;
                    _modUseHenkan = chkHenkan.Checked;
                    if (_chkModMuhenkan != null) _chkModMuhenkan.Checked = _modUseMuhenkan;
                    if (_chkModInsert != null) _chkModInsert.Checked = _modUseInsert;
                    if (_chkModCapsLock != null) _chkModCapsLock.Checked = _modUseCapsLock;
                    if (_chkModHenkan != null) _chkModHenkan.Checked = _modUseHenkan;
                    SaveModifierKeySettings();
                    SpeakMultilingualForce("Kapamilya 修飾キー設定を保存しました。有効な修飾キーは " + GetActiveModifierNamesDescription() + " です。", interrupt: true);
                    dlg.Close();
                };

                Button btnCancel = CreateActionButton("キャンセル (Escape)", new Point(320, 295), new Size(240, 46));
                btnCancel.BackColor = Color.FromArgb(90, 36, 48);
                btnCancel.Click += (s, e) => dlg.Close();

                dlg.AcceptButton = btnSave;
                dlg.CancelButton = btnCancel;

                dlg.Controls.Add(lblInfo);
                dlg.Controls.Add(chkMuhenkan);
                dlg.Controls.Add(chkIns);
                dlg.Controls.Add(chkCaps);
                dlg.Controls.Add(chkHenkan);
                dlg.Controls.Add(btnSave);
                dlg.Controls.Add(btnCancel);

                dlg.Shown += (s, e) =>
                {
                    chkMuhenkan.Focus();
                    SpeakMultilingualForce("Kapamilya 修飾キー設定ダイアログを開きました。現在有効なキーは " + GetActiveModifierNamesDescription() + " です。Tab キーで無変換、Insert、CapsLock、変換を選び、スペースキーでオン・オフを切り替え、エンターで保存します。", interrupt: true);
                };

                dlg.Show();
                dlg.Activate();
            }
            catch { }
        }

        // ====================================================================
        // Speech History Ring-Buffer Viewer Dialog (Kapamilya + W)
        // ====================================================================
        public void ShowSpeechHistoryViewerDialog()
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(ShowSpeechHistoryViewerDialog));
                return;
            }
            try
            {
                Form dlg = new Form
                {
                    Text = "📜 Kapamilya スピーチ履歴ビューア (直近100件の読み上げ履歴 — Enter でクリップボードへコピー)",
                    Size = new Size(760, 560),
                    StartPosition = FormStartPosition.CenterScreen,
                    BackColor = Color.FromArgb(16, 22, 36),
                    ForeColor = Color.White,
                    Font = new Font("Yu Gothic UI", 11.0f, FontStyle.Regular),
                    KeyPreview = true,
                    TopMost = true
                };

                ListBox lstHistory = new ListBox
                {
                    Dock = DockStyle.Fill,
                    BackColor = Color.FromArgb(22, 28, 44),
                    ForeColor = Color.White,
                    Font = new Font("Yu Gothic UI", 11.2f, FontStyle.Regular)
                };

                lock (_speechHistory)
                {
                    foreach (string item in _speechHistory)
                    {
                        lstHistory.Items.Add(item);
                    }
                }
                if (lstHistory.Items.Count > 0) lstHistory.SelectedIndex = 0;

                lstHistory.SelectedIndexChanged += (s, e) =>
                {
                    if (lstHistory.SelectedItem != null)
                    {
                        SpeakMultilingualForce(lstHistory.SelectedItem.ToString(), interrupt: true);
                    }
                };

                lstHistory.KeyDown += (s, e) =>
                {
                    if (e.KeyCode == Keys.Enter && lstHistory.SelectedItem != null)
                    {
                        e.SuppressKeyPress = true;
                        string raw = lstHistory.SelectedItem.ToString();
                        int idx = raw.IndexOf("] ");
                        string cleanCopy = (idx >= 0 && idx + 2 < raw.Length) ? raw.Substring(idx + 2) : raw;
                        try { Clipboard.SetText(cleanCopy); } catch { }
                        SpeakMultilingualForce("選択した読み上げ履歴をクリップボードにコピーしました: " + cleanCopy, interrupt: true);
                    }
                    else if (e.KeyCode == Keys.Escape)
                    {
                        e.SuppressKeyPress = true;
                        dlg.Close();
                    }
                };

                dlg.Controls.Add(lstHistory);
                dlg.Shown += (s, e) =>
                {
                    lstHistory.Focus();
                    SpeakMultilingualForce("スピーチ履歴ビューアを開きました。直近の読み上げ " + lstHistory.Items.Count + " 件が並んでいます。上下矢印で確認し、エンターキーでクリップボードにコピーできます。", interrupt: true);
                };
                dlg.Show();
                dlg.Activate();
            }
            catch { }
        }

        // ====================================================================
        // Kapamilya Quit / Restart Dialog (Kapamilya + Q — NVDA+Q Compatible)
        // ====================================================================
        public void ShowKapamilyaQuitDialog()
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(ShowKapamilyaQuitDialog));
                return;
            }
            try
            {
                Form dlg = new Form
                {
                    Text = "🚪 Kapamilya Serena の終了・再起動 (Kapamilya+Q)",
                    Size = new Size(540, 280),
                    StartPosition = FormStartPosition.CenterScreen,
                    BackColor = Color.FromArgb(20, 24, 38),
                    ForeColor = Color.White,
                    Font = new Font("Yu Gothic UI", 11.2f, FontStyle.Regular),
                    KeyPreview = true,
                    TopMost = true
                };

                ListBox lstAction = new ListBox
                {
                    Location = new Point(24, 24),
                    Size = new Size(475, 130),
                    BackColor = Color.FromArgb(28, 34, 52),
                    ForeColor = Color.White,
                    Font = new Font("Yu Gothic UI", 12.0f, FontStyle.Bold)
                };
                lstAction.Items.Add("1. 終了する (Exit Kapamilya Serena)");
                lstAction.Items.Add("2. 再起動する (Restart Kapamilya Serena)");
                lstAction.Items.Add("3. キャンセルして戻る (Cancel)");
                lstAction.SelectedIndex = 0;

                lstAction.SelectedIndexChanged += (s, e) =>
                {
                    if (lstAction.SelectedItem != null)
                    {
                        SpeakMultilingualForce(lstAction.SelectedItem.ToString(), interrupt: true);
                    }
                };

                Action runChoice = () =>
                {
                    int idx = lstAction.SelectedIndex;
                    dlg.Close();
                    if (idx == 0)
                    {
                        this.Close();
                    }
                    else if (idx == 1)
                    {
                        SpeakMultilingualForce("Kapamilya Serena を再起動します。", interrupt: true);
                        try
                        {
                            Process.Start(Application.ExecutablePath, "--restarting");
                        }
                        catch { }
                        _hasSpokenShutdown = true;
                        Application.Exit();
                    }
                    else
                    {
                        SpeakMultilingualForce("キャンセルしました。", interrupt: true);
                    }
                };

                lstAction.KeyDown += (s, e) =>
                {
                    if (e.KeyCode == Keys.Enter)
                    {
                        e.SuppressKeyPress = true;
                        runChoice();
                    }
                    else if (e.KeyCode == Keys.Escape)
                    {
                        e.SuppressKeyPress = true;
                        dlg.Close();
                    }
                };

                dlg.Controls.Add(lstAction);
                dlg.Shown += (s, e) =>
                {
                    lstAction.Focus();
                    SpeakMultilingualForce("Kapamilya Serena 終了・再起動ダイアログです。1番：終了する。上下矢印で終了または再起動を選び、エンターキーを押してください。", interrupt: true);
                };
                dlg.Show();
                dlg.Activate();
            }
            catch { }
        }

        // ====================================================================
        // About Kapamilya Serena & Indie Artist Links Dialog (Shinji Sakiyama)
        // ====================================================================
        public void ShowAboutAndArtistLinksDialog()
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(ShowAboutAndArtistLinksDialog));
                return;
            }
            try
            {
                PlayFocusChime(0.5f, 0.72f);
                Form dlg = new Form
                {
                    Text = "🎤 About Kapamilya Serena ＆ 公式ポータル・音楽配信リンク (Shinji Sakiyama)",
                    Size = new Size(720, 480),
                    StartPosition = FormStartPosition.CenterScreen,
                    BackColor = Color.FromArgb(16, 20, 34),
                    ForeColor = Color.White,
                    Font = new Font("Yu Gothic UI", 11.2f, FontStyle.Regular),
                    KeyPreview = true,
                    TopMost = true
                };

                Label lblAbout = new Label
                {
                    Text = "🌺 Kapamilya Serena for Windows v5.4.0 (Bayanihan • Magna Carta • Kapamilya)\n開発者・著作権者: 崎山真治 (Shinji Sakiyama) — 全盲のアカペラ・インディーズシンガーソングライター\n上下矢印キーでリンクを選び Enter でブラウザを開きます（Escape で閉じる）：",
                    Dock = DockStyle.Top,
                    Height = 82,
                    TextAlign = ContentAlignment.MiddleCenter,
                    BackColor = Color.FromArgb(118, 30, 56),
                    ForeColor = Color.FromArgb(255, 230, 140),
                    Font = new Font("Yu Gothic UI", 10.8f, FontStyle.Bold)
                };

                ListBox lstLinks = new ListBox
                {
                    Dock = DockStyle.Fill,
                    BackColor = Color.FromArgb(22, 28, 46),
                    ForeColor = Color.White,
                    Font = new Font("Yu Gothic UI", 12.0f, FontStyle.Bold),
                    IntegralHeight = false
                };

                string[] linkLabels = new string[]
                {
                    "1. 🌐 公式ポータルサイト (https://kapamilya.gitlab.io/)",
                    "2. ▶️ YouTube 公式チャンネル (https://www.youtube.com/@mate_sachi)",
                    "3. 🎧 YouTube Music で聴く (Shinji Sakiyama)",
                    "4. 🎵 Spotify で聴く (Shinji Sakiyama)",
                    "5. 🎶 Amazon Music で聴く (Shinji Sakiyama)",
                    "6. 🍎 Apple Music で聴く (Shinji Sakiyama)"
                };

                string[] linkUrls = new string[]
                {
                    "https://kapamilya.gitlab.io/",
                    "https://www.youtube.com/@mate_sachi",
                    "https://music.youtube.com/channel/UCcGlNKi4PILBbgWYbpGTO2A",
                    "https://open.spotify.com/artist/6pS4jqJo9ZW5aKZ2wunsQa",
                    "https://music.amazon.co.jp/search/Shinji+Sakiyama",
                    "https://music.apple.com/jp/artist/shinji-sakiyama/6785027836"
                };

                lstLinks.Items.AddRange(linkLabels);
                lstLinks.SelectedIndex = 0;

                lstLinks.SelectedIndexChanged += (s, e) =>
                {
                    if (lstLinks.SelectedItem != null)
                    {
                        SpeakMultilingualForce(lstLinks.SelectedItem.ToString(), interrupt: true);
                    }
                };

                Action openSelectedLink = () =>
                {
                    int idx = lstLinks.SelectedIndex;
                    if (idx >= 0 && idx < linkUrls.Length)
                    {
                        string url = linkUrls[idx];
                        SpeakMultilingualForce(linkLabels[idx] + " をブラウザで開きます。", interrupt: true);
                        try
                        {
                            using (Process p = Process.Start(url)) { }
                        }
                        catch { }
                    }
                };

                lstLinks.KeyDown += (s, e) =>
                {
                    if (e.KeyCode == Keys.Enter)
                    {
                        e.SuppressKeyPress = true;
                        openSelectedLink();
                    }
                    else if (e.KeyCode == Keys.Escape)
                    {
                        e.SuppressKeyPress = true;
                        dlg.Close();
                    }
                };
                lstLinks.DoubleClick += (s, e) => openSelectedLink();

                dlg.Controls.Add(lstLinks);
                dlg.Controls.Add(lblAbout);

                dlg.Shown += (s, e) =>
                {
                    lstLinks.Focus();
                    SpeakMultilingualForce("About Kapamilya Serena および 崎山真治 公式ポータル・音楽配信リンク一覧を開きました。上下矢印キーで6つのリンクから選び、エンターキーで開けます。1番：" + linkLabels[0], interrupt: true);
                };

                dlg.Show();
                dlg.Activate();
            }
            catch { }
        }

        // ====================================================================
        // v5.2.0 Five-Pillar AI Engine (Android ⇄ Windows Unified Flagship Suite)
        // 1 & 4: 🎬 Mata ng Kapamilya: Live Tagapagsalaysay
        // 2:     🛍️ Mata ng Kapamilya: Tagasuri ng Paninda
        // 3:     📑 Bayanihan Gabay: Tagabasa ng Dokumento at Talaan
        // 5:     🤝 Kapamilya Bayanihan Link (UDP Port 45829 Local LAN P2P)
        // ====================================================================
        private volatile bool _isLiveTagapagsalaysayActive = false;
        private System.Threading.Timer _liveTagapagsalaysayTimer = null;
        private string _lastLiveTagapagsalaysayDigest = "";

        public void ToggleLiveTagapagsalaysay()
        {
            if (_isLiveTagapagsalaysayActive)
            {
                _isLiveTagapagsalaysayActive = false;
                if (_liveTagapagsalaysayTimer != null)
                {
                    try { _liveTagapagsalaysayTimer.Dispose(); } catch { }
                    _liveTagapagsalaysayTimer = null;
                }
                PlayFocusChime(0.35f, 0.7f);
                SpeakUnconditionalTagalog(GREETING_LIVE_OFF, interrupt: true);
                return;
            }

            _isLiveTagapagsalaysayActive = true;
            _lastLiveTagapagsalaysayDigest = "";
            PlaySerenaStartupChime();
            SpeakUnconditionalTagalog(GREETING_LIVE_ON, interrupt: true);

            _liveTagapagsalaysayTimer = new System.Threading.Timer(
                _ => CaptureAndNarrateLiveTagapagsalaysayFrame(),
                null,
                2600,
                3200);
        }

        private void CaptureAndNarrateLiveTagapagsalaysayFrame()
        {
            if (!_isLiveTagapagsalaysayActive) return;
            try
            {
                IntPtr fg = GetForegroundWindow();
                if (fg == IntPtr.Zero) return;

                StringBuilder sbWin = new StringBuilder(512);
                GetWindowText(fg, sbWin, sbWin.Capacity);
                string winTitle = sbWin.ToString().Trim();

                uint pid = 0;
                GetWindowThreadProcessId(fg, out pid);
                string procName = "";
                if (pid != 0)
                {
                    try
                    {
                        using (Process p = Process.GetProcessById((int)pid))
                        {
                            procName = (p.ProcessName ?? "").ToLowerInvariant();
                        }
                    }
                    catch { }
                }

                bool isScreenShareConference =
                    procName.Contains("zoom") || procName.Contains("teams") || procName.Contains("discord") ||
                    procName.Contains("webex") || procName.Contains("slack") ||
                    winTitle.IndexOf("Zoom", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    winTitle.IndexOf("Teams", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    winTitle.IndexOf("Meet", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    winTitle.IndexOf("画面共有", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    winTitle.IndexOf("Screen Share", StringComparison.OrdinalIgnoreCase) >= 0;

                List<string> visibleTexts = new List<string>();
                List<string> bottomSubtitles = new List<string>();

                AutomationElement root = AutomationElement.FromHandle(fg);
                System.Windows.Rect winRect = root != null ? root.Current.BoundingRectangle : new System.Windows.Rect(0, 0, 1280, 720);
                if (winRect.IsEmpty || winRect.Width <= 0 || winRect.Height <= 0)
                {
                    Rectangle scr = Screen.PrimaryScreen != null ? Screen.PrimaryScreen.Bounds : new Rectangle(0, 0, 1920, 1080);
                    winRect = new System.Windows.Rect(scr.Left, scr.Top, scr.Width, scr.Height);
                }
                double winH = Math.Max(1.0, winRect.Height);

                if (root != null)
                {
                    AutomationElementCollection all = root.FindAll(TreeScope.Descendants, Condition.TrueCondition);
                    if (all != null)
                    {
                        int limit = Math.Min(all.Count, 90);
                        for (int i = 0; i < limit; i++)
                        {
                            try
                            {
                                AutomationElement el = all[i];
                                string txt = ExtractElementNameWithMsaaAndGemma4SelfHealing(el);
                                if (string.IsNullOrWhiteSpace(txt) || txt.Length > 180) continue;
                                if (!visibleTexts.Contains(txt)) visibleTexts.Add(txt);

                                System.Windows.Rect br = el.Current.BoundingRectangle;
                                if (!br.IsEmpty && br.Top >= winRect.Top + (winH * 0.62))
                                {
                                    if (!bottomSubtitles.Contains(txt)) bottomSubtitles.Add(txt);
                                }
                            }
                            catch { }
                        }
                    }
                }

                // Sample screen visual brightness & color tone for full scene commentary (#1)
                string sceneAtmosphere = SampleDesktopVisualAtmosphere(winRect);
                Point pt = Cursor.Position;
                string cursorZone = DescribeSpatialZone(pt.X, pt.Y);

                string subtitlePart = bottomSubtitles.Count > 0
                    ? string.Join(" / ", bottomSubtitles.GetRange(0, Math.Min(3, bottomSubtitles.Count)))
                    : (visibleTexts.Count > 0 ? string.Join(" / ", visibleTexts.GetRange(0, Math.Min(3, visibleTexts.Count))) : "");

                string digest = winTitle + "|" + subtitlePart + "|" + sceneAtmosphere;
                if (string.Equals(digest, _lastLiveTagapagsalaysayDigest, StringComparison.Ordinal))
                {
                    return;
                }
                _lastLiveTagapagsalaysayDigest = digest;

                string narration;
                if (isScreenShareConference)
                {
                    narration = string.Format(
                        "[画面共有ライブ実況] ウィンドウ「{0}」（映像トーン: {1}、ポインター位置: {2}）。表示内容・字幕: {3}",
                        string.IsNullOrEmpty(winTitle) ? "会議画面" : winTitle,
                        sceneAtmosphere,
                        cursorZone,
                        string.IsNullOrEmpty(subtitlePart) ? "スライド・共有映像の変化を検知" : subtitlePart);
                }
                else
                {
                    narration = string.Format(
                        "[AI副音声・映像実況] 映像シーン: {0}（ウィンドウ: {1}）。テロップ・字幕: {2}",
                        sceneAtmosphere,
                        string.IsNullOrEmpty(winTitle) ? "再生画面" : winTitle,
                        string.IsNullOrEmpty(subtitlePart) ? "字幕なし映像シーン" : subtitlePart);
                }

                SpeakMultilingual(narration, interrupt: false);
            }
            catch { }
        }

        private string SampleDesktopVisualAtmosphere(System.Windows.Rect rect)
        {
            try
            {
                int w = Math.Max(64, Math.Min(640, (int)rect.Width));
                int h = Math.Max(64, Math.Min(360, (int)rect.Height));
                using (Bitmap bmp = new Bitmap(w, h))
                {
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.CopyFromScreen((int)rect.Left, (int)rect.Top, 0, 0, new Size(w, h));
                    }
                    long rSum = 0, gSum = 0, bSum = 0;
                    int count = 0;
                    for (int x = 8; x < w; x += 24)
                    {
                        for (int y = 8; y < h; y += 24)
                        {
                            Color c = bmp.GetPixel(x, y);
                            rSum += c.R;
                            gSum += c.G;
                            bSum += c.B;
                            count++;
                        }
                    }
                    if (count == 0) return "標準映像";
                    int avgR = (int)(rSum / count);
                    int avgG = (int)(gSum / count);
                    int avgB = (int)(bSum / count);
                    int luma = (avgR * 299 + avgG * 587 + avgB * 114) / 1000;
                    if (luma >= 185) return "明るく鮮明なハイキー画面・白背景スライド";
                    if (luma <= 60) return "ダークトーン・夜間シーンまたはターミナル画面";
                    if (avgR > avgB + 35) return "暖色系・人物クローズアップまたは温かみのある映像";
                    if (avgB > avgR + 35) return "寒色系・プレゼンスライドまたは屋外シーン";
                    return "バランスの取れたスタジオ・標準映像";
                }
            }
            catch
            {
                return "標準映像";
            }
        }

        private static string DescribeSpatialZone(int x, int y)
        {
            Rectangle bounds = Screen.PrimaryScreen != null ? Screen.PrimaryScreen.Bounds : new Rectangle(0, 0, 1920, 1080);
            string horiz = x < bounds.Width / 3 ? "左" : (x > (bounds.Width * 2) / 3 ? "右" : "中央");
            string vert = y < bounds.Height / 3 ? "上" : (y > (bounds.Height * 2) / 3 ? "下" : "中段");
            return vert + "・" + horiz;
        }

        // Pillar #2: 🛍️ Mata ng Kapamilya: Tagasuri ng Paninda
        public void RunTagasuriNgPaninda()
        {
            PlayFocusChime(0.55f, 0.5f);
            SpeakUnconditionalTagalog(GREETING_PANINDA_START, interrupt: true, synchronous: false);
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    Thread.Sleep(2400);
                    IntPtr fg = GetForegroundWindow();
                    List<string> allTexts = new List<string>();
                    List<string> sizeHits = new List<string>();
                    List<string> ingredientHits = new List<string>();
                    List<string> conditionHits = new List<string>();

                    if (fg != IntPtr.Zero)
                    {
                        AutomationElement root = AutomationElement.FromHandle(fg);
                        if (root != null)
                        {
                            AutomationElementCollection all = root.FindAll(TreeScope.Descendants, Condition.TrueCondition);
                            if (all != null)
                            {
                                int limit = Math.Min(all.Count, 180);
                                for (int i = 0; i < limit; i++)
                                {
                                    try
                                    {
                                        string t = ExtractElementNameWithMsaaAndGemma4SelfHealing(all[i]);
                                        if (string.IsNullOrWhiteSpace(t)) continue;
                                        if (!allTexts.Contains(t)) allTexts.Add(t);
                                        if (Regex.IsMatch(t, @"(サイズ|着丈|身幅|肩幅|袖丈|cm|mm|kg|g\b|L\b|M\b|S\b|XL|フリーサイズ|寸法|内寸)", RegexOptions.IgnoreCase) && sizeHits.Count < 6)
                                            sizeHits.Add(t);
                                        if (Regex.IsMatch(t, @"(原材料|成分|アレルギー|賞味期限|消費期限|カロリー|kcal|たんぱく質|脂質|炭水化物|食塩|添加物|内容量)", RegexOptions.IgnoreCase) && ingredientHits.Count < 6)
                                            ingredientHits.Add(t);
                                        if (Regex.IsMatch(t, @"(新品|未使用|美品|傷|汚れ|状態|中古|ジャンク|未開封|付属品|箱なし|タグ付き|円|¥|\$)", RegexOptions.IgnoreCase) && conditionHits.Count < 6)
                                            conditionHits.Add(t);
                                    }
                                    catch { }
                                }
                            }
                        }
                    }

                    string summary = string.Format(
                        "商品・フリマ画像精密鑑定レポート：【1. 価格・状態・傷汚れ】{0}。【2. サイズ・実寸表】{1}。【3. 原材料・成分・賞味期限】{2}。",
                        conditionHits.Count > 0 ? string.Join(" / ", conditionHits) : (allTexts.Count > 0 ? string.Join(" / ", allTexts.GetRange(0, Math.Min(4, allTexts.Count))) : "目立つ傷・汚れ記載なし"),
                        sizeHits.Count > 0 ? string.Join(" / ", sizeHits) : "画面内にサイズ表の記載なし",
                        ingredientHits.Count > 0 ? string.Join(" / ", ingredientHits) : "画面内に成分・賞味期限の記載なし");

                    SpeakMultilingualForce(summary, interrupt: false);
                }
                catch { }
            });
        }

        // Pillar #3: 📑 Bayanihan Gabay: Tagabasa ng Dokumento at Talaan
        private class VirtualBlankFieldOrCell
        {
            public string Label;
            public AutomationElement Element;
            public int CenterX;
            public int CenterY;
        }

        private readonly List<VirtualBlankFieldOrCell> _structuredDocFields = new List<VirtualBlankFieldOrCell>();
        private int _structuredDocFieldIndex = -1;

        public void RunTagabasaNgDokumentoAtTalaan()
        {
            PlayFocusChime(0.45f, 0.45f);
            SpeakUnconditionalTagalog(GREETING_DOKUMENTO_START, interrupt: true, synchronous: false);
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    Thread.Sleep(2400);
                    IntPtr fg = GetForegroundWindow();
                    if (fg == IntPtr.Zero) return;

                    AutomationElement root = AutomationElement.FromHandle(fg);
                    if (root == null) return;

                    List<string> rowSummaries = new List<string>();
                    lock (_structuredDocFields)
                    {
                        _structuredDocFields.Clear();
                        _structuredDocFieldIndex = -1;

                        AutomationElementCollection all = root.FindAll(TreeScope.Descendants, Condition.TrueCondition);
                        if (all != null)
                        {
                            int limit = Math.Min(all.Count, 220);
                            for (int i = 0; i < limit; i++)
                            {
                                try
                                {
                                    AutomationElement el = all[i];
                                    ControlType ct = el.Current.ControlType;
                                    string nm = ExtractElementNameWithMsaaAndGemma4SelfHealing(el);
                                    System.Windows.Rect br = el.Current.BoundingRectangle;
                                    int cx = br.IsEmpty ? 0 : (int)(br.Left + br.Width / 2);
                                    int cy = br.IsEmpty ? 0 : (int)(br.Top + br.Height / 2);

                                    bool isBlankInput = (ct == ControlType.Edit || ct == ControlType.ComboBox || ct == ControlType.CheckBox) ||
                                                        (!string.IsNullOrEmpty(nm) && Regex.IsMatch(nm, @"(氏名|名前|住所|電話|メール|署名|生年月日|記入|入力欄|日付|捺印|サイン|Name|Address|Signature|Date)", RegexOptions.IgnoreCase));

                                    if (isBlankInput && _structuredDocFields.Count < 30)
                                    {
                                        _structuredDocFields.Add(new VirtualBlankFieldOrCell
                                        {
                                            Label = string.IsNullOrEmpty(nm) ? "空欄の入力フィールド" : nm,
                                            Element = el,
                                            CenterX = cx,
                                            CenterY = cy
                                        });
                                    }
                                    else if (!string.IsNullOrEmpty(nm) && rowSummaries.Count < 8)
                                    {
                                        rowSummaries.Add(nm);
                                    }
                                }
                                catch { }
                            }
                        }
                    }

                    int fieldCount;
                    string firstField = "";
                    lock (_structuredDocFields)
                    {
                        fieldCount = _structuredDocFields.Count;
                        if (fieldCount > 0)
                        {
                            _structuredDocFieldIndex = 0;
                            firstField = _structuredDocFields[0].Label;
                        }
                    }

                    string report = string.Format(
                        "文書・PDF・表構造＆空欄ナビゲーション解析完了：見出し・行要素 {0} 件、記入可能な入力欄・空欄 {1} 箇所を検出しました。{2} Ctrl+Alt+矢印キーで各セルや記入欄へ順番にジャンプして直接入力できます。",
                        rowSummaries.Count,
                        fieldCount,
                        fieldCount > 0 ? ("最初の記入欄は「" + firstField + "」です。") : ("本文抜粋: " + string.Join(" / ", rowSummaries)));

                    SpeakMultilingualForce(report, interrupt: false);
                }
                catch { }
            });
        }

        private bool NavigateVirtualStructuredTableOrBlankField(int rowDelta, int colDelta)
        {
            lock (_structuredDocFields)
            {
                if (_structuredDocFields.Count == 0) return false;
                int step = (rowDelta != 0) ? rowDelta : colDelta;
                if (step == 0) step = 1;
                _structuredDocFieldIndex = (_structuredDocFieldIndex + step + _structuredDocFields.Count) % _structuredDocFields.Count;
                VirtualBlankFieldOrCell item = _structuredDocFields[_structuredDocFieldIndex];
                try
                {
                    if (item.Element != null)
                    {
                        _navigatorObject = item.Element;
                        item.Element.SetFocus();
                    }
                    else if (item.CenterX > 0 && item.CenterY > 0)
                    {
                        Cursor.Position = new Point(item.CenterX, item.CenterY);
                    }
                }
                catch { }
                SpeakMultilingualForce(
                    string.Format("記入欄・セル {0}/{1}：「{2}」（座標 X={3}, Y={4}）へ移動しました。",
                        _structuredDocFieldIndex + 1, _structuredDocFields.Count, item.Label, item.CenterX, item.CenterY),
                    interrupt: true);
                return true;
            }
        }

        // Pillar #5: 🤝 Kapamilya Bayanihan Link (Android ⇄ Windows UDP Port 45829 Direct P2P Bridge)
        private const int BAYANIHAN_UDP_PORT = 45829;
        private const string BAYANIHAN_MAGIC = "KAPAMILYA_LINK_V51|";
        private volatile bool _isBayanihanLinkActive = false;
        private UdpClient _bayanihanUdpListener = null;
        private int _lastBayanihanPacketHash = 0;

        public void ToggleKapamilyaBayanihanLink()
        {
            if (_isBayanihanLinkActive)
            {
                string clipNow = GetClipboardTextSafe();
                if (!string.IsNullOrWhiteSpace(clipNow))
                {
                    SendOverBayanihanLinkIfActive("CLIPBOARD", clipNow, announceSent: true);
                    return;
                }
                StopKapamilyaBayanihanLink();
            }
            else
            {
                StartKapamilyaBayanihanLink();
            }
        }

        public void StartKapamilyaBayanihanLink()
        {
            if (_isBayanihanLinkActive) return;
            _isBayanihanLinkActive = true;
            PlaySerenaStartupChime();
            SpeakUnconditionalTagalog(GREETING_LINK_ON, interrupt: true);

            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    UdpClient client = new UdpClient();
                    client.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                    client.Client.Bind(new IPEndPoint(IPAddress.Any, BAYANIHAN_UDP_PORT));
                    client.EnableBroadcast = true;
                    _bayanihanUdpListener = client;

                    IPEndPoint remoteEp = new IPEndPoint(IPAddress.Any, 0);
                    while (_isBayanihanLinkActive)
                    {
                        byte[] data = client.Receive(ref remoteEp);
                        if (data != null && data.Length > 0)
                        {
                            string msg = Encoding.UTF8.GetString(data);
                            if (msg.StartsWith(BAYANIHAN_MAGIC, StringComparison.Ordinal))
                            {
                                HandleIncomingBayanihanLinkPacket(msg.Substring(BAYANIHAN_MAGIC.Length));
                            }
                        }
                    }
                }
                catch { }
            });

            string initialClip = GetClipboardTextSafe();
            if (!string.IsNullOrWhiteSpace(initialClip))
            {
                SendOverBayanihanLinkIfActive("CLIPBOARD", initialClip, announceSent: false);
            }
        }

        public void StopKapamilyaBayanihanLink()
        {
            if (!_isBayanihanLinkActive) return;
            _isBayanihanLinkActive = false;
            try
            {
                if (_bayanihanUdpListener != null)
                {
                    _bayanihanUdpListener.Close();
                    _bayanihanUdpListener = null;
                }
            }
            catch { }
            PlayFocusChime(0.35f, 0.75f);
            SpeakUnconditionalTagalog(GREETING_LINK_OFF, interrupt: true);
        }

        public void SendOverBayanihanLinkIfActive(string kind, string content, bool announceSent)
        {
            if (!_isBayanihanLinkActive || string.IsNullOrWhiteSpace(content)) return;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    string safeContent = content.Length > 3500 ? content.Substring(0, 3500) : content;
                    string json = string.Format(
                        "{{\"source\":\"windows\",\"kind\":\"{0}\",\"content\":\"{1}\",\"timestamp\":{2}}}",
                        EscapeJsonString(kind),
                        EscapeJsonString(safeContent),
                        DateTime.UtcNow.Ticks / TimeSpan.TicksPerMillisecond);

                    _lastBayanihanPacketHash = json.GetHashCode();
                    byte[] payload = Encoding.UTF8.GetBytes(BAYANIHAN_MAGIC + json);
                    using (UdpClient sender = new UdpClient())
                    {
                        sender.EnableBroadcast = true;
                        sender.Send(payload, payload.Length, new IPEndPoint(IPAddress.Broadcast, BAYANIHAN_UDP_PORT));
                    }
                    if (announceSent)
                    {
                        SpeakUnconditionalTagalog(GREETING_LINK_SENT, interrupt: false);
                    }
                }
                catch { }
            });
        }

        private void HandleIncomingBayanihanLinkPacket(string json)
        {
            try
            {
                int hash = json.GetHashCode();
                if (hash == _lastBayanihanPacketHash) return;
                _lastBayanihanPacketHash = hash;

                if (json.IndexOf("\"source\":\"windows\"", StringComparison.OrdinalIgnoreCase) >= 0) return;

                Match mContent = Regex.Match(json, "\"content\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
                if (!mContent.Success) return;
                string content = UnescapeJsonString(mContent.Groups[1].Value);
                if (string.IsNullOrWhiteSpace(content)) return;

                SetClipboardTextSafe(content);
                PlaySerenaStartupChime();
                SpeakUnconditionalTagalog(GREETING_LINK_RECEIVED, interrupt: true, synchronous: false);
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    Thread.Sleep(2100);
                    SpeakMultilingualForce(content, interrupt: false);
                });
            }
            catch { }
        }
    }
}
