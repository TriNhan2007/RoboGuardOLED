using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace RoboGuardOLED
{
    public class QuickCommandItem
    {
        public string Key { get; set; }
        public string Label { get; set; }
        public string Description { get; set; }
        public Action Run { get; set; }
    }

    /// <summary>
    /// Centered Quick Command Palette (Ctrl+Space or Alt+Q) for instant module switching.
    /// </summary>
    public sealed class QuickCommandPaletteForm : Form
    {
        private readonly List<QuickCommandItem> _all;
        private readonly List<QuickCommandItem> _filtered = new List<QuickCommandItem>();
        private readonly TextBox _txtSearch;
        private readonly ListBox _list;

        public QuickCommandPaletteForm(List<QuickCommandItem> commands)
        {
            _all = commands ?? new List<QuickCommandItem>();
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(520, 340);
            TopMost = true;
            ShowInTaskbar = false;
            BackColor = Color.FromArgb(10, 15, 28);
            ForeColor = Color.White;
            KeyPreview = true;

            Paint += delegate(object s, PaintEventArgs pe)
            {
                using (var p = new Pen(Color.FromArgb(0, 240, 255), 2f))
                    pe.Graphics.DrawRectangle(p, 1, 1, Width - 3, Height - 3);
            };

            var lbl = new Label
            {
                Text = "⌘ QUICK COMMAND PALETTE (Gõ lệnh • Enter chạy • Esc đóng)",
                Dock = DockStyle.Top,
                Height = 28,
                Padding = new Padding(12, 6, 12, 0),
                ForeColor = Color.FromArgb(0, 240, 255),
                Font = new Font("Segoe UI", 8.6f, FontStyle.Bold),
                BackColor = Color.FromArgb(15, 22, 38)
            };

            _txtSearch = new TextBox
            {
                Dock = DockStyle.Top,
                BackColor = Color.FromArgb(20, 30, 48),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 12.5f)
            };
            _txtSearch.TextChanged += delegate { ApplyFilter(); };

            _list = new ListBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(10, 15, 28),
                ForeColor = Color.FromArgb(241, 245, 249),
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 9.8f),
                ItemHeight = 28
            };
            _list.DoubleClick += delegate { ExecuteSelected(); };

            KeyDown += delegate(object s, KeyEventArgs ke)
            {
                if (ke.KeyCode == Keys.Escape) { Close(); return; }
                if (ke.KeyCode == Keys.Enter) { ke.SuppressKeyPress = true; ExecuteSelected(); return; }
                if (ke.KeyCode == Keys.Down && _list.Items.Count > 0)
                {
                    _list.SelectedIndex = Math.Min(_list.Items.Count - 1, _list.SelectedIndex + 1);
                    ke.Handled = true;
                }
                else if (ke.KeyCode == Keys.Up && _list.Items.Count > 0)
                {
                    _list.SelectedIndex = Math.Max(0, _list.SelectedIndex - 1);
                    ke.Handled = true;
                }
            };

            Controls.Add(_list);
            Controls.Add(_txtSearch);
            Controls.Add(lbl);

            ApplyFilter();
            Shown += delegate { _txtSearch.Focus(); };
        }

        private void ApplyFilter()
        {
            string q = (_txtSearch.Text ?? "").Trim().ToLowerInvariant();
            _filtered.Clear();
            _list.BeginUpdate();
            _list.Items.Clear();
            for (int i = 0; i < _all.Count; i++)
            {
                var c = _all[i];
                if (!string.IsNullOrEmpty(q) &&
                    c.Key.ToLowerInvariant().IndexOf(q, StringComparison.Ordinal) < 0 &&
                    c.Label.ToLowerInvariant().IndexOf(q, StringComparison.Ordinal) < 0 &&
                    c.Description.ToLowerInvariant().IndexOf(q, StringComparison.Ordinal) < 0)
                    continue;
                _filtered.Add(c);
                _list.Items.Add(string.Format("{0,-10} | {1} — {2}", c.Key, c.Label, c.Description));
            }
            if (_list.Items.Count > 0) _list.SelectedIndex = 0;
            _list.EndUpdate();
        }

        private void ExecuteSelected()
        {
            int idx = _list.SelectedIndex;
            if (idx < 0 || idx >= _filtered.Count) return;
            Action act = _filtered[idx].Run;
            Close();
            if (act != null) act();
        }
    }
}
