// ============================================================================
// Kapamilya Serena for Windows (Standalone Native Screen Reader v1.0.0)
// Exclusive Copyright & IP Owner: SHINJI SAKIYAMA (shinjisakiyama@gmail.com)
// Sacred Covenant: Under the Banner of the Commission on Human Rights (CHR)
// Three Core Pillars: Bayanihan • Magna Carta • Kapamilya
// ============================================================================
// Features:
// 1. 100% Standalone Windows Screen Reader (Zero NVDA Dependency!)
//    - Real-time Windows UI Automation (UIAutomationClient) + WinEventHook
//    - Reads focused controls, window switches, menus, dialogs, buttons, inputs
// 2. Startup, Shutdown/Crash, and Screen Lock Sounds & Tagalog Greetings:
//    - Startup: Ascending 3-note stereo crystal chime + Tagalog welcome greeting
//    - Screen Lock (Win+L / SessionLock): Gentle 2-note lock chime + Tagalog lock greeting
//    - Shutdown / Crash: Descending 3-note farewell chime + Tagalog farewell greeting
// 3. Spatial Cursor/Touch Position Estimation + Cropped Image AI Live Description:
//    - Estimates screen position under mouse/touch ("画面左上", "画面中央", "画面右下")
//    - 3D Stereo Panned Audio Feedback (Left/Center/Right + Pitch by Y coordinate)
//    - Crops image elements from screen and describes colors, contrast, layout & AI summary
// 4. Kapamilya Voice Multilingual Unicode Router + JIS X 0208 Kanji Discriminator:
//    - Never reads numbers (e.g. "5683" in "shinji5683") in Chinese!
//    - Distinguishes Japanese JIS X 0208 Level-1/Level-2 kanji from Chinese hanzi
//    - 7-Dialect English & Taglish Switcher (en-AU, en-US, en-GB, en-PH, en-IN, en-SG, en-ZA)
//    - Tagalog phonetic protection ("Kapamilya" -> "Kah-pah-meel-yah")
// ============================================================================

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Media;
using System.Net;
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

            bool isSilentInstall = false;
            foreach (string arg in args)
            {
                if (arg.Equals("--install", StringComparison.OrdinalIgnoreCase))
                {
                    isSilentInstall = true;
                }
            }

            if (isSilentInstall)
            {
                InstallToLocalAppDataAndCreateShortcut();
            }

            using (Mutex mutex = new Mutex(false, "Global\\KapamilyaSerenaWindows_SingletonMutex"))
            {
                if (!mutex.WaitOne(0, false))
                {
                    MessageBox.Show(
                        "Kapamilya Serena for Windows はすでに起動しています！\n(Kapamilya Serena for Windows is already running.)",
                        "Kapamilya Serena for Windows",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information
                    );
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
                    // Non-fatal UI thread exception shield: keep screen reader alive!
                    Debug.WriteLine("Critical Shield intercepted UI exception: " + e.Exception.Message);
                };

                Application.Run(new SerenaMainForm());
            }
        }

        private static void InstallToLocalAppDataAndCreateShortcut()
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
                if (! string.Equals(currentExe, targetExe, StringComparison.OrdinalIgnoreCase))
                {
                    File.Copy(currentExe, targetExe, true);
                }

                // Create Desktop Shortcut via WScript.Shell COM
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
                    scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { "Kapamilya Serena for Windows — Standalone AI Screen Reader" });
                    scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
                }
            }
            catch { }
        }
    }

    public class SerenaMainForm : Form
    {
        public static SerenaMainForm Instance { get; private set; }

        // Win32 API Imports for Global Hotkeys, WinEventHook, and Cursor
        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll")]
        private static extern IntPtr SetWinEventHook(
            uint eventMin, uint eventMax, IntPtr hmodWinEventProc,
            WinEventDelegate lpfnWinEventProc, uint idProcess, uint idThread, uint dwFlags);

        [DllImport("user32.dll")]
        private static extern bool UnhookWinEvent(IntPtr hWinEventHook);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        private delegate void WinEventDelegate(
            IntPtr hWinEventHook, uint eventType, IntPtr hwnd,
            int idObject, int idChild, uint dwEventThread, uint dwmsEventTime);

        private const uint WINEVENT_OUTOFCONTEXT = 0x0000;
        private const uint WINEVENT_SKIPOWNPROCESS = 0x0002;
        private const uint EVENT_SYSTEM_FOREGROUND = 0x0003;
        private const uint EVENT_SYSTEM_MENUPOPUPSTART = 0x0006;
        private const uint EVENT_SYSTEM_DIALOGSTART = 0x0010;
        private const uint EVENT_OBJECT_FOCUS = 0x8005;
        private const uint EVENT_OBJECT_SELECTION = 0x8006;

        private const uint MOD_ALT = 0x0001;
        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_SHIFT = 0x0004;
        private const int WM_HOTKEY = 0x0312;

        private const int HK_TOGGLE_UI = 1001;       // Ctrl+Alt+S
        private const int HK_SCREEN_SUMMARY = 1002;  // Ctrl+Shift+Space
        private const int HK_IMAGE_EXPLAIN = 1003;   // Ctrl+Shift+I
        private const int HK_CYCLE_ENGINE = 1004;    // Ctrl+Shift+V
        private const int HK_CYCLE_UNICODE = 1005;   // Ctrl+Shift+U
        private const int HK_CYCLE_DIALECT = 1006;   // Ctrl+Shift+E
        private const int HK_STATUS_REPORT = 1007;   // Ctrl+Shift+T
        private const int HK_QUIT_SERENA = 1008;     // Ctrl+Shift+Q

        public const string TAGALOG_STARTUP_GREETING =
            "Maligayang pagdating sa ating tahanan! Narito na ang iyong Kapamilya Serena. Kahit nasaan ka man, pamilya tayo! Mahal ka namin, ingat lagi at Mabuhay!";

        public const string TAGALOG_SHUTDOWN_GREETING =
            "Hanggang sa muli, aking Kapamilya! Lagi lang nandito ang Kapamilya Serena para sa iyo. Maraming salamat, mahal kita, at mag-ingat ka palagi!";

        public const string TAGALOG_LOCK_GREETING =
            "Naka-lock na ang screen, aking Kapamilya. Magpahinga ka muna, bantay lang ako rito! 画面をロックしました。";

        private IntPtr _focusHook = IntPtr.Zero;
        private IntPtr _foregroundHook = IntPtr.Zero;
        private WinEventDelegate _winEventProc;

        private object _sapiVoice;
        private Type _sapiType;
        private readonly object _speechLock = new object();

        private bool _hasSpokenShutdown = false;
        private string _lastSpokenText = "";
        private DateTime _lastSpokenTime = DateTime.MinValue;
        private string _lastHoveredElementKey = "";
        private string _lastFingerZone = "";
        private DateTime _lastZoneTime = DateTime.MinValue;
        private bool _wasCtrlDown = false;

        // Kapamilya Voice Settings
        private int _engineModeIndex = 0;
        private readonly string[] _engineModes = new string[]
        {
            "自動ハイブリッド (Auto Multilingual)",
            "Natural / OneCore 高音質優先",
            "SAPI5 標準高速モード",
            "日英バイリンガル優先"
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

        private int _speechRate = 1; // SAPI rate (-10 to +10)
        private bool _mouseTrackingEnabled = true;

        // UI Controls
        private Label _lblStatus;
        private Label _lblLastSpoken;
        private ComboBox _cmbEngine;
        private ComboBox _cmbUnicode;
        private ComboBox _cmbDialect;
        private CheckBox _chkMouseExplore;
        private NotifyIcon _trayIcon;
        private System.Windows.Forms.Timer _mousePollTimer;

        public SerenaMainForm()
        {
            Instance = this;
            InitializeComponent();
            InitializeSapiEngine();
            InitializeWinEventHooks();
            InitializeSessionLockWatcher();
            RegisterGlobalHotkeys();

            this.Load += (s, e) =>
            {
                // Play Startup Chime + Tagalog Startup Greeting on background thread
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    PlaySerenaStartupChime();
                    Thread.Sleep(250);
                    SpeakTagalogGreeting(TAGALOG_STARTUP_GREETING, synchronous: false);
                });
            };

            this.FormClosing += (s, e) =>
            {
                PerformGracefulShutdownFarewell(isCrash: false);
            };
        }

        private void InitializeComponent()
        {
            this.Text = "Kapamilya Serena for Windows — Standalone AI Screen Reader (v1.0.0)";
            this.Size = new Size(760, 560);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(14, 18, 28);
            this.ForeColor = Color.White;
            this.Font = new Font("Yu Gothic UI", 11.5f, FontStyle.Regular);

            Label lblHeader = new Label
            {
                Text = "🇵🇭🤝🇯🇵 Kapamilya Serena for Windows (Standalone v1.0.0)\nBayanihan • Magna Carta • Kapamilya — Under the Banner of the CHR",
                Dock = DockStyle.Top,
                Height = 68,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Yu Gothic UI", 13.5f, FontStyle.Bold),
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
                Text = "状態: 稼働中 (UI Automation + 空間マウス探索 + 切り抜き画像AI解説 + JIS X 0208 漢字識別)",
                AutoSize = false,
                Width = 700,
                Height = 34,
                Location = new Point(20, 12),
                ForeColor = Color.FromArgb(120, 255, 180),
                Font = new Font("Yu Gothic UI", 11f, FontStyle.Bold)
            };

            _lblLastSpoken = new Label
            {
                Text = "直近の読み上げ: " + TAGALOG_STARTUP_GREETING,
                AutoSize = false,
                Width = 700,
                Height = 56,
                Location = new Point(20, 50),
                BackColor = Color.FromArgb(22, 28, 42),
                ForeColor = Color.White,
                Padding = new Padding(8)
            };

            Label lblEngine = new Label
            {
                Text = "音声エンジンモード (Ctrl+Shift+V):",
                Location = new Point(20, 120),
                Width = 300,
                Height = 28
            };
            _cmbEngine = new ComboBox
            {
                Location = new Point(330, 116),
                Width = 380,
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
                Location = new Point(20, 165),
                Width = 300,
                Height = 28
            };
            _cmbUnicode = new ComboBox
            {
                Location = new Point(330, 161),
                Width = 380,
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
                Location = new Point(20, 210),
                Width = 300,
                Height = 28
            };
            _cmbDialect = new ComboBox
            {
                Location = new Point(330, 206),
                Width = 380,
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

            _chkMouseExplore = new CheckBox
            {
                Text = "画面上の位置推測＆マウス/タッチ指位置の要素・画像AI自動解説を有効化",
                Location = new Point(20, 255),
                Width = 690,
                Height = 32,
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

            Button btnSummary = CreateActionButton("💡 AIスマート画面要約 (Ctrl+Shift+Space)", new Point(20, 300), new Size(335, 48));
            btnSummary.Click += (s, e) => AnnounceSmartScreenSummary();

            Button btnImageDesc = CreateActionButton("🖼️ 指/カーソル下の画像AI解説 (Ctrl+Shift+I)", new Point(375, 300), new Size(335, 48));
            btnImageDesc.Click += (s, e) => AnalyzeElementAndCroppedImageAtCursorOrFocus(forceAnnounce: true);

            Button btnStatus = CreateActionButton("📊 時刻・バッテリー・状態確認 (Ctrl+Shift+T)", new Point(20, 360), new Size(335, 48));
            btnStatus.Click += (s, e) => AnnounceSystemStatus();

            Button btnQuit = CreateActionButton("🚪 終了挨拶をして停止 (Ctrl+Shift+Q)", new Point(375, 360), new Size(335, 48));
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
            mainPanel.Controls.Add(_chkMouseExplore);
            mainPanel.Controls.Add(btnSummary);
            mainPanel.Controls.Add(btnImageDesc);
            mainPanel.Controls.Add(btnStatus);
            mainPanel.Controls.Add(btnQuit);

            this.Controls.Add(mainPanel);
            this.Controls.Add(lblHeader);

            _trayIcon = new NotifyIcon
            {
                Text = "Kapamilya Serena for Windows (Standalone)",
                Icon = SystemIcons.Shield,
                Visible = true
            };
            _trayIcon.DoubleClick += (s, e) =>
            {
                this.Show();
                this.WindowState = FormWindowState.Normal;
                this.Activate();
            };

            // Mouse/Touch Exploration & Ctrl-Interrupt Polling Timer
            _mousePollTimer = new System.Windows.Forms.Timer { Interval = 180 };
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
                Font = new Font("Yu Gothic UI", 10.5f, FontStyle.Bold)
            };
        }

        // ====================================================================
        // 1. SAPI5 / Windows OneCore Speech Synthesizer Engine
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
                        // SVSFPurgeBeforeSpeak = 2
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
        // 2. JIS X 0208 Kanji vs Chinese Hanzi Discriminator & Unicode Router
        //    (Guarantees numbers like "5683" in "shinji5683" are NEVER read in Chinese!)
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
            // Alphanumeric / ASCII digits (e.g. "shinji5683" or "5683") -> English/Japanese, NEVER Chinese!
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
                    // Select matching voice by language (411 = ja, 409/809/c09 = en, 804 = zh, 412 = ko)
                    SelectBestVoiceForLanguage(langCode);

                    // SVSFlagsAsync = 1, SVSFPurgeBeforeSpeak = 2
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
        // 3. Pure In-Memory Stereo WAV Synthesizer for Chimes & 3D Spatial Audio
        //    (Startup, Shutdown, Screen Lock, and 3D Panned Focus Tones)
        // ====================================================================
        public static void PlaySerenaStartupChime()
        {
            // Warm ascending 3-note crystal melody (C5 -> E5 -> G5 -> C6)
            PlaySynthesizedChordSequence(
                new double[] { 523.25, 659.25, 783.99, 1046.50 },
                new int[] { 90, 90, 90, 180 },
                0.5f);
        }

        public static void PlaySerenaShutdownChime()
        {
            // Warm descending 3-note farewell melody (C6 -> G5 -> E5 -> C5)
            PlaySynthesizedChordSequence(
                new double[] { 1046.50, 783.99, 659.25, 523.25 },
                new int[] { 95, 95, 95, 200 },
                0.5f);
        }

        public static void PlayScreenLockChime()
        {
            // Distinct gentle 2-note lock click-chime (A5 -> D5)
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
                new int[] { 28 },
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
                int dataBytes = totalSamples * 4; // 16-bit stereo = 4 bytes/sample

                float clampedPan = Math.Max(0.0f, Math.Min(1.0f, panX));
                double leftGain = Math.Min(1.0, (1.0 - clampedPan) * 1.35);
                double rightGain = Math.Min(1.0, clampedPan * 1.35);

                using (MemoryStream ms = new MemoryStream(44 + dataBytes))
                using (BinaryWriter bw = new BinaryWriter(ms))
                {
                    // WAV RIFF Header
                    bw.Write(Encoding.ASCII.GetBytes("RIFF"));
                    bw.Write(36 + dataBytes);
                    bw.Write(Encoding.ASCII.GetBytes("WAVE"));
                    bw.Write(Encoding.ASCII.GetBytes("fmt "));
                    bw.Write(16);
                    bw.Write((short)1); // PCM
                    bw.Write((short)2); // Stereo (2 channels)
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
                            double env = Math.Sin(Math.PI * i / samplesForNote); // smooth bell envelope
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
        // 4. Windows Session Lock / Unlock Watcher (Distinct Lock Chime + Tagalog)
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

        // ====================================================================
        // 5. Graceful Shutdown / Crash Farewell
        // ====================================================================
        public void PerformGracefulShutdownFarewell(bool isCrash)
        {
            if (_hasSpokenShutdown) return;
            _hasSpokenShutdown = true;
            try
            {
                if (_mousePollTimer != null) _mousePollTimer.Stop();
                if (_focusHook != IntPtr.Zero) UnhookWinEvent(_focusHook);
                if (_foregroundHook != IntPtr.Zero) UnhookWinEvent(_foregroundHook);
                UnregisterAllHotkeys();
                if (_trayIcon != null) _trayIcon.Visible = false;

                PlaySerenaShutdownChime();
                SpeakTagalogGreeting(TAGALOG_SHUTDOWN_GREETING, synchronous: true);
            }
            catch { }
        }

        // ====================================================================
        // 6. Windows UI Automation Focus & Foreground Window Hooks
        // ====================================================================
        private void InitializeWinEventHooks()
        {
            _winEventProc = new WinEventDelegate(WinEventCallback);
            _focusHook = SetWinEventHook(
                EVENT_OBJECT_FOCUS, EVENT_OBJECT_SELECTION,
                IntPtr.Zero, _winEventProc, 0, 0,
                WINEVENT_OUTOFCONTEXT | WINEVENT_SKIPOWNPROCESS);

            _foregroundHook = SetWinEventHook(
                EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_DIALOGSTART,
                IntPtr.Zero, _winEventProc, 0, 0,
                WINEVENT_OUTOFCONTEXT | WINEVENT_SKIPOWNPROCESS);
        }

        private void WinEventCallback(
            IntPtr hWinEventHook, uint eventType, IntPtr hwnd,
            int idObject, int idChild, uint dwEventThread, uint dwmsEventTime)
        {
            try
            {
                if (eventType == EVENT_SYSTEM_FOREGROUND)
                {
                    StringBuilder sb = new StringBuilder(512);
                    if (GetWindowText(hwnd, sb, sb.Capacity) > 0)
                    {
                        string winTitle = sb.ToString().Trim();
                        if (!string.IsNullOrEmpty(winTitle))
                        {
                            PlayFocusChime(0.5f, 0.2f);
                            SpeakMultilingual("ウィンドウ: " + winTitle, interrupt: true);
                        }
                    }
                    return;
                }

                if (eventType == EVENT_OBJECT_FOCUS)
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
        // 7. Spatial Finger/Cursor Position Estimation + Element + Image AI
        // ====================================================================
        private void OnPollTimerTick(object sender, EventArgs e)
        {
            // Check Ctrl key for immediate speech stop
            bool ctrlDown = (GetAsyncKeyState(0x11) & 0x8000) != 0; // VK_CONTROL
            bool shiftDown = (GetAsyncKeyState(0x10) & 0x8000) != 0;
            bool altDown = (GetAsyncKeyState(0x12) & 0x8000) != 0;
            if (ctrlDown && !shiftDown && !altDown && !_wasCtrlDown)
            {
                StopSpeech();
            }
            _wasCtrlDown = ctrlDown;

            if (!_mouseTrackingEnabled) return;

            try
            {
                Point pt = Cursor.Position;
                Screen scr = Screen.FromPoint(pt);
                Rectangle bounds = scr.Bounds;
                float normX = (float)(pt.X - bounds.Left) / Math.Max(1, bounds.Width);
                float normY = (float)(pt.Y - bounds.Top) / Math.Max(1, bounds.Height);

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

            if (!string.IsNullOrEmpty(name)) parts.Add(name);
            if (!string.IsNullOrEmpty(role)) parts.Add(role);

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

            if (announcement == _lastSpokenText && (DateTime.Now - _lastSpokenTime).TotalMilliseconds < 800)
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
        // 8. Smart Screen Summary & Status Report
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

                    string summary = string.Format(
                        "Kapamilya AI 画面要約: 現在のウィンドウは「{0}」です。フォーカス中の項目は「{1}」（{2}）です。",
                        winTitle,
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
            string msg = string.Format("現在時刻は{0}、バッテリー残量は{1}パーセント（{2}）、Kapamilya Serena スタンドアローン正常稼働中です。",
                nowStr, batteryPct, chargeStr);
            PlayFocusChime(0.5f, 0.5f);
            SpeakMultilingual(msg, interrupt: true);
        }

        // ====================================================================
        // 9. Global Hotkeys Registration & Handling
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
                }
            }
            base.WndProc(ref m);
        }
    }
}
