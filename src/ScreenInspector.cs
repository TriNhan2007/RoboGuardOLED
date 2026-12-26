using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Forms;
using Windows.Foundation;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;

namespace RoboGuardOLED
{
    public class ForegroundInfo
    {
        public IntPtr Hwnd { get; set; }
        public int ProcessId { get; set; }
        public string ProcessName { get; set; }
        public string WindowTitle { get; set; }
        public string BrowserUrl { get; set; }
        public bool IsBrowser { get; set; }
        public bool IsMediaViewer { get; set; }
        public bool IsExplorerFolder { get; set; }
        public bool IsChatOrSocialApp { get; set; }
        public string WindowClassName { get; set; }
        public bool IsOwnProcess { get; set; }
        public bool IsFullScreen { get; set; }
        public bool IsBrowserInputFocused { get; set; }
        public bool EnterJustPressed { get; set; }
    }

    public static class NativeMethods
    {
        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("user32.dll", SetLastError = true)]
        public static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left, Top, Right, Bottom;
        }

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [StructLayout(LayoutKind.Sequential)]
        public struct LASTINPUTINFO
        {
            public uint cbSize;
            public uint dwTime;
        }

        [DllImport("user32.dll")]
        public static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

        [StructLayout(LayoutKind.Sequential)]
        public struct CURSORINFO
        {
            public int cbSize;
            public int flags;
            public IntPtr hCursor;
            public System.Drawing.Point ptScreenPos;
        }

        [DllImport("user32.dll")]
        public static extern bool GetCursorInfo(ref CURSORINFO pci);

        [DllImport("user32.dll")]
        public static extern int ShowCursor(bool bShow);

        [DllImport("user32.dll")]
        public static extern void mouse_event(uint dwFlags, int dx, int dy, uint dwData, UIntPtr dwExtraInfo);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SystemParametersInfo(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);

        [DllImport("user32.dll", SetLastError = true, EntryPoint = "SystemParametersInfo")]
        private static extern bool SystemParametersInfoGetBool(uint uiAction, uint uiParam, out bool pvParam, uint fWinIni);

        private const uint SPI_GETMOUSEVANISH = 0x1020;
        private const uint SPI_SETMOUSEVANISH = 0x1021;
        private static bool _hasSavedMouseVanish = false;
        private static bool _savedMouseVanishValue = false;

        public static void SetChatMouseVanishSuppressed(bool suppress)
        {
            try
            {
                if (suppress)
                {
                    if (!_hasSavedMouseVanish)
                    {
                        bool orig;
                        if (SystemParametersInfoGetBool(SPI_GETMOUSEVANISH, 0, out orig, 0))
                        {
                            _savedMouseVanishValue = orig;
                            _hasSavedMouseVanish = true;
                        }
                    }
                    SystemParametersInfo(SPI_SETMOUSEVANISH, 0, IntPtr.Zero, 0);
                }
                else if (_hasSavedMouseVanish)
                {
                    SystemParametersInfo(SPI_SETMOUSEVANISH, 0, _savedMouseVanishValue ? (IntPtr)1 : IntPtr.Zero, 0);
                    _hasSavedMouseVanish = false;
                }
            }
            catch { }
        }

        public static void EnsureCursorVisible()
        {
            try
            {
                var ci = new CURSORINFO();
                ci.cbSize = Marshal.SizeOf(typeof(CURSORINFO));
                if (GetCursorInfo(ref ci) && (ci.flags & 0x00000001) == 0)
                {
                    SystemParametersInfo(SPI_SETMOUSEVANISH, 0, IntPtr.Zero, 0);
                    ShowCursor(true);
                    mouse_event(0x0001, 2, 0, 0, UIntPtr.Zero);
                    mouse_event(0x0001, -2, 0, 0, UIntPtr.Zero);
                }
            }
            catch { }
        }

        public static void SendCtrlC()
        {
            try
            {
                INPUT[] inputs = new INPUT[6];
                inputs[0] = new INPUT { type = INPUT_KEYBOARD, u = new InputUnion { ki = new KEYBDINPUT { wVk = VK_SHIFT, dwFlags = KEYEVENTF_KEYUP } } };
                inputs[1] = new INPUT { type = INPUT_KEYBOARD, u = new InputUnion { ki = new KEYBDINPUT { wVk = VK_MENU, dwFlags = KEYEVENTF_KEYUP } } };
                inputs[2] = new INPUT { type = INPUT_KEYBOARD, u = new InputUnion { ki = new KEYBDINPUT { wVk = VK_CONTROL, dwFlags = 0 } } };
                inputs[3] = new INPUT { type = INPUT_KEYBOARD, u = new InputUnion { ki = new KEYBDINPUT { wVk = 0x43, dwFlags = 0 } } }; // 'C'
                inputs[4] = new INPUT { type = INPUT_KEYBOARD, u = new InputUnion { ki = new KEYBDINPUT { wVk = 0x43, dwFlags = KEYEVENTF_KEYUP } } };
                inputs[5] = new INPUT { type = INPUT_KEYBOARD, u = new InputUnion { ki = new KEYBDINPUT { wVk = VK_CONTROL, dwFlags = KEYEVENTF_KEYUP } } };
                SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(INPUT)));
            }
            catch { }
        }

        public static uint GetLastInputIdleMs()
        {
            try
            {
                var lii = new LASTINPUTINFO();
                lii.cbSize = (uint)Marshal.SizeOf(typeof(LASTINPUTINFO));
                if (GetLastInputInfo(ref lii))
                    return unchecked((uint)Environment.TickCount - lii.dwTime);
            }
            catch { }
            return 0;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct INPUT { public uint type; public InputUnion u; }

        [StructLayout(LayoutKind.Explicit)]
        public struct InputUnion
        {
            [FieldOffset(0)] public MOUSEINPUT mi;
            [FieldOffset(0)] public KEYBDINPUT ki;
            [FieldOffset(0)] public HARDWAREINPUT hi;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MOUSEINPUT
        {
            public int dx; public int dy; public uint mouseData;
            public uint dwFlags; public uint time; public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct KEYBDINPUT
        {
            public ushort wVk; public ushort wScan; public uint dwFlags;
            public uint time; public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct HARDWAREINPUT { public uint uMsg; public ushort wParamL; public ushort wParamH; }

        public const uint INPUT_KEYBOARD = 1;
        public const uint KEYEVENTF_KEYUP = 0x0002;
        public const ushort VK_CONTROL = 0x11;
        public const ushort VK_MENU = 0x12;
        public const ushort VK_SHIFT = 0x10;
        public const ushort VK_LWIN = 0x5B;
        public const ushort VK_RWIN = 0x5C;
        public const ushort VK_W = 0x57;
        public const ushort VK_F4 = 0x73;
        public const ushort VK_ESCAPE = 0x1B;
        public const uint WM_CLOSE = 0x0010;
        public const int SW_RESTORE = 9;
    }

    public class ScreenInspector : IDisposable
    {
        private static readonly HashSet<string> BrowserProcessNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "chrome", "msedge", "firefox", "brave", "opera", "opera_gx", "vivaldi",
            "browser", "coccoc", "chromium", "iexplore", "thorium", "arc", "waterfox", "zen"
        };

        private static readonly HashSet<string> MediaViewerNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "microsoft.photos", "photos", "vlc", "mpc-hc", "mpc-hc64",
            "potplayermini", "potplayermini64", "irfanview", "i_view64", "xnview", "xnviewmp",
            "faststone", "fsviewer", "honeyview", "bandiview", "nomacs", "quicklook",
            "wmplayer", "acdc", "acdsee", "kmplayer", "kmplayer64", "gom",
            "sumatrapdf", "acrord32", "acrobat", "foxitpdfreader", "cdisplayex"
        };

        private static readonly HashSet<string> ChatOrSocialAppNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "telegram", "unigram", "ayugram", "kotatogram", "discord", "zalo",
            "messenger", "whatsapp", "whatsapp.root", "viber", "line", "wechat",
            "kakaotalk", "tiktok", "instagram", "twitter", "reddit"
        };

        private static readonly HashSet<string> SafeProductivityProcesses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "devenv", "code", "antigravity", "cursor", "windsurf", "zed",
            "notepad", "notepad++", "winword", "excel", "powerpnt", "onenote",
            "cmd", "powershell", "pwsh", "powershell_ise", "windowsterminal", "wt", "conhost", "alacritty", "wezterm-gui",
            "rider64", "idea64", "pycharm64", "clion64", "webstorm64", "sublime_text",
            "obsidian", "acrobat", "acrord32", "foxitpdfreader", "sumatrapdf",
            "taskmgr", "calc", "mspaint", "snippingtool", "screenclippinghost", "roboguardguardian"
        };

        public static bool IsSafeProductivityProcess(string processName)
        {
            return !string.IsNullOrEmpty(processName) && SafeProductivityProcesses.Contains(processName);
        }

        public static bool IsRoboGuardCameraArena(ForegroundInfo fg)
        {
            if (fg == null) return false;
            string t = fg.WindowTitle ?? "";
            string u = fg.BrowserUrl ?? "";
            return t.IndexOf("RoboGuard Camera Arena", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   t.IndexOf("RoboGuard YouTube Music", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   t.IndexOf("127.0.0.1:", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   (u.StartsWith("http://127.0.0.1:", StringComparison.OrdinalIgnoreCase) &&
                    u.IndexOf("token=", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        public static bool IsProtectedWorkWindow(ForegroundInfo fg)
        {
            if (fg == null) return false;
            if (fg.IsOwnProcess || IsRoboGuardCameraArena(fg)) return true;
            if (fg.IsBrowser || fg.IsMediaViewer || fg.IsExplorerFolder || fg.IsChatOrSocialApp) return false;
            if (string.Equals(fg.ProcessName, "explorer", StringComparison.OrdinalIgnoreCase))
                return !fg.IsExplorerFolder;
            return IsSafeProductivityProcess(fg.ProcessName);
        }

        private static readonly HashSet<string> MeetingOrPresentationProcesses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "zoom", "teams", "ms-teams", "webexmta", "ciscowebex", "skype",
            "obs64", "obs32", "streamlabs obs",
            "powerpnt", "canva", "wpp", "keynote",
            "anydesk", "teamviewer", "ultraviewer", "parsec", "loom", "camtasia"
        };

        public static bool IsMeetingOrPresentationActive(ForegroundInfo fg)
        {
            if (fg == null || fg.IsOwnProcess) return false;
            if (fg.IsFullScreen) return true;

            string proc = fg.ProcessName ?? "";
            if (MeetingOrPresentationProcesses.Contains(proc)) return true;

            string title = (fg.WindowTitle ?? "").ToLowerInvariant();
            string url = (fg.BrowserUrl ?? "").ToLowerInvariant();
            string cls = fg.WindowClassName ?? "";

            if (string.Equals(cls, "screenClass", StringComparison.OrdinalIgnoreCase))
                return true;

            if (string.Equals(proc, "soffice.bin", StringComparison.OrdinalIgnoreCase) &&
                (title.Contains("impress") || title.Contains("slide") || title.Contains("presentation")))
                return true;

            if (string.Equals(proc, "discord", StringComparison.OrdinalIgnoreCase) &&
                (title.Contains("voice") || title.Contains("stage") || title.Contains("stream") || title.Contains("call")))
                return true;

            if (fg.IsBrowser || !string.IsNullOrEmpty(url) || !string.IsNullOrEmpty(title))
            {
                if (url.Contains("meet.google.com") || url.Contains("zoom.us") || url.Contains("teams.microsoft.com") ||
                    url.Contains("teams.live.com") || url.Contains("webex.com") || url.Contains("whereby.com") ||
                    url.Contains("canva.com") || url.Contains("docs.google.com/presentation") ||
                    url.Contains("powerpoint.office") || url.Contains("officeapps.live.com") ||
                    url.Contains("prezi.com") || url.Contains("pitch.com") || url.Contains("gamma.app") ||
                    url.Contains("slides.com") || url.Contains("figma.com/proto") || url.Contains("figma.com/slides") ||
                    url.Contains("figma.com/deck") || url.Contains("genial.ly") || url.Contains("mentimeter.com") || url.Contains("slido.com"))
                    return true;

                if (title.StartsWith("meet - ", StringComparison.Ordinal) ||
                    title.Contains("google meet") || title.Contains("zoom meeting") || title.Contains("microsoft teams") ||
                    title.Contains("canva") || title.Contains("powerpoint") || title.Contains("google slides") ||
                    title.Contains("trang trình bày") || title.Contains("trình chiếu") ||
                    title.Contains("slide show") || title.Contains("presenter view"))
                    return true;
            }
            return false;
        }

        private readonly OcrEngine _ocrEngine;
        private readonly int _ownPid;

        private DateTime _lastUrlCheckTime = DateTime.MinValue;
        private IntPtr _lastUrlHwnd = IntPtr.Zero;
        private string _lastUrlTitle = "";
        private string _cachedUrl = "";
        private string _prevObservedUrl = "";
        private IntPtr _prevFgHwnd = IntPtr.Zero;
        private DateTime _lastEnterSubmittedUtc = DateTime.MinValue;

        private Bitmap _captureBmp;
        private Bitmap _ocrBmp;
        private byte[] _ocrBytes;
        private readonly object _bufLock = new object();
        private int _cachedProcPid = -1;
        private string _cachedProcName = "";
        private int[] _prevFingerprint;
        private IntPtr _prevScanHwnd = IntPtr.Zero;
        private string _prevScanTitle = "";

        public string OcrLanguageTag { get; private set; }
        public bool IsOcrAvailable { get { return _ocrEngine != null; } }

        public ScreenInspector()
        {
            _ownPid = Process.GetCurrentProcess().Id;
            try
            {
                _ocrEngine = OcrEngine.TryCreateFromUserProfileLanguages();
                if (_ocrEngine == null)
                {
                    var langs = OcrEngine.AvailableRecognizerLanguages;
                    if (langs.Count > 0) _ocrEngine = OcrEngine.TryCreateFromLanguage(langs[0]);
                }
                OcrLanguageTag = _ocrEngine != null ? _ocrEngine.RecognizerLanguage.LanguageTag : "Unavailable";
            }
            catch { _ocrEngine = null; OcrLanguageTag = "Error"; }
        }

        public ForegroundInfo GetForegroundInfo(bool inspectBrowserUrl)
        {
            var info = new ForegroundInfo { ProcessName = "", WindowTitle = "", BrowserUrl = "" };
            IntPtr hwnd = NativeMethods.GetForegroundWindow();
            if (hwnd == IntPtr.Zero) return info;

            info.Hwnd = hwnd;
            uint pid;
            NativeMethods.GetWindowThreadProcessId(hwnd, out pid);
            info.ProcessId = (int)pid;
            info.IsOwnProcess = (info.ProcessId == _ownPid);

            var sb = new StringBuilder(512);
            NativeMethods.GetWindowText(hwnd, sb, sb.Capacity);
            info.WindowTitle = sb.ToString();

            if (info.ProcessId == _cachedProcPid && !string.IsNullOrEmpty(_cachedProcName))
            {
                info.ProcessName = _cachedProcName;
            }
            else
            {
                try
                {
                    using (var proc = Process.GetProcessById(info.ProcessId))
                        info.ProcessName = proc.ProcessName ?? "";
                    _cachedProcPid = info.ProcessId;
                    _cachedProcName = info.ProcessName;
                }
                catch { info.ProcessName = ""; }
            }

            info.IsBrowser = BrowserProcessNames.Contains(info.ProcessName);
            info.IsMediaViewer = MediaViewerNames.Contains(info.ProcessName);
            info.IsChatOrSocialApp = ChatOrSocialAppNames.Contains(info.ProcessName);

            var clsSb = new StringBuilder(128);
            NativeMethods.GetClassName(hwnd, clsSb, clsSb.Capacity);
            info.WindowClassName = clsSb.ToString();

            if (string.Equals(info.ProcessName, "explorer", StringComparison.OrdinalIgnoreCase))
            {
                info.IsExplorerFolder =
                    string.Equals(info.WindowClassName, "CabinetWClass", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(info.WindowClassName, "ExploreWClass", StringComparison.OrdinalIgnoreCase);
            }

            if (!info.IsOwnProcess &&
                !string.Equals(info.WindowClassName, "Progman", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(info.WindowClassName, "WorkerW", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(info.WindowClassName, "Shell_TrayWnd", StringComparison.OrdinalIgnoreCase) &&
                !NativeMethods.IsIconic(hwnd))
            {
                try
                {
                    NativeMethods.RECT r;
                    if (NativeMethods.GetWindowRect(hwnd, out r))
                    {
                        Rectangle scr = Screen.FromHandle(hwnd).Bounds;
                        int rw = r.Right - r.Left;
                        int rh = r.Bottom - r.Top;
                        if (rw >= scr.Width - 2 && rh >= scr.Height - 2 && r.Left <= scr.Left + 2 && r.Top <= scr.Top + 2)
                            info.IsFullScreen = true;
                    }
                }
                catch { }
            }

            if (hwnd != _prevFgHwnd)
            {
                _prevFgHwnd = hwnd;
                _lastEnterSubmittedUtc = DateTime.MinValue;
                _prevObservedUrl = "";
                // Discard any stale VK_RETURN pressed while a different app was focused
                try { NativeMethods.GetAsyncKeyState(0x0D); } catch { }
            }

            if (inspectBrowserUrl && info.IsBrowser && !info.IsOwnProcess)
            {
                try
                {
                    short ks = NativeMethods.GetAsyncKeyState(0x0D);
                    info.EnterJustPressed = (ks & 0x0001) != 0 || (ks & 0x8000) != 0;
                    if (info.EnterJustPressed) _lastEnterSubmittedUtc = DateTime.UtcNow;
                }
                catch { }

                uint idleMs = NativeMethods.GetLastInputIdleMs();
                info.IsBrowserInputFocused = idleMs < 2500 ? CheckBrowserInputFocused(info.ProcessId) : false;

                double urlThrottleMs = idleMs >= 3000 ? 4500.0 : 2500.0;
                bool windowChanged = (hwnd != _lastUrlHwnd) || !string.Equals(info.WindowTitle, _lastUrlTitle, StringComparison.Ordinal);
                if (windowChanged || info.EnterJustPressed || (DateTime.UtcNow - _lastUrlCheckTime).TotalMilliseconds >= urlThrottleMs)
                {
                    _cachedUrl = TryReadBrowserAddressBarShallow(hwnd);
                    _lastUrlHwnd = hwnd;
                    _lastUrlTitle = info.WindowTitle;
                    _lastUrlCheckTime = DateTime.UtcNow;
                }
                info.BrowserUrl = _cachedUrl;
            }
            return info;
        }

        public bool ShouldDeferScanUntilEnter(ForegroundInfo fg, AppConfig config)
        {
            if (config == null || !config.WaitForEnterBeforeClosing || fg == null || !fg.IsBrowser)
                return false;

            if (fg.EnterJustPressed)
            {
                _prevObservedUrl = fg.BrowserUrl ?? "";
                return false;
            }

            if ((DateTime.UtcNow - _lastEnterSubmittedUtc).TotalMilliseconds < 2500)
                return false;

            if (fg.IsBrowserInputFocused)
                return true;

            if (IsSearchHomeOrNewTabTitle(fg.WindowTitle))
                return true;

            string curUrl = fg.BrowserUrl ?? "";
            if (!string.IsNullOrEmpty(curUrl) && !string.Equals(curUrl, _prevObservedUrl, StringComparison.Ordinal))
            {
                _prevObservedUrl = curUrl;
                if (string.Equals(fg.WindowTitle, _lastUrlTitle, StringComparison.Ordinal))
                    return true;
            }

            return false;
        }

        public static bool IsSearchHomeOrNewTabTitle(string windowTitle)
        {
            if (string.IsNullOrWhiteSpace(windowTitle)) return true;
            string t = windowTitle.ToLowerInvariant().Replace("\u200B", "").Trim();
            t = System.Text.RegularExpressions.Regex.Replace(
                t,
                @"\s*[-–—]\s*((personal|work|profile\s*\d+|inprivate|incognito|ẩn danh)\s*[-–—]\s*)?(google chrome|microsoft\s*edge|cốc cốc|coc coc|brave|mozilla firefox|opera(\s*gx)?|vivaldi).*$",
                "").Trim();

            return t == "new tab" || t == "tab mới" || t == "mở tab mới" || t == "about:blank" ||
                   t == "google" || t == "bing" || t == "yahoo" || t == "duckduckgo" ||
                   t == "cốc cốc" || t == "coc coc" || t == "start page" || t == "trang mới";
        }

        private static bool CheckBrowserInputFocused(int browserPid)
        {
            try
            {
                AutomationElement focused = AutomationElement.FocusedElement;
                if (focused == null) return false;
                ControlType ct = focused.Current.ControlType;
                string name = focused.Current.Name ?? "";

                bool isSearchElementName =
                    name.IndexOf("address", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf("url", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf("omnibox", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf("search", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf("địa chỉ", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf("tìm kiếm", StringComparison.OrdinalIgnoreCase) >= 0;

                if (focused.Current.ProcessId != browserPid && !isSearchElementName)
                    return false;

                return ct == ControlType.Edit || ct == ControlType.ComboBox ||
                       ct == ControlType.ListItem || ct == ControlType.List || isSearchElementName;
            }
            catch { return false; }
        }

        private static string TryReadBrowserAddressBarShallow(IntPtr hwnd)
        {
            try
            {
                var root = AutomationElement.FromHandle(hwnd);
                if (root == null) return "";

                var walker = TreeWalker.ControlViewWalker;
                var queue = new Queue<KeyValuePair<AutomationElement, int>>();
                queue.Enqueue(new KeyValuePair<AutomationElement, int>(root, 0));

                int visited = 0;
                const int MaxVisited = 90;
                const int MaxDepth = 7;
                string fallback = "";

                while (queue.Count > 0 && visited < MaxVisited)
                {
                    var item = queue.Dequeue();
                    AutomationElement node = item.Key;
                    int depth = item.Value;
                    visited++;

                    ControlType ct = null;
                    string name = "";
                    try { ct = node.Current.ControlType; name = node.Current.Name ?? ""; }
                    catch { continue; }

                    if (ct == ControlType.Document) continue;

                    if (ct == ControlType.Edit)
                    {
                        bool looksLikeAddressBar =
                            name.IndexOf("address", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            name.IndexOf("url", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            name.IndexOf("địa chỉ", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            name.IndexOf("thanh", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            name.IndexOf("tìm kiếm", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            name.IndexOf("search or enter", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            name.IndexOf("search", StringComparison.OrdinalIgnoreCase) >= 0;

                        object patObj;
                        if (node.TryGetCurrentPattern(ValuePattern.Pattern, out patObj))
                        {
                            var vp = patObj as ValuePattern;
                            string val = vp != null ? (vp.Current.Value ?? "").Trim() : "";
                            if (!string.IsNullOrWhiteSpace(val))
                            {
                                if (looksLikeAddressBar) return val;
                                if (!val.Contains(" ") && (val.Contains(".") || val.StartsWith("http", StringComparison.OrdinalIgnoreCase)))
                                    fallback = val;
                                else if (string.IsNullOrEmpty(fallback) && (val.Contains(".") || val.Contains("http")))
                                    fallback = val;
                            }
                        }
                    }

                    if (depth < MaxDepth)
                    {
                        try
                        {
                            AutomationElement child = walker.GetFirstChild(node);
                            int childCount = 0;
                            while (child != null && childCount < 32)
                            {
                                queue.Enqueue(new KeyValuePair<AutomationElement, int>(child, depth + 1));
                                child = walker.GetNextSibling(child);
                                childCount++;
                            }
                        }
                        catch { }
                    }
                }
                return fallback;
            }
            catch { return ""; }
        }

        public Bitmap CaptureScreenReused(bool allMonitors, List<Rectangle> maskRectangles)
        {
            Rectangle bounds = allMonitors ? SystemInformation.VirtualScreen : Screen.PrimaryScreen.Bounds;
            if (bounds.Width <= 0 || bounds.Height <= 0)
                bounds = new Rectangle(0, 0, 1280, 720);

            if (_captureBmp == null || _captureBmp.Width != bounds.Width || _captureBmp.Height != bounds.Height)
            {
                if (_captureBmp != null) _captureBmp.Dispose();
                _captureBmp = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppArgb);
            }

            try
            {
                using (Graphics g = Graphics.FromImage(_captureBmp))
                {
                    g.CopyFromScreen(bounds.Left, bounds.Top, 0, 0, bounds.Size, CopyPixelOperation.SourceCopy);

                    if (maskRectangles != null && maskRectangles.Count > 0)
                    {
                        using (var brush = new SolidBrush(Color.Black))
                        {
                            for (int i = 0; i < maskRectangles.Count; i++)
                            {
                                Rectangle r = maskRectangles[i];
                                if (r.Width > 0 && r.Height > 0)
                                    g.FillRectangle(brush, r.Left - bounds.Left, r.Top - bounds.Top, r.Width, r.Height);
                            }
                        }
                    }
                }
                return _captureBmp;
            }
            catch
            {
                return null;
            }
        }

        public bool HasSignificantScreenChange(Bitmap bmp, ForegroundInfo fg)
        {
            if (bmp == null) return true;

            bool windowChanged = (fg == null) || (fg.Hwnd != _prevScanHwnd) ||
                !string.Equals(fg.WindowTitle, _prevScanTitle, StringComparison.Ordinal);

            const int cols = 20;
            const int rows = 12;
            const int count = cols * rows;
            int[] current = new int[count];

            BitmapData data = null;
            try
            {
                data = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                int stride = data.Stride;
                int stepX = Math.Max(1, bmp.Width / cols);
                int stepY = Math.Max(1, bmp.Height / rows);

                int idx = 0;
                for (int r = 0; r < rows; r++)
                {
                    int y = Math.Min(bmp.Height - 1, r * stepY + stepY / 2);
                    IntPtr rowPtr = IntPtr.Add(data.Scan0, y * stride);
                    for (int c = 0; c < cols; c++)
                    {
                        int x = Math.Min(bmp.Width - 1, c * stepX + stepX / 2);
                        current[idx++] = Marshal.ReadInt32(rowPtr, x * 4);
                    }
                }
            }
            catch { return true; }
            finally { if (data != null) bmp.UnlockBits(data); }

            if (windowChanged || _prevFingerprint == null || _prevFingerprint.Length != count)
            {
                _prevFingerprint = current;
                if (fg != null) { _prevScanHwnd = fg.Hwnd; _prevScanTitle = fg.WindowTitle ?? ""; }
                return true;
            }

            int diffPixels = 0;
            for (int i = 0; i < count; i++)
            {
                int p1 = _prevFingerprint[i];
                int p2 = current[i];
                int dr = Math.Abs(((p1 >> 16) & 0xFF) - ((p2 >> 16) & 0xFF));
                int dg = Math.Abs(((p1 >> 8) & 0xFF) - ((p2 >> 8) & 0xFF));
                int db = Math.Abs((p1 & 0xFF) - (p2 & 0xFF));
                if (dr + dg + db > 24) diffPixels++;
            }

            _prevFingerprint = current;
            return ((double)diffPixels / count) >= 0.015;
        }

        public void InvalidateFrameCache() { _prevFingerprint = null; }

        public void ReleaseTemporaryBuffers()
        {
            lock (_bufLock)
            {
                try { if (_captureBmp != null) { _captureBmp.Dispose(); _captureBmp = null; } } catch { }
                try { if (_ocrBmp != null) { _ocrBmp.Dispose(); _ocrBmp = null; } } catch { }
                _ocrBytes = null;
                _prevFingerprint = null;
            }
        }

        public string ExtractTextViaOcr(Bitmap screenshot)
        {
            if (_ocrEngine == null || screenshot == null) return "";

            Bitmap source = screenshot;
            try
            {
                const int maxDim = 1280;
                if (screenshot.Width > maxDim || screenshot.Height > maxDim)
                {
                    double scale = Math.Min((double)maxDim / screenshot.Width, (double)maxDim / screenshot.Height);
                    int w = Math.Max(1, (int)(screenshot.Width * scale));
                    int h = Math.Max(1, (int)(screenshot.Height * scale));

                    if (_ocrBmp == null || _ocrBmp.Width != w || _ocrBmp.Height != h)
                    {
                        if (_ocrBmp != null) _ocrBmp.Dispose();
                        _ocrBmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
                    }

                    using (var g = Graphics.FromImage(_ocrBmp))
                    {
                        g.InterpolationMode = InterpolationMode.Bilinear;
                        g.DrawImage(screenshot, 0, 0, w, h);
                    }
                    source = _ocrBmp;
                }

                int byteLen = source.Width * source.Height * 4;
                if (_ocrBytes == null || _ocrBytes.Length != byteLen) _ocrBytes = new byte[byteLen];

                var rect = new Rectangle(0, 0, source.Width, source.Height);
                BitmapData bmpData = source.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                try
                {
                    if (bmpData.Stride == source.Width * 4)
                    {
                        Marshal.Copy(bmpData.Scan0, _ocrBytes, 0, byteLen);
                    }
                    else
                    {
                        int rowBytes = source.Width * 4;
                        for (int y = 0; y < source.Height; y++)
                        {
                            IntPtr srcRow = IntPtr.Add(bmpData.Scan0, y * bmpData.Stride);
                            Marshal.Copy(srcRow, _ocrBytes, y * rowBytes, rowBytes);
                        }
                    }
                }
                finally { source.UnlockBits(bmpData); }

                using (var writer = new DataWriter())
                {
                    writer.WriteBytes(_ocrBytes);
                    IBuffer buffer = writer.DetachBuffer();
                    using (SoftwareBitmap sbmp = SoftwareBitmap.CreateCopyFromBuffer(
                        buffer, BitmapPixelFormat.Bgra8, source.Width, source.Height, BitmapAlphaMode.Ignore))
                    {
                        OcrResult result = AwaitWinRt(_ocrEngine.RecognizeAsync(sbmp));
                        if (result == null) return "";

                        var textBuilder = new StringBuilder(512);
                        for (int i = 0; i < result.Lines.Count; i++) textBuilder.AppendLine(result.Lines[i].Text);
                        return textBuilder.ToString();
                    }
                }
            }
            catch { return ""; }
        }

        private static T AwaitWinRt<T>(IAsyncOperation<T> operation)
        {
            using (var done = new ManualResetEventSlim(false))
            {
                Exception error = null;
                T result = default(T);
                operation.Completed = delegate(IAsyncOperation<T> asyncInfo, AsyncStatus asyncStatus)
                {
                    try
                    {
                        if (asyncStatus == AsyncStatus.Completed) result = asyncInfo.GetResults();
                        else if (asyncStatus == AsyncStatus.Error) error = asyncInfo.ErrorCode;
                    }
                    catch (Exception ex) { error = ex; }
                    finally { done.Set(); }
                };
                done.Wait(2500);
                if (error != null) throw error;
                return result;
            }
        }

        public void Dispose()
        {
            if (_captureBmp != null) { _captureBmp.Dispose(); _captureBmp = null; }
            if (_ocrBmp != null) { _ocrBmp.Dispose(); _ocrBmp = null; }
            _ocrBytes = null;
            _prevFingerprint = null;
        }
    }
}
