using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace RoboGuardOLED
{
    public class CuteAnimalItem
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Tagline { get; set; }
        public Color BgColor { get; set; }
        public Color AccentColor { get; set; }
    }

    public class CuteAnimalForm : Form
    {
        public static readonly CuteAnimalItem[] AnimalGallery = new CuteAnimalItem[]
        {
            new CuteAnimalItem { Id = 0, Name = "Bé Mèo Mướp", Tagline = "Meo meo! Hôm nay bạn ngầu lắm đó", BgColor = Color.FromArgb(30, 26, 38), AccentColor = Color.FromArgb(251, 191, 36) },
            new CuteAnimalItem { Id = 1, Name = "Bé Cún Corgi", Tagline = "Gâu gâu! Vẫy đuôi cổ vũ bạn nè", BgColor = Color.FromArgb(24, 30, 42), AccentColor = Color.FromArgb(249, 115, 22) },
            new CuteAnimalItem { Id = 2, Name = "Bé Thỏ Bông", Tagline = "Tai dài nghe lời bạn tâm sự nè", BgColor = Color.FromArgb(34, 22, 34), AccentColor = Color.FromArgb(244, 114, 182) },
            new CuteAnimalItem { Id = 3, Name = "Bé Gấu Trúc Panda", Tagline = "Chill một miếng trúc cùng mình nha", BgColor = Color.FromArgb(18, 32, 28), AccentColor = Color.FromArgb(52, 211, 153) },
            new CuteAnimalItem { Id = 4, Name = "Bé Capybara", Tagline = "Không có gì phải vội, cứ bình tĩnh", BgColor = Color.FromArgb(32, 27, 22), AccentColor = Color.FromArgb(245, 158, 11) },
            new CuteAnimalItem { Id = 5, Name = "Bé Cáo Tuyết", Tagline = "Thông minh và bản lĩnh nha bạn", BgColor = Color.FromArgb(36, 22, 24), AccentColor = Color.FromArgb(251, 146, 60) },
            new CuteAnimalItem { Id = 6, Name = "Bé Vịt Vàng", Tagline = "Quạc quạc! Cười lên một cái nào", BgColor = Color.FromArgb(22, 30, 40), AccentColor = Color.FromArgb(250, 204, 21) },
            new CuteAnimalItem { Id = 7, Name = "Bé Chim Cánh Cụt", Tagline = "Mát lạnh tâm trí, xóa tan mệt mỏi", BgColor = Color.FromArgb(16, 28, 42), AccentColor = Color.FromArgb(56, 189, 248) },
            new CuteAnimalItem { Id = 8, Name = "Bé Hamster Má Phúng", Tagline = "Tròn xoe đáng yêu, ăn hạt hướng dương", BgColor = Color.FromArgb(34, 28, 24), AccentColor = Color.FromArgb(253, 186, 116) },
            new CuteAnimalItem { Id = 9, Name = "Bé Gấu Koala", Tagline = "Ôm cành cây thư giãn siêu êm", BgColor = Color.FromArgb(22, 30, 32), AccentColor = Color.FromArgb(148, 163, 184) },
            new CuteAnimalItem { Id = 10, Name = "Bé Rái Cá Nhỏ", Tagline = "Nắm tay vượt qua mọi sóng gió nhé", BgColor = Color.FromArgb(20, 32, 38), AccentColor = Color.FromArgb(34, 211, 238) },
            new CuteAnimalItem { Id = 11, Name = "Bé Sóc Hạt Dẻ", Tagline = "Nhanh nhẹn, tỉnh táo, tràn đầy năng lượng", BgColor = Color.FromArgb(34, 24, 20), AccentColor = Color.FromArgb(217, 119, 6) }
        };

        private readonly Random _rng = new Random();
        private readonly string[] _photoFiles;
        private CuteAnimalItem _leftAnimal;
        private CuteAnimalItem _rightAnimal;
        private int _picksCount = 0;

        private readonly Panel _cardLeft;
        private readonly Panel _cardRight;
        private readonly PictureBox _picLeft;
        private readonly PictureBox _picRight;
        private readonly Label _lblLeftName;
        private readonly Label _lblRightName;
        private readonly Label _lblLeftTag;
        private readonly Label _lblRightTag;
        private readonly Label _lblQuestion;
        private readonly Label _lblHint;
        private readonly Label _lblFeedback;
        private readonly Button _btnClose;
        private readonly Button _btnDone;
        private bool _hoverLeft = false;
        private bool _hoverRight = false;

        public event Action<string> AnimalPicked;

        public CuteAnimalForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = Screen.PrimaryScreen.Bounds;
            WindowState = FormWindowState.Maximized;
            TopMost = true;
            KeyPreview = true;
            BackColor = Color.FromArgb(9, 13, 22);
            DoubleBuffered = true;
            _photoFiles = DiscoverCuteAnimalFiles();

            Paint += delegate(object s, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var pen = new Pen(Color.FromArgb(140, 244, 114, 182), 3f))
                    e.Graphics.DrawRectangle(pen, 2, 2, Width - 5, Height - 5);
            };

            _lblQuestion = new Label
            {
                Text = "✨ BẠN THẤY BÉ ĐỘNG VẬT NÀO DỄ THƯƠNG HƠN? ✨",
                ForeColor = Color.FromArgb(255, 241, 242),
                Font = new Font("Segoe UI", 22f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter
            };
            Controls.Add(_lblQuestion);

            _btnClose = new Button
            {
                Text = "✕ Đóng (ESC)",
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White,
                BackColor = Color.FromArgb(45, 32, 48),
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Size = new Size(124, 36),
                Cursor = Cursors.Hand
            };
            _btnClose.FlatAppearance.BorderColor = Color.FromArgb(244, 114, 182);
            _btnClose.FlatAppearance.BorderSize = 1;
            _btnClose.Click += delegate { SoundFx.PlayClick(); Close(); };
            Controls.Add(_btnClose);

            _lblHint = new Label
            {
                Text = "Click trực tiếp vào ảnh to (hoặc phím ← / →) để bình chọn & mở cặp thú cưng tiếp theo!",
                ForeColor = Color.FromArgb(148, 163, 184),
                Font = new Font("Segoe UI", 11f),
                TextAlign = ContentAlignment.MiddleCenter
            };
            Controls.Add(_lblHint);

            _cardLeft = CreateAnimalCard(out _picLeft, out _lblLeftName, out _lblLeftTag, true);
            _cardRight = CreateAnimalCard(out _picRight, out _lblRightName, out _lblRightTag, false);
            Controls.Add(_cardLeft);
            Controls.Add(_cardRight);

            _lblFeedback = new Label
            {
                Text = _photoFiles.Length > 0
                    ? string.Format("Kho {0} ảnh động vật dễ thương thật — Hít thở và thư giãn nhé!", _photoFiles.Length)
                    : "Kho ảnh động vật dễ thương — Hít thở và thư giãn nhé!",
                ForeColor = Color.FromArgb(52, 211, 153),
                Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter
            };
            Controls.Add(_lblFeedback);

            _btnDone = new Button
            {
                Text = "Thấy thoải mái rồi • Quay lại RoboGuard",
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(0, 184, 212),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Size = new Size(340, 42),
                Cursor = Cursors.Hand
            };
            _btnDone.FlatAppearance.BorderSize = 0;
            _btnDone.Click += delegate { SoundFx.PlayClick(); Close(); };
            Controls.Add(_btnDone);

            KeyDown += delegate(object s, KeyEventArgs ke)
            {
                if (ke.KeyCode == Keys.Escape) { SoundFx.PlayClick(); Close(); }
                else if (ke.KeyCode == Keys.Left || ke.KeyCode == Keys.A) OnPickAnimal(true);
                else if (ke.KeyCode == Keys.Right || ke.KeyCode == Keys.D) OnPickAnimal(false);
            };

            LayoutFullScreenCards();
            LoadNextPair();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_cardLeft != null && _cardRight != null) LayoutFullScreenCards();
        }

        private void LayoutFullScreenCards()
        {
            int w = Math.Max(680, ClientSize.Width);
            int h = Math.Max(480, ClientSize.Height);

            _lblQuestion.Bounds = new Rectangle(24, 16, w - 48, 44);
            _btnClose.Location = new Point(w - _btnClose.Width - 20, 18);
            _lblHint.Bounds = new Rectangle(24, 62, w - 48, 26);

            int topY = 98;
            int footerH = 104;
            int availH = Math.Max(260, h - topY - footerH);
            int sidePad = Math.Max(22, w / 36);
            int gap = Math.Max(18, w / 44);
            int cardW = (w - sidePad * 2 - gap) / 2;

            _cardLeft.Bounds = new Rectangle(sidePad, topY, cardW, availH);
            _cardRight.Bounds = new Rectangle(sidePad + cardW + gap, topY, cardW, availH);

            LayoutSingleCard(_cardLeft, _picLeft, _lblLeftName, _lblLeftTag);
            LayoutSingleCard(_cardRight, _picRight, _lblRightName, _lblRightTag);

            _lblFeedback.Bounds = new Rectangle(24, topY + availH + 10, w - 48, 30);
            _btnDone.Location = new Point((w - _btnDone.Width) / 2, topY + availH + 48);
        }

        private static void LayoutSingleCard(Panel card, PictureBox pic, Label lblName, Label lblTag)
        {
            int cw = card.ClientSize.Width;
            int ch = card.ClientSize.Height;
            int textArea = 74;
            pic.Bounds = new Rectangle(14, 14, Math.Max(120, cw - 28), Math.Max(120, ch - textArea - 18));
            lblName.Bounds = new Rectangle(12, ch - textArea + 2, cw - 24, 34);
            lblTag.Bounds = new Rectangle(12, ch - textArea + 36, cw - 24, 26);
        }

        private Panel CreateAnimalCard(
            out PictureBox pic, out Label lblName, out Label lblTag,
            bool isLeft)
        {
            var card = new Panel
            {
                BackColor = Color.FromArgb(20, 26, 38),
                Cursor = Cursors.Hand
            };

            card.Paint += delegate(object s, PaintEventArgs e)
            {
                bool hovered = isLeft ? _hoverLeft : _hoverRight;
                Color accent = isLeft ? (_leftAnimal != null ? _leftAnimal.AccentColor : Color.Cyan) : (_rightAnimal != null ? _rightAnimal.AccentColor : Color.HotPink);
                using (var pen = new Pen(Color.FromArgb(hovered ? 240 : 90, accent), hovered ? 4f : 2f))
                    e.Graphics.DrawRectangle(pen, 2, 2, card.Width - 5, card.Height - 5);
            };

            pic = new PictureBox
            {
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.FromArgb(12, 16, 26),
                Cursor = Cursors.Hand
            };
            card.Controls.Add(pic);

            lblName = new Label
            {
                Font = new Font("Segoe UI", 15f, FontStyle.Bold),
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand
            };
            card.Controls.Add(lblName);

            lblTag = new Label
            {
                Font = new Font("Segoe UI", 10.5f),
                ForeColor = Color.FromArgb(186, 230, 253),
                TextAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand
            };
            card.Controls.Add(lblTag);

            EventHandler enterH = delegate { if (isLeft) _hoverLeft = true; else _hoverRight = true; card.Invalidate(); };
            EventHandler leaveH = delegate { if (isLeft) _hoverLeft = false; else _hoverRight = false; card.Invalidate(); };
            EventHandler clickHandler = delegate { OnPickAnimal(isLeft); };
            card.MouseEnter += enterH; card.MouseLeave += leaveH; card.Click += clickHandler;
            pic.MouseEnter += enterH; pic.MouseLeave += leaveH; pic.Click += clickHandler;
            lblName.MouseEnter += enterH; lblName.MouseLeave += leaveH; lblName.Click += clickHandler;
            lblTag.MouseEnter += enterH; lblTag.MouseLeave += leaveH; lblTag.Click += clickHandler;

            return card;
        }

        private void OnPickAnimal(bool pickedLeft)
        {
            SoundFx.PlaySelect();
            CuteAnimalItem chosen = pickedLeft ? _leftAnimal : _rightAnimal;
            _picksCount++;
            _lblFeedback.Text = string.Format("♥ Bạn đã chọn {0}! (Tổng {1} lượt bình chọn — tâm trạng thật dễ chịu)", chosen.Name, _picksCount);
            if (AnimalPicked != null) AnimalPicked(chosen.Name);
            LoadNextPair();
        }

        public static string ResolveCuteAnimalsDirectory()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] candidates = new string[]
            {
                Path.Combine(baseDir, "assets", "cute_animals"),
                Path.Combine(baseDir, "RoboGuardOLED", "assets", "cute_animals"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "RoboGuardOLED", "assets", "cute_animals"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "OneDrive", "Desktop", "RoboGuardOLED", "assets", "cute_animals")
            };
            for (int i = 0; i < candidates.Length; i++)
            {
                try
                {
                    if (Directory.Exists(candidates[i])) return candidates[i];
                }
                catch { }
            }
            return null;
        }

        public static string[] DiscoverCuteAnimalFiles()
        {
            string dir = ResolveCuteAnimalsDirectory();
            if (string.IsNullOrEmpty(dir)) return new string[0];
            try
            {
                string[] all = Directory.GetFiles(dir);
                var valid = new List<string>(all.Length);
                for (int i = 0; i < all.Length; i++)
                {
                    string ext = Path.GetExtension(all[i]).ToLowerInvariant();
                    if (ext == ".jpg" || ext == ".jpeg" || ext == ".png" || ext == ".bmp")
                        valid.Add(all[i]);
                }
                return valid.ToArray();
            }
            catch { return new string[0]; }
        }

        private CuteAnimalItem BuildItemFromPhoto(string path)
        {
            string file = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
            if (file.StartsWith("cat"))
                return new CuteAnimalItem { Id = 0, Name = "Bé Mèo Cute", Tagline = "Meo meo! Ánh mắt tan chảy luôn nè", BgColor = Color.FromArgb(30, 26, 38), AccentColor = Color.FromArgb(251, 191, 36) };
            if (file.StartsWith("dog"))
                return new CuteAnimalItem { Id = 1, Name = "Bé Cún Đáng Yêu", Tagline = "Gâu gâu! Vẫy đuôi cổ vũ bạn nè", BgColor = Color.FromArgb(24, 30, 42), AccentColor = Color.FromArgb(249, 115, 22) };
            if (file.StartsWith("fox"))
                return new CuteAnimalItem { Id = 5, Name = "Bé Cáo Tinh Nghịch", Tagline = "Thông minh, nhanh nhẹn và siêu đáng yêu", BgColor = Color.FromArgb(36, 22, 24), AccentColor = Color.FromArgb(251, 146, 60) };
            if (file.StartsWith("duck"))
                return new CuteAnimalItem { Id = 6, Name = "Bé Vịt Tròn Xoe", Tagline = "Quạc quạc! Cười tươi lên một cái nào", BgColor = Color.FromArgb(22, 30, 40), AccentColor = Color.FromArgb(250, 204, 21) };
            return new CuteAnimalItem { Id = 4, Name = "Bé Thú Cưng Dễ Thương", Tagline = "Nhìn ngắm một chút cho nhẹ đầu nha!", BgColor = Color.FromArgb(22, 30, 36), AccentColor = Color.FromArgb(56, 189, 248) };
        }

        private static Bitmap LoadScaledPhoto(string path, int maxW, int maxH)
        {
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var raw = Image.FromStream(fs))
                {
                    double scale = Math.Min((double)maxW / raw.Width, (double)maxH / raw.Height);
                    int w = Math.Max(1, (int)(raw.Width * scale));
                    int h = Math.Max(1, (int)(raw.Height * scale));
                    var thumb = new Bitmap(w, h);
                    using (var g = Graphics.FromImage(thumb))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(raw, 0, 0, w, h);
                    }
                    return thumb;
                }
            }
            catch { return null; }
        }

        private void LoadNextPair()
        {
            if (_photoFiles != null && _photoFiles.Length >= 2)
            {
                int i1 = _rng.Next(_photoFiles.Length);
                int i2 = _rng.Next(_photoFiles.Length - 1);
                if (i2 >= i1) i2++;

                string p1 = _photoFiles[i1];
                string p2 = _photoFiles[i2];
                _leftAnimal = BuildItemFromPhoto(p1);
                _rightAnimal = BuildItemFromPhoto(p2);

                int targetW = Math.Max(640, _picLeft.Width);
                int targetH = Math.Max(460, _picLeft.Height);
                SetCardData(_cardLeft, _picLeft, _lblLeftName, _lblLeftTag, _leftAnimal, LoadScaledPhoto(p1, targetW, targetH));
                SetCardData(_cardRight, _picRight, _lblRightName, _lblRightTag, _rightAnimal, LoadScaledPhoto(p2, targetW, targetH));
                return;
            }

            int v1 = _rng.Next(AnimalGallery.Length);
            int v2 = _rng.Next(AnimalGallery.Length - 1);
            if (v2 >= v1) v2++;

            _leftAnimal = AnimalGallery[v1];
            _rightAnimal = AnimalGallery[v2];

            SetCardData(_cardLeft, _picLeft, _lblLeftName, _lblLeftTag, _leftAnimal, null);
            SetCardData(_cardRight, _picRight, _lblRightName, _lblRightTag, _rightAnimal, null);
        }

        private static void SetCardData(Panel card, PictureBox pic, Label lblName, Label lblTag, CuteAnimalItem item, Bitmap photo)
        {
            card.BackColor = item.BgColor;
            lblName.Text = item.Name;
            lblName.ForeColor = item.AccentColor;
            lblTag.Text = item.Tagline;

            Image old = pic.Image;
            pic.Image = photo != null ? photo : RenderAnimalPortrait(item.Id, Math.Max(360, pic.Width), Math.Max(300, pic.Height));
            if (old != null) old.Dispose();
            card.Invalidate();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (_picLeft != null && _picLeft.Image != null) { _picLeft.Image.Dispose(); _picLeft.Image = null; }
            if (_picRight != null && _picRight.Image != null) { _picRight.Image.Dispose(); _picRight.Image = null; }
            base.OnFormClosed(e);
        }

        // Ultra-lightweight procedural cute animal illustrations (zero external PNG file bloat!)
        public static Bitmap RenderAnimalPortrait(int animalId, int w, int h)
        {
            var bmp = new Bitmap(w, h);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                float cx = w / 2f;
                float cy = h / 2f + 10f;

                Color body = Color.FromArgb(245, 200, 140);
                Color innerEar = Color.FromArgb(244, 143, 177);
                Color muzzle = Color.FromArgb(255, 244, 230);

                switch (animalId)
                {
                    case 0: body = Color.FromArgb(251, 191, 36); break; // Cat
                    case 1: body = Color.FromArgb(234, 150, 74); break; // Corgi
                    case 2: body = Color.FromArgb(248, 250, 252); muzzle = Color.White; break; // Bunny
                    case 3: body = Color.FromArgb(248, 250, 252); innerEar = Color.FromArgb(30, 41, 59); break; // Panda
                    case 4: body = Color.FromArgb(180, 130, 90); muzzle = Color.FromArgb(146, 100, 68); break; // Capybara
                    case 5: body = Color.FromArgb(249, 115, 22); break; // Fox
                    case 6: body = Color.FromArgb(253, 224, 71); break; // Duck
                    case 7: body = Color.FromArgb(30, 58, 95); muzzle = Color.White; break; // Penguin
                    case 8: body = Color.FromArgb(245, 208, 169); break; // Hamster
                    case 9: body = Color.FromArgb(148, 163, 184); innerEar = Color.FromArgb(226, 232, 240); break; // Koala
                    case 10: body = Color.FromArgb(168, 128, 100); muzzle = Color.FromArgb(235, 214, 192); break; // Otter
                    case 11: body = Color.FromArgb(194, 108, 56); break; // Squirrel
                }

                // Draw Ears per species
                if (animalId == 2) // Long Bunny Ears
                {
                    DrawTiltEar(g, cx - 24, cy - 58, 22, 56, -12, body, innerEar);
                    DrawTiltEar(g, cx + 24, cy - 58, 22, 56, 12, body, innerEar);
                }
                else if (animalId == 0 || animalId == 5 || animalId == 1) // Pointed Cat/Fox/Corgi Ears
                {
                    DrawTriangleEar(g, cx - 36, cy - 28, -1, body, innerEar);
                    DrawTriangleEar(g, cx + 36, cy - 28, 1, body, innerEar);
                }
                else if (animalId == 3 || animalId == 9 || animalId == 8 || animalId == 10 || animalId == 4 || animalId == 11) // Round Ears
                {
                    Color earOuter = (animalId == 3) ? Color.FromArgb(30, 41, 59) : body;
                    float er = (animalId == 9) ? 24f : 17f;
                    using (var ob = new SolidBrush(earOuter))
                    using (var ib = new SolidBrush(innerEar))
                    {
                        g.FillEllipse(ob, cx - 48 - er / 2f, cy - 42 - er / 2f, er, er);
                        g.FillEllipse(ob, cx + 48 - er / 2f, cy - 42 - er / 2f, er, er);
                        g.FillEllipse(ib, cx - 48 - er * 0.28f, cy - 42 - er * 0.28f, er * 0.56f, er * 0.56f);
                        g.FillEllipse(ib, cx + 48 - er * 0.28f, cy - 42 - er * 0.28f, er * 0.56f, er * 0.56f);
                    }
                }
                else if (animalId == 6) // Duck tuft
                {
                    using (var br = new SolidBrush(body))
                        g.FillEllipse(br, cx - 8, cy - 58, 16, 18);
                }

                // Head
                float headW = (animalId == 4) ? 114f : 104f;
                float headH = (animalId == 4) ? 88f : 92f;
                using (var headBr = new SolidBrush(body))
                    g.FillEllipse(headBr, cx - headW / 2f, cy - headH / 2f, headW, headH);

                // Species face markings
                if (animalId == 7) // Penguin white face patch
                {
                    using (var wb = new SolidBrush(Color.White))
                        g.FillEllipse(wb, cx - 38, cy - 26, 76, 66);
                }
                else if (animalId == 3) // Panda eye patches
                {
                    using (var pb = new SolidBrush(Color.FromArgb(30, 41, 59)))
                    {
                        g.FillEllipse(pb, cx - 34, cy - 18, 24, 28);
                        g.FillEllipse(pb, cx + 10, cy - 18, 24, 28);
                    }
                }
                else if (animalId == 5 || animalId == 1) // Fox / Corgi white lower cheeks
                {
                    using (var wb = new SolidBrush(muzzle))
                        g.FillEllipse(wb, cx - 44, cy + 2, 88, 42);
                }
                else if (animalId == 4) // Capybara tangerine on head!
                {
                    using (var ob = new SolidBrush(Color.FromArgb(249, 115, 22)))
                    using (var leaf = new SolidBrush(Color.FromArgb(34, 197, 94)))
                    {
                        g.FillEllipse(ob, cx - 14, cy - headH / 2f - 18, 28, 24);
                        g.FillEllipse(leaf, cx - 2, cy - headH / 2f - 23, 12, 7);
                    }
                }

                // Big sparkling kawaii eyes
                Color eyeCol = (animalId == 3) ? Color.White : Color.FromArgb(24, 24, 32);
                foreach (int side in new int[] { -1, 1 })
                {
                    float ex = cx + side * 22f;
                    float ey = cy - 4f;
                    if (animalId == 4) // Chill capybara half-lidded cute eyes
                    {
                        using (var p = new Pen(Color.FromArgb(30, 20, 15), 3f))
                        {
                            p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                            g.DrawLine(p, ex - 8, ey, ex + 8, ey);
                        }
                    }
                    else
                    {
                        using (var eb = new SolidBrush(Color.FromArgb(24, 24, 32)))
                        using (var sp = new SolidBrush(Color.White))
                        {
                            g.FillEllipse(eb, ex - 7.5f, ey - 8.5f, 15f, 17f);
                            g.FillEllipse(sp, ex - 4f, ey - 5f, 5.5f, 5.5f);
                            g.FillEllipse(sp, ex + 1.5f, ey + 2f, 3f, 3f);
                        }
                    }
                }

                // Cute rosy cheeks
                using (var blush = new SolidBrush(Color.FromArgb(135, 244, 114, 182)))
                {
                    g.FillEllipse(blush, cx - 39, cy + 8, 16, 9);
                    g.FillEllipse(blush, cx + 23, cy + 8, 16, 9);
                }

                // Nose / Beak + Happy Mouth
                if (animalId == 6 || animalId == 7) // Duck / Penguin orange beak
                {
                    using (var bk = new SolidBrush(Color.FromArgb(249, 115, 22)))
                        g.FillEllipse(bk, cx - 14, cy + 6, 28, 14);
                }
                else
                {
                    if (animalId == 9) // Koala big oval nose
                    {
                        using (var nb = new SolidBrush(Color.FromArgb(51, 65, 85)))
                            g.FillEllipse(nb, cx - 9, cy + 2, 18, 22);
                    }
                    else
                    {
                        using (var nb = new SolidBrush(Color.FromArgb(40, 28, 30)))
                            g.FillEllipse(nb, cx - 6, cy + 6, 12, 8);
                    }

                    using (var mp = new Pen(Color.FromArgb(55, 35, 38), 2.3f))
                    {
                        mp.StartCap = LineCap.Round; mp.EndCap = LineCap.Round;
                        g.DrawArc(mp, cx - 10, cy + 12, 10, 8, 0, 180);
                        g.DrawArc(mp, cx, cy + 12, 10, 8, 0, 180);
                    }
                }

                // Cat / Hamster / Bunny whiskers
                if (animalId == 0 || animalId == 2 || animalId == 8)
                {
                    using (var wp = new Pen(Color.FromArgb(140, 148, 163, 184), 1.6f))
                    {
                        g.DrawLine(wp, cx - 36, cy + 10, cx - 54, cy + 6);
                        g.DrawLine(wp, cx - 36, cy + 16, cx - 54, cy + 18);
                        g.DrawLine(wp, cx + 36, cy + 10, cx + 54, cy + 6);
                        g.DrawLine(wp, cx + 36, cy + 16, cx + 54, cy + 18);
                    }
                }
            }
            return bmp;
        }

        private static void DrawTriangleEar(Graphics g, float bx, float by, int dir, Color outer, Color inner)
        {
            PointF[] pts = new PointF[]
            {
                new PointF(bx - 16 * dir, by),
                new PointF(bx + 12 * dir, by - 36),
                new PointF(bx + 18 * dir, by + 12)
            };
            PointF[] inPts = new PointF[]
            {
                new PointF(bx - 9 * dir, by + 1),
                new PointF(bx + 9 * dir, by - 24),
                new PointF(bx + 13 * dir, by + 8)
            };
            using (var ob = new SolidBrush(outer))
            using (var ib = new SolidBrush(inner))
            {
                g.FillPolygon(ob, pts);
                g.FillPolygon(ib, inPts);
            }
        }

        private static void DrawTiltEar(Graphics g, float x, float y, float w, float h, float angle, Color outer, Color inner)
        {
            var st = g.Save();
            g.TranslateTransform(x, y);
            g.RotateTransform(angle);
            using (var ob = new SolidBrush(outer))
            using (var ib = new SolidBrush(inner))
            {
                g.FillEllipse(ob, -w / 2f, -h / 2f, w, h);
                g.FillEllipse(ib, -w * 0.28f, -h * 0.34f, w * 0.56f, h * 0.68f);
            }
            g.Restore(st);
        }
    }
}
