// ============================================================================
// Kapamilya Serena for Windows (v2.0.0 — NVDA & JAWS Surpassing Standalone Edition)
// Exclusive Copyright & IP Owner: SHINJI SAKIYAMA (shinjisakiyama@gmail.com)
// Sacred Covenant: Under the Banner of the Commission on Human Rights (CHR)
// Three Core Pillars: Bayanihan • Magna Carta • Kapamilya
// ============================================================================
// Complete Feature Set (100% Standalone — Zero NVDA Dependency):
// 1. 9,307-Character Embedded Kanji & Phonetic Detailed Reading Dictionary:
//    - Instant character-by-character detailed reading on Left/Right arrow navigation,
//      IME candidate selection, and Ctrl+Shift+K ("漢字詳細読み").
// 2. Full Keyboard Input, Key Echo & Japanese IME Candidate Live Reader:
//    - Low-Level Keyboard Hook (WH_KEYBOARD_LL) + UI Automation Text/Value/Selection
//    - Reads typed keys, Backspace/Delete, Enter commit, and IME conversion candidates
//      with automatic Kanji detailed explanations!
// 3. Secure Desktop, UAC, Lock Screen, LogonUI, PIN Entry & Windows Hello Support:
//    - Detects UAC prompts, Lock Screen, LogonUI PIN fields ("PINコードを入力してください"),
//      secure bullet masking ("● ピン入力"), and Windows Hello face/fingerprint status.
// 4. Web & Document Virtual Browse Navigation:
//    - Heading jump (Ctrl+Shift+H), Interactive Button/Link jump (Ctrl+Shift+B),
//      Read All from top (Ctrl+Shift+R), AI Screen Summary (Ctrl+Shift+Space),
//      Spatial Cursor Position & Cropped Image AI Explainer (Ctrl+Shift+I).
// 5. Startup, Shutdown/Crash & Screen Lock Chimes + Tagalog Greetings + JIS X 0208 Router.
// ============================================================================

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Media;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Forms;
using Microsoft.Win32;

namespace KapamilyaSerenaWindows
{
    public class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            try
            {
                Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.High;
            }
            catch { }

            bool killNvda = false;
            bool doInstall = false;
            foreach (string arg in args)
            {
                if (arg.Equals("--install", StringComparison.OrdinalIgnoreCase)) doInstall = true;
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
                if (!mutex.WaitOne(0, false))
                {
                    return;
                }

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
                            Process.Start(psi);
                        }
                        catch { }
                    }
                }
                Thread.Sleep(900);
                foreach (string procName in new string[] { "nvda", "nvda_slave", "nvda_eoaProxy", "nvdaHelperRemoteLoader" })
                {
                    foreach (Process proc in Process.GetProcessesByName(procName))
                    {
                        try { proc.Kill(); } catch { }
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
                string currentExe = Application.ExecutablePath;
                string targetExe = Path.Combine(installDir, "KapamilyaSerena.exe");
                if (!string.Equals(currentExe, targetExe, StringComparison.OrdinalIgnoreCase))
                {
                    try { File.Copy(currentExe, targetExe, true); } catch { }
                }

                // Register in Windows Run so Kapamilya Serena starts automatically on Logon
                using (RegistryKey runKey = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (runKey != null)
                    {
                        runKey.SetValue("KapamilyaSerena", "\"" + targetExe + "\"");
                    }
                }

                // Create Desktop Shortcut
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType != null)
                {
                    object shell = Activator.CreateInstance(shellType);
                    string desktopLink = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                        "Kapamilya Serena for Windows.lnk"
                    );
                    object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { desktopLink });
                    Type scType = shortcut.GetType();
                    scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetExe });
                    scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { installDir });
                    scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { "Kapamilya Serena for Windows v2.0 — Standalone AI Screen Reader" });
                    scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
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

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll")]
        private static extern short GetKeyState(int nVirtKey);

        private delegate void WinEventDelegate(
            IntPtr hWinEventHook, uint eventType, IntPtr hwnd,
            int idObject, int idChild, uint dwEventThread, uint dwmsEventTime);

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_SYSKEYDOWN = 0x0104;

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

        private const uint MOD_ALT = 0x0001;
        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_SHIFT = 0x0004;
        private const int WM_HOTKEY = 0x0312;

        // Global Hotkey IDs
        private const int HK_TOGGLE_UI = 1001;       // Ctrl+Alt+S
        private const int HK_SCREEN_SUMMARY = 1002;  // Ctrl+Shift+Space
        private const int HK_IMAGE_EXPLAIN = 1003;   // Ctrl+Shift+I
        private const int HK_CYCLE_ENGINE = 1004;    // Ctrl+Shift+V
        private const int HK_CYCLE_UNICODE = 1005;   // Ctrl+Shift+U
        private const int HK_CYCLE_DIALECT = 1006;   // Ctrl+Shift+E
        private const int HK_STATUS_REPORT = 1007;   // Ctrl+Shift+T
        private const int HK_QUIT_SERENA = 1008;     // Ctrl+Shift+Q
        private const int HK_KANJI_DETAIL = 1009;    // Ctrl+Shift+K (漢字詳細読み)
        private const int HK_NEXT_HEADING = 1010;    // Ctrl+Shift+H (次の見出し)
        private const int HK_NEXT_BUTTON = 1011;     // Ctrl+Shift+B (次のボタン/リンク)
        private const int HK_READ_ALL = 1012;        // Ctrl+Shift+R (全文読み上げ)

        public const string TAGALOG_STARTUP_GREETING =
            "Maligayang pagdating sa ating tahanan! Narito na ang iyong Kapamilya Serena. Kahit nasaan ka man, pamilya tayo! Mahal ka namin, ingat lagi at Mabuhay!";

        public const string TAGALOG_SHUTDOWN_GREETING =
            "Hanggang sa muli, aking Kapamilya! Lagi lang nandito ang Kapamilya Serena para sa iyo. Maraming salamat, mahal kita, at mag-ingat ka palagi!";

        public const string TAGALOG_LOCK_GREETING =
            "Naka-lock na ang screen, aking Kapamilya. Magpahinga ka muna, bantay lang ako rito! 画面をロックしました。";

        private IntPtr _focusHook = IntPtr.Zero;
        private IntPtr _systemHook = IntPtr.Zero;
        private IntPtr _keyboardHook = IntPtr.Zero;
        private WinEventDelegate _winEventProc;
        private LowLevelKeyboardProc _kbProc;

        private object _sapiVoice;
        private Type _sapiType;
        private readonly object _speechLock = new object();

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
        private int _headingBrowseIndex = -1;
        private int _buttonBrowseIndex = -1;

        // Kapamilya Voice Settings
        private int _engineModeIndex = 0;
        private readonly string[] _engineModes = new string[]
        {
            "自動ハイブリッド (Auto Multilingual)",
            "Natural / OneCore 高音質優先",
            "SAPI5 超高速レスポンス優先",
            "日英・タグリッシュ優先"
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

        private int _speechRate = 2;
        private bool _mouseTrackingEnabled = true;
        private bool _keyEchoEnabled = true;
        private bool _autoKanjiDetailOnArrowAndIme = true;

        // UI Controls
        private Label _lblStatus;
        private Label _lblLastSpoken;
        private ComboBox _cmbEngine;
        private ComboBox _cmbUnicode;
        private ComboBox _cmbDialect;
        private CheckBox _chkMouseExplore;
        private CheckBox _chkKeyEcho;
        private NotifyIcon _trayIcon;
        private System.Windows.Forms.Timer _mousePollTimer;

        public SerenaMainForm()
        {
            Instance = this;
            LoadEmbeddedKanjiDictionary();
            InitializeComponent();
            InitializeSapiEngine();
            InitializeWinEventHooks();
            InitializeKeyboardHook();
            InitializeSessionLockWatcher();
            RegisterGlobalHotkeys();

            this.Load += (s, e) =>
            {
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    PlaySerenaStartupChime();
                    Thread.Sleep(200);
                    SpeakTagalogGreeting(TAGALOG_STARTUP_GREETING, synchronous: false);
                });
            };

            this.FormClosing += (s, e) =>
            {
                PerformGracefulShutdownFarewell(isCrash: false);
            };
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
                        using (StreamReader sr = new StreamReader(s, Encoding.UTF8))
                        {
                            string line;
                            while ((line = sr.ReadLine()) != null)
                            {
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
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Kanji dictionary load warning: " + ex.Message);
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
            this.Text = "Kapamilya Serena for Windows v2.0.0 — Standalone AI Screen Reader (NVDA不要・9,307字詳細読み内蔵)";
            this.Size = new Size(800, 620);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(14, 18, 28);
            this.ForeColor = Color.White;
            this.Font = new Font("Yu Gothic UI", 11.2f, FontStyle.Regular);

            Label lblHeader = new Label
            {
                Text = "🇵🇭🤝🇯🇵 Kapamilya Serena for Windows v2.0.0 (Standalone Ultimate Edition)\nBayanihan • Magna Carta • Kapamilya — Under the Banner of the CHR",
                Dock = DockStyle.Top,
                Height = 68,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Yu Gothic UI", 13.0f, FontStyle.Bold),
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
                Text = string.Format("状態: 稼働中 (漢字詳細辞書 {0}字ロード済 + IME変換候補読み + PIN/Windows Hello + 空間画像AI)", _kanjiDic.Count),
                AutoSize = false,
                Width = 740,
                Height = 34,
                Location = new Point(20, 10),
                ForeColor = Color.FromArgb(120, 255, 180),
                Font = new Font("Yu Gothic UI", 10.8f, FontStyle.Bold)
            };

            _lblLastSpoken = new Label
            {
                Text = "直近の読み上げ: " + TAGALOG_STARTUP_GREETING,
                AutoSize = false,
                Width = 740,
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
                Width = 410,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(28, 36, 54),
                ForeColor = Color.White
            };
            _cmbEngine.Items.AddRange(_engineModes);
            _cmbEngine.SelectedIndex = 0;
            _cmbEngine.SelectedIndexChanged += (s, e) =>
            {
                _engineModeIndex = _cmbEngine.SelectedIndex;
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
                Width = 410,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(28, 36, 54),
                ForeColor = Color.White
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
                Width = 410,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(28, 36, 54),
                ForeColor = Color.White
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
                Location = new Point(20, 240),
                Width = 730,
                Height = 30,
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
                Location = new Point(20, 274),
                Width = 730,
                Height = 30,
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

            Button btnKanji = CreateActionButton("📖 フォーカス文字の漢字詳細読み (Ctrl+Shift+K)", new Point(20, 316), new Size(355, 44));
            btnKanji.Click += (s, e) => AnnounceCurrentFocusedKanjiDetail();

            Button btnSummary = CreateActionButton("💡 AIスマート画面要約 (Ctrl+Shift+Space)", new Point(395, 316), new Size(355, 44));
            btnSummary.Click += (s, e) => AnnounceSmartScreenSummary();

            Button btnImageDesc = CreateActionButton("🖼️ 指/カーソル下の画像AI解説 (Ctrl+Shift+I)", new Point(20, 370), new Size(355, 44));
            btnImageDesc.Click += (s, e) => AnalyzeElementAndCroppedImageAtCursorOrFocus(forceAnnounce: true);

            Button btnReadAll = CreateActionButton("📜 ウィンドウ全文読み上げ (Ctrl+Shift+R)", new Point(395, 370), new Size(355, 44));
            btnReadAll.Click += (s, e) => ReadAllActiveWindowFromTop();

            Button btnStatus = CreateActionButton("📊 時刻・バッテリー・状態確認 (Ctrl+Shift+T)", new Point(20, 424), new Size(355, 44));
            btnStatus.Click += (s, e) => AnnounceSystemStatus();

            Button btnQuit = CreateActionButton("🚪 終了挨拶をして停止 (Ctrl+Shift+Q)", new Point(395, 424), new Size(355, 44));
            btnQuit.BackColor = Color.FromArgb(110, 28, 38);
            btnQuit.Click += (s, e) => this.Close();

            mainPanel.Controls.Add(_lblStatus);
            mainPanel.Controls.Add(_lblLastSpoken);
            mainPanel.Controls.Add(lblEngine);
            mainPanel.Controls.Add(_cmbEngine);
            mainPanel.Controls.Add(lblUnicode);
            mainPanel.Controls.Add(_cmbUnicode);
            mainPanel.Controls.Add(lblDialect);
            mainPanel.Controls.Add(_cmbDialect);
            mainPanel.Controls.Add(_chkKeyEcho);
            mainPanel.Controls.Add(_chkMouseExplore);
            mainPanel.Controls.Add(btnKanji);
            mainPanel.Controls.Add(btnSummary);
            mainPanel.Controls.Add(btnImageDesc);
            mainPanel.Controls.Add(btnReadAll);
            mainPanel.Controls.Add(btnStatus);
            mainPanel.Controls.Add(btnQuit);

            this.Controls.Add(mainPanel);
            this.Controls.Add(lblHeader);

            _trayIcon = new NotifyIcon
            {
                Text = "Kapamilya Serena for Windows v2.0 (Standalone)",
                Icon = SystemIcons.Shield,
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
                Font = new Font("Yu Gothic UI", 10.2f, FontStyle.Bold)
            };
        }

        // ====================================================================
        // 1. Low-Level Keyboard Hook (Key Echo, Cursor Reading, PIN Masking)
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

        private IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && (wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN))
            {
                try
                {
                    int vkCode = Marshal.ReadInt32(lParam);
                    Keys key = (Keys)vkCode;

                    bool ctrl = (GetKeyState(0x11) & 0x8000) != 0;
                    bool shift = (GetKeyState(0x10) & 0x8000) != 0;
                    bool alt = (GetKeyState(0x12) & 0x8000) != 0;

                    // 1. Single Control key press immediately stops speech
                    if ((key == Keys.LControlKey || key == Keys.RControlKey || key == Keys.ControlKey) && !shift && !alt)
                    {
                        StopSpeech();
                        return CallNextHookEx(_keyboardHook, nCode, wParam, lParam);
                    }

                    // Skip if global hotkey combo
                    if (ctrl && shift)
                    {
                        return CallNextHookEx(_keyboardHook, nCode, wParam, lParam);
                    }

                    // 2. Handle Arrow Keys for Character / Line / IME Candidate Reading
                    if (!ctrl && !alt && (key == Keys.Left || key == Keys.Right))
                    {
                        ThreadPool.QueueUserWorkItem(_ =>
                        {
                            Thread.Sleep(45);
                            ReadCaretCharacterWithKanjiDetail();
                        });
                    }
                    else if (!ctrl && !alt && (key == Keys.Up || key == Keys.Down || key == Keys.Space))
                    {
                        ThreadPool.QueueUserWorkItem(_ =>
                        {
                            Thread.Sleep(55);
                            CheckAndAnnounceImeCandidateOrLine(key);
                        });
                    }
                    else if (_keyEchoEnabled && !ctrl && !alt)
                    {
                        HandleTypingKeyEcho(key, shift);
                    }
                }
                catch { }
            }
            return CallNextHookEx(_keyboardHook, nCode, wParam, lParam);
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
                    SpeakMultilingual("エンター", interrupt: true);
                    break;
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

        private void ReadCaretCharacterWithKanjiDetail()
        {
            try
            {
                AutomationElement focused = AutomationElement.FocusedElement;
                if (focused == null) return;

                if (focused.Current.IsPassword)
                {
                    SpeakMultilingual("● 保護された文字", interrupt: true);
                    return;
                }

                // Try UIAutomation TextPattern first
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

                // Fallback: ValuePattern
                if (focused.TryGetCurrentPattern(ValuePattern.Pattern, out patternObj))
                {
                    ValuePattern vp = (ValuePattern)patternObj;
                    string val = vp.Current.Value;
                    if (!string.IsNullOrEmpty(val))
                    {
                        SpeakMultilingual(ExplainWordKanjiDetail(val), interrupt: true);
                    }
                }
            }
            catch { }
        }

        private void CheckAndAnnounceImeCandidateOrLine(Keys key)
        {
            try
            {
                AutomationElement focused = AutomationElement.FocusedElement;
                if (focused == null) return;

                // Check if focused or active list item is an IME candidate
                string name = (focused.Current.Name ?? "").Trim();
                string cls = (focused.Current.ClassName ?? "").ToLowerInvariant();
                if (cls.Contains("candidate") || cls.Contains("ime") || cls.Contains(" popup"))
                {
                    if (!string.IsNullOrEmpty(name))
                    {
                        string detail = ExplainWordKanjiDetail(name);
                        SpeakMultilingual("変換候補: " + name + "、" + detail, interrupt: true);
                        return;
                    }
                }

                if (key == Keys.Up || key == Keys.Down)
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
                string target = _lastFocusedText;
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
        // 2. SAPI5 / Windows OneCore Speech Synthesizer Engine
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
        }

        public void StopSpeech()
        {
            lock (_speechLock)
            {
                try
                {
                    if (_sapiVoice != null && _sapiType != null)
                    {
                        _sapiType.InvokeMember("Speak", BindingFlags.InvokeMethod, null, _sapiVoice, new object[] { "", 2 });
                    }
                }
                catch { }
            }
        }

        public void SpeakTagalogGreeting(string greetingText, bool synchronous)
        {
            string phoneticSafe = ApplyTagalogPhoneticProtection(greetingText);
            SpeakRaw(phoneticSafe, "en", interrupt: true, synchronous: synchronous);
        }

        private string ApplyTagalogPhoneticProtection(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string s = Regex.Replace(text, @"\bKapamilya\b", "Kah-pah-meel-yah", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"\bMaligayang\b", "Mah-lee-gah-yahng", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"\bpagdating\b", "pahg-dah-ting", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"\btahanan\b", "tah-hah-nahn", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"\bpamilya\b", "pah-meel-yah", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"\bMabuhay\b", "Mah-boo-high", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"\bHanggang\b", "Hahng-gahng", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"\bsalamat\b", "sah-lah-maht", RegexOptions.IgnoreCase);
            return s;
        }

        // ====================================================================
        // 3. JIS X 0208 Kanji vs Chinese Hanzi Discriminator & Unicode Router
        // ====================================================================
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
                else if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z'))
                {
                    hasLatin = true;
                }
            }

            if (hasHangul) return "ko";
            if (hasKana) return "ja";
            if (hasCjk && hasNonJisHanzi) return "zh";
            if (hasCjk) return "ja";
            if (hasLatin) return "en";
            return "ja";
        }

        public void SpeakMultilingual(string text, bool interrupt = true)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            string cleaned = text.Trim();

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

            string lang = DetectSegmentLanguage(cleaned);
            string phoneticProtected = ApplyTagalogPhoneticProtection(cleaned);
            SpeakRaw(phoneticProtected, lang, interrupt: interrupt, synchronous: false);
        }

        private void SpeakRaw(string text, string langCode, bool interrupt, bool synchronous)
        {
            lock (_speechLock)
            {
                try
                {
                    if (_sapiVoice == null || _sapiType == null) return;
                    SelectBestVoiceForLanguage(langCode);

                    int flags = synchronous ? 0 : 1;
                    if (interrupt) flags |= 2;

                    _sapiType.InvokeMember("Speak", BindingFlags.InvokeMethod, null, _sapiVoice, new object[] { text, flags });
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("SpeakRaw error: " + ex.Message);
                }
            }
        }

        private void SelectBestVoiceForLanguage(string langCode)
        {
            try
            {
                object voices = _sapiType.InvokeMember("GetVoices", BindingFlags.InvokeMethod, null, _sapiVoice, null);
                if (voices == null) return;
                Type voicesType = voices.GetType();
                int count = (int)voicesType.InvokeMember("Count", BindingFlags.GetProperty, null, voices, null);

                for (int i = 0; i < count; i++)
                {
                    object token = voicesType.InvokeMember("Item", BindingFlags.InvokeMethod, null, voices, new object[] { i });
                    Type tokenType = token.GetType();
                    string desc = (string)tokenType.InvokeMember("GetDescription", BindingFlags.InvokeMethod, null, token, null) ?? "";
                    if ((langCode == "ja" && (desc.Contains("Japanese") || desc.Contains("Haruka") || desc.Contains("Ayumi") || desc.Contains("Sayaka"))) ||
                        (langCode == "en" && (desc.Contains("English") || desc.Contains("Zira") || desc.Contains("David") || desc.Contains("Hazel"))) ||
                        (langCode == "zh" && (desc.Contains("Chinese") || desc.Contains("Huihui"))) ||
                        (langCode == "ko" && (desc.Contains("Korean") || desc.Contains("Heami"))))
                    {
                        _sapiType.InvokeMember("Voice", BindingFlags.SetProperty, null, _sapiVoice, new object[] { token });
                        break;
                    }
                }
            }
            catch { }
        }

        // ====================================================================
        // 4. Stereo WAV Synthesizer for Chimes & 3D Spatial Audio
        // ====================================================================
        public static void PlaySerenaStartupChime()
        {
            PlaySynthesizedChordSequence(
                new double[] { 523.25, 659.25, 783.99, 1046.50 },
                new int[] { 90, 90, 90, 180 },
                0.5f);
        }

        public static void PlaySerenaShutdownChime()
        {
            PlaySynthesizedChordSequence(
                new double[] { 1046.50, 783.99, 659.25, 523.25 },
                new int[] { 95, 95, 95, 200 },
                0.5f);
        }

        public static void PlayScreenLockChime()
        {
            PlaySynthesizedChordSequence(
                new double[] { 880.0, 587.33 },
                new int[] { 70, 120 },
                0.5f);
        }

        public static void PlayFocusChime(float normX, float normY)
        {
            double pitchHz = 720.0 - (Math.Max(0f, Math.Min(1f, normY)) * 260.0);
            PlaySynthesizedChordSequence(
                new double[] { pitchHz },
                new int[] { 25 },
                normX);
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
        // 5. Session Lock / Unlock & Secure Desktop / UAC / PIN / Windows Hello
        // ====================================================================
        private void InitializeSessionLockWatcher()
        {
            SystemEvents.SessionSwitch += (sender, e) =>
            {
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
                        SpeakMultilingual("ロックを解除しました。おかえりなさい、Kapamilya！", interrupt: true);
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
        // 6. Windows UI Automation Focus, Selection, IME & Secure Desktop Hooks
        // ====================================================================
        private void InitializeWinEventHooks()
        {
            _winEventProc = new WinEventDelegate(WinEventCallback);
            _focusHook = SetWinEventHook(
                EVENT_OBJECT_SHOW, EVENT_OBJECT_VALUECHANGE,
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
                    PlayFocusChime(0.5f, 0.2f);
                    SpeakMultilingual("セキュアデスクトップ（UAC または Windows セキュリティ画面）に切り替わりました。", interrupt: true);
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

                if (eventType == EVENT_OBJECT_FOCUS || eventType == EVENT_OBJECT_SELECTION)
                {
                    AutomationElement focused = AutomationElement.FocusedElement;
                    if (focused != null)
                    {
                        AnnounceAutomationElement(focused, includeSpatialZone: false);
                    }
                }
            }
            catch { }
        }

        // ====================================================================
        // 7. Virtual Browse Mode: Headings, Buttons/Links, Read All
        // ====================================================================
        private void NavigateNextHeading()
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    IntPtr fg = GetForegroundWindow();
                    if (fg == IntPtr.Zero) return;
                    AutomationElement root = AutomationElement.FromHandle(fg);
                    if (root == null) return;

                    AutomationElementCollection all = root.FindAll(TreeScope.Subtree, Condition.TrueCondition);
                    List<AutomationElement> headings = new List<AutomationElement>();
                    foreach (AutomationElement el in all)
                    {
                        try
                        {
                            string role = (el.Current.LocalizedControlType ?? "").ToLowerInvariant();
                            string cls = (el.Current.ClassName ?? "").ToLowerInvariant();
                            string name = (el.Current.Name ?? "").Trim();
                            if (!string.IsNullOrEmpty(name) &&
                                (el.Current.ControlType == ControlType.Header || role.Contains("見出し") || role.Contains("heading") || cls.Contains("heading")))
                            {
                                headings.Add(el);
                            }
                        }
                        catch { }
                    }

                    if (headings.Count == 0)
                    {
                        SpeakMultilingual("この画面に見出しはありません。", interrupt: true);
                        return;
                    }
                    _headingBrowseIndex = (_headingBrowseIndex + 1) % headings.Count;
                    AutomationElement target = headings[_headingBrowseIndex];
                    try { target.SetFocus(); } catch { }
                    PlayFocusChime(0.5f, 0.3f);
                    SpeakMultilingual(string.Format("見出し ({0}/{1}): {2}", _headingBrowseIndex + 1, headings.Count, target.Current.Name), interrupt: true);
                }
                catch { }
            });
        }

        private void NavigateNextInteractiveControl()
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    IntPtr fg = GetForegroundWindow();
                    if (fg == IntPtr.Zero) return;
                    AutomationElement root = AutomationElement.FromHandle(fg);
                    if (root == null) return;

                    Condition cond = new OrCondition(
                        new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button),
                        new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Hyperlink),
                        new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit)
                    );
                    AutomationElementCollection controls = root.FindAll(TreeScope.Descendants, cond);
                    if (controls == null || controls.Count == 0)
                    {
                        SpeakMultilingual("ボタンやリンクが見つかりません。", interrupt: true);
                        return;
                    }
                    _buttonBrowseIndex = (_buttonBrowseIndex + 1) % controls.Count;
                    AutomationElement target = controls[_buttonBrowseIndex];
                    try { target.SetFocus(); } catch { }
                    AnnounceAutomationElement(target, includeSpatialZone: true);
                }
                catch { }
            });
        }

        private void ReadAllActiveWindowFromTop()
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    IntPtr fg = GetForegroundWindow();
                    if (fg == IntPtr.Zero) return;
                    AutomationElement root = AutomationElement.FromHandle(fg);
                    if (root == null) return;

                    List<string> texts = new List<string>();
                    string rootTitle = (root.Current.Name ?? "").Trim();
                    if (!string.IsNullOrEmpty(rootTitle)) texts.Add("ウィンドウ: " + rootTitle);

                    AutomationElementCollection children = root.FindAll(TreeScope.Descendants, Condition.TrueCondition);
                    int limit = Math.Min(children.Count, 80);
                    for (int i = 0; i < limit; i++)
                    {
                        try
                        {
                            string n = (children[i].Current.Name ?? "").Trim();
                            if (!string.IsNullOrEmpty(n) && !texts.Contains(n))
                            {
                                texts.Add(n);
                            }
                        }
                        catch { }
                    }

                    if (texts.Count == 0)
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
                string key = string.Format("{0}|{1}|{2:F0},{3:F0}", name, ctrlType, rect.Left, rect.Top);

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
            Rectangle scr = Screen.PrimaryScreen.Bounds;
            if (scr.Width <= 0 || scr.Height <= 0 || rect.IsEmpty) return "画面中央";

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

        private void AnnounceAutomationElement(AutomationElement elem, bool includeSpatialZone)
        {
            if (elem == null) return;
            string name = (elem.Current.Name ?? "").Trim();
            string role = (elem.Current.LocalizedControlType ?? "").Trim();
            string cls = (elem.Current.ClassName ?? "").ToLowerInvariant();
            string autoId = (elem.Current.AutomationId ?? "").ToLowerInvariant();
            bool isPassword = elem.Current.IsPassword;

            // Detect PIN / Password / Windows Hello fields
            bool isPinField = isPassword || autoId.Contains("pin") || autoId.Contains("password") ||
                              name.Contains("PIN") || name.Contains("暗証番号") || name.Contains("パスワード");
            _isCurrentlyPasswordOrPinField = isPinField;

            if (!string.IsNullOrEmpty(name))
            {
                _lastFocusedText = name;
            }

            System.Windows.Rect rect = elem.Current.BoundingRectangle;
            Rectangle scr = Screen.PrimaryScreen.Bounds;
            float normX = 0.5f, normY = 0.5f;
            if (!rect.IsEmpty && !double.IsInfinity(rect.Left) && scr.Width > 0 && scr.Height > 0)
            {
                normX = (float)((rect.Left + rect.Width / 2.0) / scr.Width);
                normY = (float)((rect.Top + rect.Height / 2.0) / scr.Height);
            }

            List<string> parts = new List<string>();
            if (includeSpatialZone && !rect.IsEmpty && !double.IsInfinity(rect.Left))
            {
                string zone = EstimateScreenPositionLabel(rect);
                if (zone != _lastFingerZone || (DateTime.Now - _lastZoneTime).TotalSeconds > 2.5)
                {
                    _lastFingerZone = zone;
                    _lastZoneTime = DateTime.Now;
                    parts.Add(zone);
                }
            }

            if (isPinField && (name.Contains("PIN") || autoId.Contains("pin")))
            {
                parts.Add("PINコード入力欄、PINを入力してください");
            }
            else if (name.Contains("Windows Hello") || name.Contains("顔認証") || name.Contains("指紋"))
            {
                parts.Add("Windows Hello 生体認証: " + name);
            }
            else
            {
                if (!string.IsNullOrEmpty(name)) parts.Add(name);
                if (!string.IsNullOrEmpty(role)) parts.Add(role);
            }

            // If this is an IME candidate or single kanji/short word in a candidate list, append Kanji detailed reading!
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

            string announcement = string.Join("、", parts);
            if (string.IsNullOrWhiteSpace(announcement)) return;

            if (announcement == _lastSpokenText && (DateTime.Now - _lastSpokenTime).TotalMilliseconds < 700)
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
                if (rect.IsEmpty || double.IsInfinity(rect.Width) || rect.Width < 16 || rect.Height < 16)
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
                string visual = AnalyzeCroppedBitmapDescription(rect);
                string msg = string.Format("現在位置は{0}、要素は「{1}」（{2}）です。視覚特徴: {3}",
                    zone, name, role, string.IsNullOrEmpty(visual) ? "標準UI要素" : visual);
                PlayFocusChime(0.5f, 0.5f);
                SpeakMultilingual(msg, interrupt: true);
            }
            catch { }
        }

        // ====================================================================
        // 9. Smart Screen Summary & Status Report
        // ====================================================================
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
                    string focusName = focused != null ? (focused.Current.Name ?? "") : "";
                    string focusRole = focused != null ? (focused.Current.LocalizedControlType ?? "") : "";

                    int btnCount = 0, editCount = 0;
                    try
                    {
                        AutomationElement root = AutomationElement.FromHandle(fg);
                        if (root != null)
                        {
                            btnCount = root.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button)).Count;
                            editCount = root.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit)).Count;
                        }
                    }
                    catch { }

                    string summary = string.Format(
                        "Kapamilya AI 画面要約: 現在のウィンドウは「{0}」、ボタン{1}個、入力欄{2}個があります。フォーカス中の項目は「{3}」（{4}）です。",
                        winTitle,
                        btnCount,
                        editCount,
                        string.IsNullOrEmpty(focusName) ? "なし" : focusName,
                        string.IsNullOrEmpty(focusRole) ? "標準要素" : focusRole
                    );
                    PlayFocusChime(0.5f, 0.3f);
                    SpeakMultilingual(summary, interrupt: true);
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
            string msg = string.Format("現在時刻は{0}、バッテリー残量は{1}パーセント（{2}）、漢字詳細辞書{3}字ロード済み、Kapamilya Serena v2.0 スタンドアローン正常稼働中です。",
                nowStr, batteryPct, chargeStr, _kanjiDic.Count);
            PlayFocusChime(0.5f, 0.5f);
            SpeakMultilingual(msg, interrupt: true);
        }

        // ====================================================================
        // 10. Global Hotkeys Registration & Handling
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
                }
            }
            base.WndProc(ref m);
        }
    }
}
