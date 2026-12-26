using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace RoboGuardOLED
{
    public sealed class LanguageTutorForm : Form
    {
        private readonly ComboBox _cboLang;
        private readonly NumericUpDown _nudAge;
        private readonly Label _lblAgeAdvice;
        private readonly RichTextBox _rtbLesson;
        private readonly TextBox _txtWrite;
        private readonly Label _lblScore;
        private readonly Action<string> _onSpeak;

        private readonly Dictionary<string, string[][]> _samples = new Dictionary<string, string[][]>(StringComparer.OrdinalIgnoreCase)
        {
            {
                "Nhật (Japanese)", new string[][]
                {
                    new string[] { "おはようございます", "Ohayou gozaimasu", "Chào buổi sáng (lịch sự)" },
                    new string[] { "ありがとうございます", "Arigatou gozaimasu", "Cảm ơn rất nhiều" },
                    new string[] { "今日も頑張ります！", "Kyou mo ganbarimasu!", "Hôm nay tôi cũng sẽ cố gắng!" },
                    new string[] { "水を飲みましょう", "Mizu o nomimashou", "Hãy uống nước nào" }
                }
            },
            {
                "Hàn (Korean)", new string[][]
                {
                    new string[] { "안녕하세요", "Annyeonghaseyo", "Xin chào" },
                    new string[] { "감사합니다", "Gamsahabnida", "Cảm ơn bạn" },
                    new string[] { "오늘도 파이팅!", "Oneuldo hwaiting!", "Hôm nay cũng cố lên nhé!" },
                    new string[] { "물 한 잔 마셔요", "Mul han jan masyeoyo", "Uống một ly nước nhé" }
                }
            },
            {
                "Anh (English)", new string[][]
                {
                    new string[] { "Stay focused and trust the process.", "Stay focused and trust the process.", "Giữ tập trung và tin vào hành trình." },
                    new string[] { "One small step every day changes everything.", "One small step...", "Mỗi bước nhỏ mỗi ngày đều tạo nên thay đổi lớn." },
                    new string[] { "Could you explain that more simply?", "Could you explain...", "Bạn giải thích đơn giản hơn được không?" }
                }
            },
            {
                "Trung (Chinese)", new string[][]
                {
                    new string[] { "你好！今天怎么样？", "Nǐ hǎo! Jīntiān zěnme yàng?", "Xin chào! Hôm nay thế nào?" },
                    new string[] { "加油，你可以的！", "Jiāyóu, nǐ kěyǐ de!", "Cố lên, bạn làm được mà!" },
                    new string[] { "谢谢你的帮助", "Xièxiè nǐ de bāngzhù", "Cảm ơn sự giúp đỡ của bạn" }
                }
            }
        };

        private int _sampleIdx = 0;

        public LanguageTutorForm(int initialAge, Action<string> onSpeak)
        {
            _onSpeak = onSpeak;
            Text = "🎓 Gia Sư Ngôn Ngữ AI (4 Kỹ Năng theo Độ Tuổi)";
            Size = new Size(760, 520);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(10, 14, 24);
            ForeColor = Color.White;

            var top = new Panel { Dock = DockStyle.Top, Height = 74, BackColor = Color.FromArgb(16, 23, 38), Padding = new Padding(12) };
            top.Controls.Add(new Label { Text = "Ngôn ngữ:", Location = new Point(12, 12), Size = new Size(70, 22), ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 9f, FontStyle.Bold) });
            _cboLang = new ComboBox { Location = new Point(84, 10), Width = 160, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Color.FromArgb(24, 34, 52), ForeColor = Color.White };
            foreach (var k in _samples.Keys) _cboLang.Items.Add(k);
            _cboLang.SelectedIndex = 0;
            _cboLang.SelectedIndexChanged += delegate { _sampleIdx = 0; LoadSkillLesson(); };

            top.Controls.Add(new Label { Text = "Độ tuổi của bạn:", Location = new Point(268, 12), Size = new Size(110, 22), ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 9f, FontStyle.Bold) });
            _nudAge = new NumericUpDown { Minimum = 6, Maximum = 90, Value = Math.Max(6, Math.Min(90, initialAge)), Location = new Point(382, 10), Width = 62, BackColor = Color.FromArgb(24, 34, 52), ForeColor = Color.White };
            _nudAge.ValueChanged += delegate { UpdateAgeAdvice(); };

            var btnBreathe = new Button
            {
                Text = "🌬 Thở sâu 4-4-6",
                Location = new Point(560, 8),
                Size = new Size(164, 28),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(6, 95, 70),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.6f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnBreathe.FlatAppearance.BorderSize = 0;
            btnBreathe.Click += delegate { new DeepBreatheForm().Show(); };

            _lblAgeAdvice = new Label { Location = new Point(12, 42), Size = new Size(720, 24), ForeColor = Color.FromArgb(52, 211, 153), Font = new Font("Segoe UI", 8.8f, FontStyle.Bold) };
            top.Controls.Add(_cboLang);
            top.Controls.Add(_nudAge);
            top.Controls.Add(btnBreathe);
            top.Controls.Add(_lblAgeAdvice);

            var tabs = new TabControl { Dock = DockStyle.Fill };
            _rtbLesson = new RichTextBox { Dock = DockStyle.Fill, ReadOnly = true, BackColor = Color.FromArgb(12, 18, 30), ForeColor = Color.White, Font = new Font("Segoe UI", 12f), BorderStyle = BorderStyle.None };

            var tpListen = new TabPage("🎧 Nghe") { BackColor = Color.FromArgb(10, 14, 24) };
            var btnListen = MakeBtn("🔊 Nghe mẫu câu hiện tại", Color.FromArgb(14, 165, 233));
            btnListen.Dock = DockStyle.Top; btnListen.Height = 38;
            btnListen.Click += delegate
            {
                string[] row = GetCurrentSample();
                if (_onSpeak != null) _onSpeak(row[0]);
                MessageBox.Show(this, "Đã đọc câu mẫu: " + row[0] + "\nPhát âm: " + row[1] + "\nNghĩa: " + row[2], "🎧 Luyện nghe");
            };
            var btnNext = MakeBtn("→ Câu tiếp theo", Color.FromArgb(16, 185, 129));
            btnNext.Dock = DockStyle.Bottom; btnNext.Height = 36;
            btnNext.Click += delegate { _sampleIdx++; LoadSkillLesson(); };
            tpListen.Controls.Add(_rtbLesson);
            tpListen.Controls.Add(btnListen);
            tpListen.Controls.Add(btnNext);

            var tpSpeak = new TabPage("🗣 Nói / Chat AI") { BackColor = Color.FromArgb(10, 14, 24) };
            var lblSpeak = new Label { Dock = DockStyle.Fill, ForeColor = Color.White, Font = new Font("Segoe UI", 10.5f), Padding = new Padding(16), Text = "Gợi ý luyện Nói (Shadowing + Chat AI):\n\n1. Đọc to câu mẫu ở tab Nghe 3 lần liên tiếp.\n2. Mở tab Chat Robot trên màn hình chính → chuyển ngôn ngữ sang Nhật/Hàn/Anh → bấm 'Nói Mic' để đối thoại trực tiếp với AI!\n3. AI sẽ trả lời kèm bản dịch tiếng Việt trong ngoặc ( ... ) để bạn hiểu ngay." };
            tpSpeak.Controls.Add(lblSpeak);

            var tpRead = new TabPage("📖 Đọc") { BackColor = Color.FromArgb(10, 14, 24) };
            var lblRead = new Label { Dock = DockStyle.Fill, ForeColor = Color.FromArgb(203, 213, 225), Font = new Font("Segoe UI", 10.5f), Padding = new Padding(16), Text = "Kỹ thuật luyện Đọc nhanh:\n\n• Với văn bản trên laptop, bôi đen đoạn khó rồi bấm phím tắt Ctrl+Shift+E (Gia sư AI) để dịch và giải thích từ vựng theo ngữ cảnh!\n• Tải file bài đọc PDF/TXT vào Chat Robot và bấm 'Đố vui ôn bài' để tự tạo 5 câu trắc nghiệm kiểm tra đọc hiểu." };
            tpRead.Controls.Add(lblRead);

            var tpWrite = new TabPage("✍ Viết") { BackColor = Color.FromArgb(10, 14, 24), Padding = new Padding(14) };
            _txtWrite = new TextBox { Dock = DockStyle.Top, Height = 90, Multiline = true, BackColor = Color.FromArgb(20, 28, 44), ForeColor = Color.White, Font = new Font("Segoe UI", 12f), BorderStyle = BorderStyle.FixedSingle };
            var btnCheck = MakeBtn("✓ Kiểm tra câu đã viết", Color.FromArgb(126, 34, 206));
            btnCheck.Dock = DockStyle.Top; btnCheck.Height = 36;
            _lblScore = new Label { Dock = DockStyle.Fill, ForeColor = Color.FromArgb(250, 204, 21), Font = new Font("Segoe UI", 10f, FontStyle.Bold), Padding = new Padding(8) };
            btnCheck.Click += delegate
            {
                string[] row = GetCurrentSample();
                string typed = (_txtWrite.Text ?? "").Trim();
                bool exact = string.Equals(typed, row[0].Trim(), StringComparison.OrdinalIgnoreCase);
                _lblScore.Text = exact
                    ? "🎉 Chính xác 100%! Xuất sắc!"
                    : string.Format("Hãy chép lại đúng câu mẫu:\n{0}\n({1})", row[0], row[1]);
                if (exact) SoundFx.PlayWin(); else SoundFx.PlayClick();
            };
            tpWrite.Controls.Add(_lblScore);
            tpWrite.Controls.Add(btnCheck);
            tpWrite.Controls.Add(_txtWrite);

            tabs.TabPages.AddRange(new TabPage[] { tpListen, tpSpeak, tpRead, tpWrite });
            Controls.Add(tabs);
            Controls.Add(top);

            UpdateAgeAdvice();
            LoadSkillLesson();
        }

        private string[] GetCurrentSample()
        {
            string[][] arr = _samples[_cboLang.Text];
            return arr[_sampleIdx % arr.Length];
        }

        private void UpdateAgeAdvice()
        {
            int age = (int)_nudAge.Value;
            if (age <= 12) _lblAgeAdvice.Text = "Phương pháp (Trẻ em 6–12t): Học qua hình ảnh, lặp lại vui nhộn 10 phút/ngày, nghe trước khi viết.";
            else if (age <= 18) _lblAgeAdvice.Text = "Phương pháp (Học sinh 13–18t): Flashcard + Shadowing 15–20 phút/ngày, kết hợp Anime/Nhạc & ngữ pháp cơ bản.";
            else if (age <= 30) _lblAgeAdvice.Text = "Phương pháp (Sinh viên/Đi làm 19–30t): Phản xạ giao tiếp thực tế 25 phút Pomodoro + viết nhật ký ngắn mỗi tối.";
            else _lblAgeAdvice.Text = "Phương pháp (Người trưởng thành 31+): Tập trung câu mẫu ứng dụng cao, học chậm chắc 15 phút đều đặn mỗi ngày.";
        }

        private void LoadSkillLesson()
        {
            string[] row = GetCurrentSample();
            _rtbLesson.Text = string.Format("\n   {0}\n\n   Phát âm: {1}\n\n   Nghĩa tiếng Việt: {2}", row[0], row[1], row[2]);
        }

        private static Button MakeBtn(string t, Color bg)
        {
            var b = new Button { Text = t, FlatStyle = FlatStyle.Flat, BackColor = bg, ForeColor = Color.White, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), Cursor = Cursors.Hand };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }
    }
}
