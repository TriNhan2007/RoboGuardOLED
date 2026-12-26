using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace RoboGuardOLED
{
    public static class TabCloser
    {
        private static readonly HashSet<string> NeverKillProcesses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "explorer", "dwm", "csrss", "winlogon", "lsass", "svchost", "taskmgr",
            "shellexperiencehost", "startmenuexperiencehost", "searchhost", "applicationframehost"
        };

        public static string CloseOffendingTab(ForegroundInfo fg, AppConfig config)
        {
            if (fg == null || fg.Hwnd == IntPtr.Zero || fg.IsOwnProcess)
                return "Chỉ cảnh báo (không có cửa sổ mục tiêu)";

            try
            {
                if (ScreenInspector.IsProtectedWorkWindow(fg))
                    return "Đã cảnh báo (giữ an toàn ứng dụng làm việc)";

                if (!fg.IsBrowser && !fg.IsMediaViewer && !fg.IsExplorerFolder &&
                    !fg.IsChatOrSocialApp && (config == null || !config.CloseNonBrowserWithAltF4))
                    return "Đã cảnh báo (giữ an toàn ứng dụng)";

                if (NativeMethods.IsIconic(fg.Hwnd))
                    NativeMethods.ShowWindow(fg.Hwnd, NativeMethods.SW_RESTORE);

                NativeMethods.SetForegroundWindow(fg.Hwnd);
                Thread.Sleep(40);
                ReleaseModifierKeys();

                if (fg.IsBrowser)
                {
                    SendKeyCombo(NativeMethods.VK_CONTROL, NativeMethods.VK_W);
                    return "Đã đóng tab trình duyệt (Ctrl+W)";
                }

                if (fg.IsExplorerFolder)
                {
                    SendKeyCombo(NativeMethods.VK_CONTROL, NativeMethods.VK_W);
                    Thread.Sleep(70);
                    if (NativeMethods.GetForegroundWindow() == fg.Hwnd)
                        NativeMethods.PostMessage(fg.Hwnd, NativeMethods.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                    return "Đã đóng thư mục nhạy cảm (Explorer)";
                }

                if (fg.IsChatOrSocialApp || fg.IsMediaViewer || (config != null && config.CloseNonBrowserWithAltF4))
                {
                    // Dismiss any fullscreen photo/video overlay (e.g. Telegram photo lightbox) first
                    SendSingleKey(NativeMethods.VK_ESCAPE);
                    Thread.Sleep(30);
                    SendKeyCombo(NativeMethods.VK_MENU, NativeMethods.VK_F4);
                    NativeMethods.PostMessage(fg.Hwnd, NativeMethods.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);

                    // Ensure stubborn apps that only minimize to tray (like Telegram) actually terminate
                    Thread.Sleep(130);
                    bool killed = TryKillOffendingApp(fg);
                    if (killed)
                        return string.Format("Đã tắt hẳn ứng dụng [{0}]", string.IsNullOrEmpty(fg.ProcessName) ? "App" : fg.ProcessName);

                    return fg.IsMediaViewer
                        ? "Đã đóng trình xem ảnh/video (Alt+F4)"
                        : string.Format("Đã đóng cửa sổ ứng dụng [{0}] (Alt+F4)", string.IsNullOrEmpty(fg.ProcessName) ? "App" : fg.ProcessName);
                }

                return "Đã cảnh báo";
            }
            catch (Exception ex) { return "Không thể đóng tab/app: " + ex.Message; }
        }

        private static bool TryKillOffendingApp(ForegroundInfo fg)
        {
            try
            {
                if (fg == null || fg.ProcessId <= 0 || fg.IsOwnProcess || fg.IsBrowser || fg.IsExplorerFolder)
                    return false;
                if (ScreenInspector.IsSafeProductivityProcess(fg.ProcessName) || NeverKillProcesses.Contains(fg.ProcessName ?? ""))
                    return false;

                using (Process proc = Process.GetProcessById(fg.ProcessId))
                {
                    if (proc != null && !proc.HasExited)
                    {
                        proc.Kill();
                        return true;
                    }
                }
            }
            catch { }
            return false;
        }

        private static void SendSingleKey(ushort keyVk)
        {
            var inputs = new NativeMethods.INPUT[]
            {
                CreateKeyInput(keyVk, false),
                CreateKeyInput(keyVk, true)
            };
            NativeMethods.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(NativeMethods.INPUT)));
        }

        private static void ReleaseModifierKeys()
        {
            ushort[] modifiers = new ushort[]
            {
                NativeMethods.VK_SHIFT, NativeMethods.VK_CONTROL, NativeMethods.VK_MENU,
                NativeMethods.VK_LWIN, NativeMethods.VK_RWIN
            };

            var inputs = new List<NativeMethods.INPUT>();
            foreach (ushort vk in modifiers)
            {
                if ((NativeMethods.GetAsyncKeyState(vk) & 0x8000) != 0)
                    inputs.Add(CreateKeyInput(vk, true));
            }

            if (inputs.Count > 0)
            {
                NativeMethods.SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf(typeof(NativeMethods.INPUT)));
                Thread.Sleep(15);
            }
        }

        private static void SendKeyCombo(ushort modifierVk, ushort keyVk)
        {
            var inputs = new NativeMethods.INPUT[]
            {
                CreateKeyInput(modifierVk, false),
                CreateKeyInput(keyVk, false),
                CreateKeyInput(keyVk, true),
                CreateKeyInput(modifierVk, true)
            };
            NativeMethods.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(NativeMethods.INPUT)));
        }

        private static NativeMethods.INPUT CreateKeyInput(ushort vk, bool keyUp)
        {
            return new NativeMethods.INPUT
            {
                type = NativeMethods.INPUT_KEYBOARD,
                u = new NativeMethods.InputUnion
                {
                    ki = new NativeMethods.KEYBDINPUT
                    {
                        wVk = vk, wScan = 0,
                        dwFlags = keyUp ? NativeMethods.KEYEVENTF_KEYUP : 0,
                        time = 0, dwExtraInfo = IntPtr.Zero
                    }
                }
            };
        }
    }
}
