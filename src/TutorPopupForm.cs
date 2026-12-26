using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace RoboGuardOLED
{
    public class TutorPopupForm : Form
    {
        private readonly Label _lblHeader;
        private readonly TextBox _txtSourcePreview;
        private readonly RichTextBox _rtbAnswer;
        private readonly Button _btnNextHint;
        private readonly Button _btnReadAloud;
        private readonly Button _btnOpenChat;
        private readonly Button _btnClose;
        private string _latestAnswer = "";
        private string _lang = "vi";

        public event Action NextHintRequested;
        public event Action<string> ReadAloudRequested;
        public event Action OpenInChatRequested;

        public TutorPopupForm(string lang, string sourceLabel, string sourcePreview)
        {
            _lang = AppL10n.NormalizeCode(lang);
            Text = AppL10n.T(_lang, "tutor_popup_title");
            Size = new Size(490, 360);
            MinimumSize = new Size(380, 260);
            StartPosition = FormStartPosition.Manual;
            Rectangle wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            int px = Math.Max(wa.Left + 10, Math.Min(Cursor.Position.X + 12, wa.Right - Width - 12));
            int py = Math.Max(wa.Top + 10, Math.Min(Cursor.Position.Y + 12, wa.Bottom - Height - 12));
            Location = new Point(px, py);

            TopMost = true;
            FormBorderStyle = FormBorderStyle.SizableToolWindow;
            BackColor = Color.FromArgb(14, 17, 24);
            ForeColor = Color.FromArgb(241, 245, 249);
            Font = new Font("Segoe UI", 9.4f);

            _lblHeader = new Label
            {
                Text = sourceLabel,
                Dock = DockStyle.Top,
                Height = 28,
                BackColor = Color.FromArgb(20, 28, 42),
                ForeColor = Color.FromArgb(0, 240, 255),
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 10, 0),
                UseMnemonic = false
            };

            _txtSourcePreview = new TextBox
            {
                Dock = DockStyle.Top,
                Multiline = true,
                ReadOnly = true,
                Height = 54,
                BackColor = Color.FromArgb(22, 29, 44),
                ForeColor = Color.FromArgb(148, 163, 184),
                BorderStyle = BorderStyle.FixedSingle,
                ScrollBars = ScrollBars.Vertical,
                Text = sourcePreview ?? ""
            };

            _rtbAnswer = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BackColor = Color.FromArgb(10, 14, 22),
                ForeColor = Color.FromArgb(241, 245, 249),
                Font = new Font("Segoe UI", 10f),
                BorderStyle = BorderStyle.None,
                Text = _lang == "en" ? "Analyzing with AI Tutor..."
                     : (_lang == "ja" ? "AI家庭教師が解析中..."
                     : (_lang == "ko" ? "AI 튜터가 분석 중..."
                     : (_lang == "zh" ? "AI 导师正在解析..."
                     : (_lang == "de" ? "KI-Tutor analysiert..."
                     : (_lang == "fr" ? "Le tuteur IA analyse..."
                     : (_lang == "es" ? "El tutor IA está analizando..."
                     : "Gia sư AI đang đọc & phân tích nội dung..."))))))
            };

            var bottom = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 42,
                BackColor = Color.FromArgb(20, 26, 38),
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(8, 6, 8, 4)
            };

            _btnNextHint = MakeBtn(
                _lang == "en" ? "Next Hint" : (_lang == "ja" ? "次のヒント" : (_lang == "ko" ? "다음 힌트" : (_lang == "zh" ? "下一步提示" : (_lang == "de" ? "Nächster Tipp" : (_lang == "fr" ? "Indice suivant" : (_lang == "es" ? "Siguiente pista" : "Gợi ý tiếp")))))),
                Color.FromArgb(124, 58, 237), 112);
            _btnNextHint.Enabled = false;
            _btnNextHint.Click += delegate
            {
                _btnNextHint.Enabled = false;
                if (NextHintRequested != null) NextHintRequested();
            };

            _btnReadAloud = MakeBtn(
                _lang == "en" ? "Speak" : (_lang == "ja" ? "読み上げ" : (_lang == "ko" ? "읽기" : (_lang == "zh" ? "朗读" : (_lang == "de" ? "Vorlesen" : (_lang == "fr" ? "Lire" : (_lang == "es" ? "Leer" : "Đọc to")))))),
                Color.FromArgb(14, 116, 144), 86);
            _btnReadAloud.Enabled = false;
            _btnReadAloud.Click += delegate { if (ReadAloudRequested != null && !string.IsNullOrEmpty(_latestAnswer)) ReadAloudRequested(_latestAnswer); };

            _btnOpenChat = MakeBtn(
                _lang == "en" ? "Open Chat" : (_lang == "ja" ? "チャットへ" : (_lang == "ko" ? "채팅 열기" : (_lang == "zh" ? "打开对话" : (_lang == "de" ? "Zum Chat" : (_lang == "fr" ? "Ouvrir Chat" : (_lang == "es" ? "Abrir Chat" : "Vào Chat")))))),
                Color.FromArgb(0, 184, 212), 104);
            _btnOpenChat.Click += delegate { if (OpenInChatRequested != null) OpenInChatRequested(); Close(); };

            _btnClose = MakeBtn(AppL10n.T(_lang, "btn_close"), Color.FromArgb(71, 85, 105), 84);
            _btnClose.Click += delegate { Close(); };

            bottom.Controls.Add(_btnNextHint);
            bottom.Controls.Add(_btnReadAloud);
            bottom.Controls.Add(_btnOpenChat);
            bottom.Controls.Add(_btnClose);

            Controls.Add(_rtbAnswer);
            Controls.Add(_txtSourcePreview);
            Controls.Add(_lblHeader);
            Controls.Add(bottom);
        }

        private static Button MakeBtn(string text, Color bg, int w)
        {
            var b = new Button
            {
                Text = text, Width = w, Height = 29, FlatStyle = FlatStyle.Flat,
                BackColor = bg, ForeColor = Color.White, Font = new Font("Segoe UI", 8.6f, FontStyle.Bold),
                Margin = new Padding(0, 0, 6, 0), Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 1;
            return b;
        }

        public void SetAnswer(string answerText, Color accentColor)
        {
            if (IsDisposed) return;
            _latestAnswer = answerText ?? "";
            _rtbAnswer.Clear();
            _rtbAnswer.SelectionColor = accentColor;
            _rtbAnswer.SelectionFont = new Font("Segoe UI", 10f, FontStyle.Regular);
            _rtbAnswer.AppendText(_latestAnswer);
            _btnNextHint.Enabled = true;
            _btnReadAloud.Enabled = !string.IsNullOrWhiteSpace(_latestAnswer);
        }
    }

    public class JournalHistoryForm : Form
    {
        private readonly ListView _list;
        private readonly TextBox _txtDetail;
        private readonly TextBox _txtFilter;
        private readonly List<JournalEntry> _allEntries;
        private readonly List<JournalEntry> _filtered = new List<JournalEntry>();
        private readonly string _lang;

        public JournalHistoryForm(RecoveryData data, string lang, string focusDateKey = null)
        {
            _lang = AppL10n.NormalizeCode(lang);
            _allEntries = data != null && data.Entries != null
                ? new List<JournalEntry>(data.Entries)
                : new List<JournalEntry>();
            _allEntries.Sort(delegate(JournalEntry a, JournalEntry b)
            {
                return string.Compare(b.DateKey ?? "", a.DateKey ?? "", StringComparison.Ordinal);
            });

            Text = _lang == "en" ? "Saved Journal History (RoboGuard OLED)"
                 : (_lang == "ja" ? "保存済み日記の履歴 (RoboGuard OLED)"
                 : (_lang == "ko" ? "저장된 일기 기록 (RoboGuard OLED)"
                 : (_lang == "zh" ? "已保存的日记记录 (RoboGuard OLED)"
                 : (_lang == "de" ? "Gespeichertes Tagebuch (RoboGuard OLED)"
                 : (_lang == "fr" ? "Historique du Journal (RoboGuard OLED)"
                 : (_lang == "es" ? "Historial del Diario (RoboGuard OLED)"
                 : "Xem lại Nhật ký đã lưu (RoboGuard OLED)"))))));
            Size = new Size(760, 500);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(14, 17, 24);
            ForeColor = Color.FromArgb(241, 245, 249);
            Font = new Font("Segoe UI", 9.3f);

            var topBar = new Panel { Dock = DockStyle.Top, Height = 40, BackColor = Color.FromArgb(22, 27, 38), Padding = new Padding(10, 7, 10, 6) };
            var lblSearch = new Label
            {
                Text = _lang == "vi" ? "Tìm theo ngày/tâm trạng/ghi chú:" : "🔍 Filter:",
                Dock = DockStyle.Left, Width = 210, TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Color.FromArgb(148, 163, 184), UseMnemonic = false
            };
            _txtFilter = new TextBox { Dock = DockStyle.Fill, BackColor = Color.FromArgb(33, 41, 56), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            _txtFilter.TextChanged += delegate { PopulateList(null); };
            topBar.Controls.Add(_txtFilter);
            topBar.Controls.Add(lblSearch);

            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterDistance = 230,
                BackColor = Color.FromArgb(14, 17, 24)
            };

            _list = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                BackColor = Color.FromArgb(20, 26, 38),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            _list.Columns.Add(_lang == "en" ? "Date" : "Ngày", 105);
            _list.Columns.Add(_lang == "en" ? "Status" : "Trạng thái", 110);
            _list.Columns.Add(_lang == "en" ? "Mood" : "Tâm trạng", 130);
            _list.Columns.Add(_lang == "en" ? "Trigger" : "Tác nhân", 130);
            _list.Columns.Add(_lang == "en" ? "Quests / Boss" : "Nhiệm vụ / Boss", 125);
            _list.Columns.Add(_lang == "en" ? "Note Preview" : "Tóm tắt ghi chú", 220);
            _list.SelectedIndexChanged += delegate { ShowSelectedEntryDetail(); };

            _txtDetail = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(12, 16, 26),
                ForeColor = Color.FromArgb(241, 245, 249),
                Font = new Font("Segoe UI", 10f),
                BorderStyle = BorderStyle.FixedSingle
            };

            split.Panel1.Controls.Add(_list);
            split.Panel2.Controls.Add(_txtDetail);

            Controls.Add(split);
            Controls.Add(topBar);
            PopulateList(focusDateKey);
        }

        private void PopulateList(string selectDateKey)
        {
            string q = (_txtFilter.Text ?? "").Trim().ToLowerInvariant();
            _list.Items.Clear();
            _filtered.Clear();

            int selectIdx = -1;
            for (int i = 0; i < _allEntries.Count; i++)
            {
                JournalEntry e = _allEntries[i];
                string hay = ((e.DateKey ?? "") + " " + (e.Mood ?? "") + " " + (e.TriggerTag ?? "") + " " + (e.Note ?? "")).ToLowerInvariant();
                if (!string.IsNullOrEmpty(q) && !hay.Contains(q)) continue;

                _filtered.Add(e);
                string status = e.IsCleanDay
                    ? (_lang == "en" ? "Clean Day" : "Ngày sạch")
                    : (_lang == "en" ? "Slip" : "Lỡ trượt chân");
                int qCount = e.CompletedQuests != null ? e.CompletedQuests.Count : 0;
                string preview = (e.Note ?? "").Replace("\r", " ").Replace("\n", " ");
                if (preview.Length > 48) preview = preview.Substring(0, 45) + "...";

                var item = new ListViewItem(e.DateKey ?? "");
                item.SubItems.Add(status);
                item.SubItems.Add(e.Mood ?? "");
                item.SubItems.Add(e.TriggerTag ?? "");
                item.SubItems.Add(string.Format("{0}/5 • HP:{1}", qCount, e.BossHpRemaining));
                item.SubItems.Add(preview);
                item.ForeColor = e.IsCleanDay ? Color.FromArgb(110, 231, 183) : Color.FromArgb(251, 191, 36);
                _list.Items.Add(item);

                if (!string.IsNullOrEmpty(selectDateKey) && string.Equals(e.DateKey, selectDateKey, StringComparison.Ordinal))
                    selectIdx = _list.Items.Count - 1;
            }

            if (_list.Items.Count > 0)
            {
                int target = selectIdx >= 0 ? selectIdx : 0;
                _list.Items[target].Selected = true;
                _list.EnsureVisible(target);
            }
            else
            {
                _txtDetail.Text = _lang == "en"
                    ? "No saved journal entries yet. Write a note in the RPG Journey tab and click Save!"
                    : "Chưa có nhật ký nào được lưu. Hãy viết cảm xúc của bạn và bấm 'Lưu nhật ký' nhé!";
            }
        }

        private void ShowSelectedEntryDetail()
        {
            if (_list.SelectedIndices.Count == 0) return;
            int idx = _list.SelectedIndices[0];
            if (idx < 0 || idx >= _filtered.Count) return;
            JournalEntry e = _filtered[idx];
            int qCount = e.CompletedQuests != null ? e.CompletedQuests.Count : 0;
            _txtDetail.Text = string.Format(
                "Ngày: {0}\r\nTrạng thái: {1}\r\nTâm trạng: {2}  |  Tác nhân: {3}\r\nNhiệm vụ hoàn thành: {4}/5  |  Boss còn lại: {5}/100 HP\r\n\r\n--- NỘI DUNG NHẬT KÝ ---\r\n{6}",
                e.DateKey ?? "",
                e.IsCleanDay ? "Ngày sạch (Hoàn thành tốt)" : "Lỡ trượt chân (Đã đứng dậy)",
                e.Mood ?? "",
                e.TriggerTag ?? "",
                qCount,
                e.BossHpRemaining,
                string.IsNullOrWhiteSpace(e.Note) ? "(Không có ghi chú văn bản cho ngày này)" : e.Note);
        }
    }
}
