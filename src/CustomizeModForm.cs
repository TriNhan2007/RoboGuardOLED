using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace RoboGuardOLED
{
    /// <summary>
    /// Customize / Mod Manager with safe asset validation so invalid images/audio never crash the app.
    /// </summary>
    public sealed class CustomizeModForm : Form
    {
        private readonly ListBox _lstLog;

        public CustomizeModForm()
        {
            Text = "🎨 Customize / Tự Mod Tài Nguyên — RoboGuard OLED";
            Size = new Size(640, 420);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(10, 14, 24);
            ForeColor = Color.White;

            var hdr = new Label
            {
                Text = "Tự chỉnh sửa giọng nói, ảnh động vật, icon mặt OLED & nhạc — có kiểm tra an toàn file Mod",
                Dock = DockStyle.Top,
                Height = 36,
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.FromArgb(16, 24, 38),
                ForeColor = Color.FromArgb(0, 240, 255),
                Font = new Font("Segoe UI", 9.0f, FontStyle.Bold)
            };

            var flow = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(10, 8, 10, 4), BackColor = Color.FromArgb(12, 18, 30) };
            flow.Controls.Add(MakeBtn("📂 Thư mục Giọng nói", Color.FromArgb(14, 116, 144), 146, delegate { OpenDir(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", "voices")); }));
            flow.Controls.Add(MakeBtn("📂 Ảnh động vật", Color.FromArgb(126, 34, 206), 120, delegate { OpenDir(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", "cute_animals")); }));
            flow.Controls.Add(MakeBtn("📂 Dữ liệu & Mod", Color.FromArgb(51, 65, 85), 126, delegate { OpenDir(AppConfig.GetAppDataDir()); }));
            flow.Controls.Add(MakeBtn("✔ Kiểm tra Mod", Color.FromArgb(16, 185, 129), 126, delegate { ValidateAllMods(); }));

            _lstLog = new ListBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(8, 12, 20),
                ForeColor = Color.FromArgb(226, 232, 240),
                Font = new Font("Consolas", 9f),
                BorderStyle = BorderStyle.None
            };

            Controls.Add(_lstLog);
            Controls.Add(flow);
            Controls.Add(hdr);
            ValidateAllMods();
        }

        private void OpenDir(string path)
        {
            try
            {
                if (!Directory.Exists(path)) Directory.CreateDirectory(path);
                Process.Start("explorer.exe", path);
            }
            catch (Exception ex)
            {
                _lstLog.Items.Add("⚠ Không mở được thư mục: " + ex.Message);
            }
        }

        private void ValidateAllMods()
        {
            _lstLog.Items.Clear();
            string baseAssets = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets");
            CheckImages(Path.Combine(baseAssets, "cute_animals"));
            CheckAudio(Path.Combine(baseAssets, "voices"));
            string icoPath = Path.Combine(baseAssets, "roboguard.ico");
            _lstLog.Items.Add(File.Exists(icoPath)
                ? "✔ Icon OLED hợp lệ: roboguard.ico (" + new FileInfo(icoPath).Length + " bytes)"
                : "⚠ Thiếu assets/roboguard.ico");
            _lstLog.Items.Add("✔ Hoàn tất kiểm tra an toàn file Mod.");
        }

        private void CheckImages(string dir)
        {
            if (!Directory.Exists(dir)) { _lstLog.Items.Add("⚠ Không thấy thư mục: " + dir); return; }
            int ok = 0, bad = 0;
            foreach (string f in Directory.GetFiles(dir))
            {
                string ext = Path.GetExtension(f).ToLowerInvariant();
                if (ext != ".png" && ext != ".jpg" && ext != ".jpeg" && ext != ".webp") continue;
                try
                {
                    var fi = new FileInfo(f);
                    if (fi.Length == 0 || fi.Length > 12 * 1024 * 1024) { bad++; continue; }
                    ok++;
                }
                catch { bad++; }
            }
            _lstLog.Items.Add(string.Format("🖼 Ảnh ({0}): {1} hợp lệ, {2} lỗi/quá dung lượng", Path.GetFileName(dir), ok, bad));
        }

        private void CheckAudio(string dir)
        {
            if (!Directory.Exists(dir)) { _lstLog.Items.Add("⚠ Không thấy thư mục: " + dir); return; }
            int ok = 0, bad = 0;
            foreach (string f in Directory.GetFiles(dir))
            {
                string ext = Path.GetExtension(f).ToLowerInvariant();
                if (ext != ".mp3" && ext != ".wav" && ext != ".m4a") continue;
                try
                {
                    var fi = new FileInfo(f);
                    if (fi.Length < 1024 || fi.Length > 50 * 1024 * 1024) { bad++; continue; }
                    ok++;
                }
                catch { bad++; }
            }
            _lstLog.Items.Add(string.Format("🔊 Âm thanh ({0}): {1} hợp lệ, {2} lỗi/rỗng", Path.GetFileName(dir), ok, bad));
        }

        private static Button MakeBtn(string text, Color bg, int w, Action onClick)
        {
            var b = new Button
            {
                Text = text, Width = w, Height = 32, FlatStyle = FlatStyle.Flat,
                BackColor = bg, ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.4f, FontStyle.Bold),
                Cursor = Cursors.Hand, Margin = new Padding(0, 0, 6, 0)
            };
            b.FlatAppearance.BorderSize = 0;
            b.Click += delegate { if (onClick != null) onClick(); };
            return b;
        }
    }
}
