using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading;
using System.Windows.Forms;

namespace RoboGuardOLED
{
    public enum AiDifficulty { Easy = 1, Medium = 2, Hard = 3 }

    // ======================== 1. SIDE-SCROLLING ASTEROID GAME ========================
    public sealed class AsteroidGameForm : Form
    {
        private class Rock { public float X, Y, Vx, Vy, R, Rot, RotSp; public int SizeTier; public PointF[] Shape; }
        private class Shot { public float X, Y, Vx; }
        private class Star { public float X, Y, Sp; public int Sz; }
        private class Spark { public float X, Y, Vx, Vy; public int Life; }

        private readonly System.Windows.Forms.Timer _timer;
        private readonly Random _rng = new Random();
        private readonly List<Rock> _rocks = new List<Rock>();
        private readonly List<Shot> _shots = new List<Shot>();
        private readonly List<Star> _stars = new List<Star>();
        private readonly List<Spark> _sparks = new List<Spark>();
        private float _shipX, _shipY, _scrollSpeed = 3.2f;
        private bool _kL, _kR, _kU, _kD, _kFire, _paused, _gameOver;
        private int _score, _bestScore, _fireCd, _spawnMs, _elapsedMs;
        private readonly Button _btnPause;

        public AsteroidGameForm()
        {
            Text = "☄ Asteroid OLED — Phi Thuyền Bay Ngang Né Thiên Thạch";
            Size = new Size(860, 520);
            MinimumSize = new Size(520, 360);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(4, 7, 16);
            ForeColor = Color.White;
            DoubleBuffered = true;
            KeyPreview = true;

            var top = new Panel { Dock = DockStyle.Top, Height = 38, BackColor = Color.FromArgb(14, 20, 34), Padding = new Padding(8, 4, 8, 4) };
            _btnPause = new Button { Text = "⏸ Tạm dừng (P)", Width = 132, Height = 28, Dock = DockStyle.Right, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(180, 83, 9), ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), Cursor = Cursors.Hand };
            _btnPause.FlatAppearance.BorderSize = 0;
            _btnPause.Click += delegate { TogglePause(); };
            var btnRestart = new Button { Text = "↻ Chơi lại", Width = 96, Height = 28, Dock = DockStyle.Right, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(14, 116, 144), ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), Cursor = Cursors.Hand };
            btnRestart.FlatAppearance.BorderSize = 0;
            btnRestart.Click += delegate { ResetGame(); };
            var lblHelp = new Label { Text = "W/S/A/D hoặc ↑/↓/←/→ bay ngang • Space bắn laser • P tạm dừng • R chơi lại", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 8.5f) };
            top.Controls.Add(lblHelp);
            top.Controls.Add(btnRestart);
            top.Controls.Add(_btnPause);
            Controls.Add(top);

            KeyDown += OnKd;
            KeyUp += OnKu;
            InitStars();
            ResetGame();

            _timer = new System.Windows.Forms.Timer { Interval = 16 };
            _timer.Tick += OnTick;
            _timer.Start();
        }

        private void InitStars()
        {
            _stars.Clear();
            for (int i = 0; i < 65; i++)
                _stars.Add(new Star { X = _rng.Next(0, 1200), Y = 40 + _rng.Next(0, 700), Sp = 1.0f + (float)_rng.NextDouble() * 3.2f, Sz = _rng.Next(1, 3) });
        }

        private void TogglePause()
        {
            if (_gameOver) return;
            _paused = !_paused;
            _btnPause.Text = _paused ? "▶ Tiếp tục (P)" : "⏸ Tạm dừng (P)";
            Invalidate();
        }

        private void ResetGame()
        {
            _shipX = 110f;
            _shipY = Math.Max(140, (ClientSize.Height + 38) / 2f);
            _rocks.Clear(); _shots.Clear(); _sparks.Clear();
            _score = 0; _elapsedMs = 0; _scrollSpeed = 3.2f;
            _paused = false; _gameOver = false; _fireCd = 0; _spawnMs = 0;
            _kL = _kR = _kU = _kD = _kFire = false;
            _btnPause.Text = "⏸ Tạm dừng (P)";
            for (int i = 0; i < 4; i++) SpawnRock(3, ClientSize.Width * 0.55f + i * 160f);
            Invalidate();
        }

        private PointF[] BuildRockPoly(float r)
        {
            int n = 9;
            var pts = new PointF[n];
            for (int i = 0; i < n; i++)
            {
                double a = (i / (double)n) * Math.PI * 2.0;
                float rr = r * (0.76f + (float)_rng.NextDouble() * 0.34f);
                pts[i] = new PointF((float)Math.Cos(a) * rr, (float)Math.Sin(a) * rr);
            }
            return pts;
        }

        private void SpawnRock(int tier, float xPos)
        {
            float h = Math.Max(260, ClientSize.Height);
            float r = tier == 3 ? 30f : (tier == 2 ? 19f : 12f);
            float y = 52f + r + (float)_rng.NextDouble() * Math.Max(40f, h - 68f - r * 2f);
            float vx = -(_scrollSpeed + (float)_rng.NextDouble() * 1.8f + (3 - tier) * 0.7f);
            float vy = ((float)_rng.NextDouble() - 0.5f) * 1.4f;
            _rocks.Add(new Rock { X = xPos, Y = y, Vx = vx, Vy = vy, R = r, Rot = (float)(_rng.NextDouble() * 6.28), RotSp = ((float)_rng.NextDouble() - 0.5f) * 0.08f, SizeTier = tier, Shape = BuildRockPoly(r) });
        }

        private void SpawnExplosion(float x, float y, int count)
        {
            for (int i = 0; i < count; i++)
            {
                double a = _rng.NextDouble() * Math.PI * 2.0;
                float sp = 1.5f + (float)_rng.NextDouble() * 3.8f;
                _sparks.Add(new Spark { X = x, Y = y, Vx = (float)Math.Cos(a) * sp, Vy = (float)Math.Sin(a) * sp, Life = 14 + _rng.Next(12) });
            }
        }

        private void OnKd(object s, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.P) { TogglePause(); return; }
            if (e.KeyCode == Keys.R && _gameOver) { ResetGame(); return; }
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.A) _kL = true;
            if (e.KeyCode == Keys.Right || e.KeyCode == Keys.D) _kR = true;
            if (e.KeyCode == Keys.Up || e.KeyCode == Keys.W) _kU = true;
            if (e.KeyCode == Keys.Down || e.KeyCode == Keys.S) _kD = true;
            if (e.KeyCode == Keys.Space) _kFire = true;
        }

        private void OnKu(object s, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.A) _kL = false;
            if (e.KeyCode == Keys.Right || e.KeyCode == Keys.D) _kR = false;
            if (e.KeyCode == Keys.Up || e.KeyCode == Keys.W) _kU = false;
            if (e.KeyCode == Keys.Down || e.KeyCode == Keys.S) _kD = false;
            if (e.KeyCode == Keys.Space) _kFire = false;
        }

        private void OnTick(object s, EventArgs e)
        {
            if (_paused || _gameOver) return;
            float w = Math.Max(400, ClientSize.Width);
            float h = Math.Max(260, ClientSize.Height);
            _elapsedMs += 16;
            _scrollSpeed = Math.Min(9.5f, 3.2f + _elapsedMs / 16000f);

            // Scrolling starfield (right -> left)
            for (int i = 0; i < _stars.Count; i++)
            {
                _stars[i].X -= _stars[i].Sp * (_scrollSpeed / 3.2f);
                if (_stars[i].X < -4) { _stars[i].X = w + _rng.Next(20); _stars[i].Y = 40 + _rng.Next(Math.Max(60, (int)h - 44)); }
            }

            // Ship movement
            float sp = 6.0f;
            if (_kU) _shipY -= sp;
            if (_kD) _shipY += sp;
            if (_kL) _shipX -= sp * 0.85f;
            if (_kR) _shipX += sp * 0.85f;
            _shipX = Math.Max(36f, Math.Min(w * 0.65f, _shipX));
            _shipY = Math.Max(56f, Math.Min(h - 22f, _shipY));

            if (_fireCd > 0) _fireCd -= 16;
            if (_kFire && _fireCd <= 0)
            {
                _fireCd = 155;
                _shots.Add(new Shot { X = _shipX + 20f, Y = _shipY, Vx = 13.5f });
                SoundFx.PlayClick();
            }

            // Spawn waves horizontally from the right
            _spawnMs += 16;
            int interval = Math.Max(420, 1200 - _elapsedMs / 25);
            if (_spawnMs >= interval && _rocks.Count < 18)
            {
                _spawnMs = 0;
                int tier = _rng.Next(100) < 28 ? 2 : 3;
                SpawnRock(tier, w + 42f);
            }

            // Move shots
            for (int i = _shots.Count - 1; i >= 0; i--)
            {
                _shots[i].X += _shots[i].Vx;
                if (_shots[i].X > w + 24) _shots.RemoveAt(i);
            }

            // Move sparks
            for (int i = _sparks.Count - 1; i >= 0; i--)
            {
                _sparks[i].X += _sparks[i].Vx;
                _sparks[i].Y += _sparks[i].Vy;
                _sparks[i].Life--;
                if (_sparks[i].Life <= 0) _sparks.RemoveAt(i);
            }

            // Move rocks & collisions
            for (int i = _rocks.Count - 1; i >= 0; i--)
            {
                Rock rk = _rocks[i];
                rk.X += rk.Vx;
                rk.Y += rk.Vy;
                rk.Rot += rk.RotSp;
                if (rk.Y < 42 + rk.R || rk.Y > h - rk.R) rk.Vy = -rk.Vy;
                if (rk.X < -rk.R - 40)
                {
                    _rocks.RemoveAt(i);
                    _score += 5;
                    continue;
                }

                float dxS = rk.X - _shipX, dyS = rk.Y - _shipY;
                if (dxS * dxS + dyS * dyS < (rk.R + 10) * (rk.R + 10))
                {
                    SpawnExplosion(_shipX, _shipY, 22);
                    if (_score > _bestScore) _bestScore = _score;
                    _gameOver = true;
                    SoundFx.PlayMiss();
                    break;
                }

                for (int j = _shots.Count - 1; j >= 0; j--)
                {
                    float dx = rk.X - _shots[j].X, dy = rk.Y - _shots[j].Y;
                    if (dx * dx + dy * dy < (rk.R + 5) * (rk.R + 5))
                    {
                        _shots.RemoveAt(j);
                        SpawnExplosion(rk.X, rk.Y, 10);
                        _score += (4 - rk.SizeTier) * 20;
                        if (_score > _bestScore) _bestScore = _score;
                        SoundFx.PlayCoin();
                        int tier = rk.SizeTier; float rx = rk.X, ry = rk.Y;
                        _rocks.RemoveAt(i);
                        if (tier > 1)
                        {
                            for (int k = 0; k < 2; k++)
                            {
                                float nr = tier == 3 ? 18f : 11f;
                                _rocks.Add(new Rock { X = rx, Y = ry + (k == 0 ? -12 : 12), Vx = -(_scrollSpeed + 1.8f + (float)_rng.NextDouble()), Vy = (k == 0 ? -1.8f : 1.8f), R = nr, Rot = 0, RotSp = 0.09f * (k == 0 ? 1 : -1), SizeTier = tier - 1, Shape = BuildRockPoly(nr) });
                            }
                        }
                        break;
                    }
                }
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            for (int i = 0; i < _stars.Count; i++)
                using (var sb = new SolidBrush(Color.FromArgb(140, 226, 232, 240)))
                    g.FillEllipse(sb, _stars[i].X, _stars[i].Y, _stars[i].Sz, _stars[i].Sz);

            using (var pen = new Pen(Color.FromArgb(203, 213, 225), 2f))
            using (var fill = new SolidBrush(Color.FromArgb(55, 71, 85, 105)))
            {
                for (int i = 0; i < _rocks.Count; i++)
                {
                    Rock rk = _rocks[i];
                    var st = g.Save();
                    g.TranslateTransform(rk.X, rk.Y);
                    g.RotateTransform(rk.Rot * 57.2958f);
                    g.FillPolygon(fill, rk.Shape);
                    g.DrawPolygon(pen, rk.Shape);
                    g.Restore(st);
                }
            }

            for (int i = 0; i < _shots.Count; i++)
                using (var lb = new SolidBrush(Color.FromArgb(0, 240, 255)))
                    g.FillRectangle(lb, _shots[i].X - 8, _shots[i].Y - 2, 18, 4);

            for (int i = 0; i < _sparks.Count; i++)
                using (var spb = new SolidBrush(Color.FromArgb(Math.Min(255, _sparks[i].Life * 12), 251, 146, 60)))
                    g.FillEllipse(spb, _sparks[i].X - 2, _sparks[i].Y - 2, 4, 4);

            if (!_gameOver)
            {
                // Engine flame
                using (var fb = new SolidBrush(Color.FromArgb(245, 158, 11)))
                    g.FillPolygon(fb, new PointF[] { new PointF(_shipX - 14, _shipY - 5), new PointF(_shipX - 26 - _rng.Next(8), _shipY), new PointF(_shipX - 14, _shipY + 5) });
                // Horizontal spaceship pointing right
                PointF[] tri = new PointF[] { new PointF(_shipX + 22, _shipY), new PointF(_shipX - 14, _shipY - 12), new PointF(_shipX - 8, _shipY), new PointF(_shipX - 14, _shipY + 12) };
                using (var body = new SolidBrush(Color.FromArgb(14, 116, 144)))
                using (var sp = new Pen(Color.FromArgb(0, 240, 255), 2.2f))
                {
                    g.FillPolygon(body, tri);
                    g.DrawPolygon(sp, tri);
                }
            }

            using (var f = new Font("Segoe UI", 11.5f, FontStyle.Bold))
                g.DrawString(string.Format("ĐIỂM: {0}  •  KỶ LỤC: {1}  •  TỐC ĐỘ: {2:0.0}x", _score, _bestScore, _scrollSpeed / 3.2f), f, Brushes.Cyan, 14, 46);

            if (_paused || _gameOver)
            {
                using (var br = new SolidBrush(Color.FromArgb(170, 0, 0, 0))) g.FillRectangle(br, 0, 38, ClientSize.Width, ClientSize.Height - 38);
                using (var f = new Font("Segoe UI", 20f, FontStyle.Bold))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    g.DrawString(_gameOver ? ("GAME OVER\nĐiểm: " + _score + " • Kỷ lục: " + _bestScore + "\n(Nhấn R để chơi lại)") : "ĐÃ TẠM DỪNG (Nhấn P để tiếp tục)", f, _gameOver ? Brushes.OrangeRed : Brushes.Gold, new RectangleF(0, 38, ClientSize.Width, ClientSize.Height - 38), sf);
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _timer.Stop(); _timer.Dispose();
            base.OnFormClosed(e);
        }
    }

    // ======================== 2. CHESS WITH STRONG ALPHA-BETA + PST AI ========================
    public sealed class ChessGameForm : Form
    {
        private new struct Move { public int R1, C1, R2, C2, Score; public Move(int r1, int c1, int r2, int c2, int sc) { R1 = r1; C1 = c1; R2 = r2; C2 = c2; Score = sc; } }

        private char[,] _board = new char[8, 8]; // Upper = White (user), Lower = Black (AI)
        private int _selR = -1, _selC = -1;
        private List<Move> _selLegal = new List<Move>();
        private bool _whiteTurn = true, _paused = false, _gameOver = false, _aiThinking = false;
        private string _status = "Lượt bạn (Trắng)";
        private AiDifficulty _diff = AiDifficulty.Medium;
        private readonly Button _btnPause;
        private readonly Panel _boardPanel;

        private static readonly int[,] PawnPst = new int[,] {
            {  0,  0,  0,  0,  0,  0,  0,  0 },
            { 50, 50, 50, 50, 50, 50, 50, 50 },
            { 10, 10, 20, 30, 30, 20, 10, 10 },
            {  5,  5, 10, 28, 28, 10,  5,  5 },
            {  0,  0,  0, 24, 24,  0,  0,  0 },
            {  5, -5,-10,  0,  0,-10, -5,  5 },
            {  5, 10, 10,-20,-20, 10, 10,  5 },
            {  0,  0,  0,  0,  0,  0,  0,  0 }
        };
        private static readonly int[,] KnightPst = new int[,] {
            {-50,-40,-30,-30,-30,-30,-40,-50 },
            {-40,-20,  0,  0,  0,  0,-20,-40 },
            {-30,  0, 10, 15, 15, 10,  0,-30 },
            {-30,  5, 15, 20, 20, 15,  5,-30 },
            {-30,  0, 15, 20, 20, 15,  0,-30 },
            {-30,  5, 10, 15, 15, 10,  5,-30 },
            {-40,-20,  0,  5,  5,  0,-20,-40 },
            {-50,-40,-30,-30,-30,-30,-40,-50 }
        };

        public ChessGameForm()
        {
            Text = "♟ Cờ Vua AI (Alpha-Beta + PST • Luật chuẩn) — RoboGuard OLED";
            Size = new Size(640, 680);
            MinimumSize = new Size(440, 480);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(10, 14, 24);
            ForeColor = Color.White;

            var top = new Panel { Dock = DockStyle.Top, Height = 44, BackColor = Color.FromArgb(16, 23, 38), Padding = new Padding(8, 6, 8, 6) };
            var cboDiff = new ComboBox { Width = 140, DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Left, BackColor = Color.FromArgb(24, 34, 52), ForeColor = Color.White };
            cboDiff.Items.AddRange(new object[] { "AI: Dễ (Sâu 1)", "AI: Trung bình (Sâu 2)", "AI: Khó (Sâu 3)" });
            cboDiff.SelectedIndex = 1;
            cboDiff.SelectedIndexChanged += delegate { _diff = (AiDifficulty)(cboDiff.SelectedIndex + 1); };

            _btnPause = new Button { Text = "⏸ Tạm dừng", Width = 104, Dock = DockStyle.Right, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(180, 83, 9), ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            _btnPause.FlatAppearance.BorderSize = 0;
            _btnPause.Click += delegate { _paused = !_paused; _btnPause.Text = _paused ? "▶ Tiếp tục" : "⏸ Tạm dừng"; _boardPanel.Invalidate(); };

            var btnNew = new Button { Text = "↻ Ván mới", Width = 90, Dock = DockStyle.Right, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(14, 116, 144), ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            btnNew.FlatAppearance.BorderSize = 0;
            btnNew.Click += delegate { ResetBoard(); };

            top.Controls.Add(cboDiff);
            top.Controls.Add(btnNew);
            top.Controls.Add(_btnPause);

            _boardPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(10, 14, 24) };
            _boardPanel.GetType().GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(_boardPanel, true, null);
            _boardPanel.Paint += PaintBoard;
            _boardPanel.MouseDown += OnBoardClick;
            _boardPanel.Resize += delegate { _boardPanel.Invalidate(); };

            Controls.Add(_boardPanel);
            Controls.Add(top);
            ResetBoard();
        }

        private void ResetBoard()
        {
            string[] rows = new string[] { "rnbqkbnr", "pppppppp", "........", "........", "........", "........", "PPPPPPPP", "RNBQKBNR" };
            for (int r = 0; r < 8; r++) for (int c = 0; c < 8; c++) _board[r, c] = rows[r][c];
            _selR = -1; _selC = -1; _selLegal.Clear(); _whiteTurn = true; _gameOver = false; _paused = false; _aiThinking = false; _status = "Lượt bạn (Trắng)";
            _boardPanel.Invalidate();
        }

        private Rectangle GetBoardRect(out int cell)
        {
            int sz = Math.Max(200, Math.Min(_boardPanel.ClientSize.Width - 24, _boardPanel.ClientSize.Height - 44));
            cell = sz / 8;
            sz = cell * 8;
            return new Rectangle((_boardPanel.ClientSize.Width - sz) / 2, 10, sz, sz);
        }

        private void PaintBoard(object s, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int cell;
            Rectangle br = GetBoardRect(out cell);
            bool whiteCheck = IsInCheck(_board, true);
            bool blackCheck = IsInCheck(_board, false);

            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    bool light = (r + c) % 2 == 0;
                    using (var b = new SolidBrush(light ? Color.FromArgb(214, 222, 232) : Color.FromArgb(51, 65, 85)))
                        g.FillRectangle(b, br.X + c * cell, br.Y + r * cell, cell, cell);
                    char ch = _board[r, c];
                    if ((ch == 'K' && whiteCheck) || (ch == 'k' && blackCheck))
                        using (var rb = new SolidBrush(Color.FromArgb(140, 239, 68, 68)))
                            g.FillRectangle(rb, br.X + c * cell, br.Y + r * cell, cell, cell);
                    if (r == _selR && c == _selC)
                        using (var p = new Pen(Color.Cyan, 3f))
                            g.DrawRectangle(p, br.X + c * cell + 2, br.Y + r * cell + 2, cell - 4, cell - 4);
                    if (ch != '.')
                    {
                        using (var f = new Font("Segoe UI Symbol", Math.Max(14f, cell * 0.56f), FontStyle.Bold))
                        using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                            g.DrawString(PieceGlyph(ch), f, char.IsUpper(ch) ? Brushes.White : Brushes.Black, new RectangleF(br.X + c * cell, br.Y + r * cell, cell, cell), sf);
                    }
                }
            }
            // Legal move dots
            for (int i = 0; i < _selLegal.Count; i++)
            {
                int rr = _selLegal[i].R2, cc = _selLegal[i].C2;
                int dot = Math.Max(10, cell / 4);
                using (var db = new SolidBrush(Color.FromArgb(170, 52, 211, 153)))
                    g.FillEllipse(db, br.X + cc * cell + (cell - dot) / 2, br.Y + rr * cell + (cell - dot) / 2, dot, dot);
            }
            using (var f = new Font("Segoe UI", 10f, FontStyle.Bold))
                g.DrawString(_status, f, Brushes.Cyan, br.X, br.Bottom + 8);
            if (_paused)
            {
                using (var brs = new SolidBrush(Color.FromArgb(170, 0, 0, 0))) g.FillRectangle(brs, br);
                using (var f = new Font("Segoe UI", 18f, FontStyle.Bold))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    g.DrawString("TẠM DỪNG", f, Brushes.Gold, br, sf);
            }
        }

        private static string PieceGlyph(char p)
        {
            switch (char.ToLower(p))
            {
                case 'k': return char.IsUpper(p) ? "♔" : "♚";
                case 'q': return char.IsUpper(p) ? "♕" : "♛";
                case 'r': return char.IsUpper(p) ? "♖" : "♜";
                case 'b': return char.IsUpper(p) ? "♗" : "♝";
                case 'n': return char.IsUpper(p) ? "♘" : "♞";
                default: return char.IsUpper(p) ? "♙" : "♟";
            }
        }

        private static int PieceValue(char p)
        {
            switch (char.ToLower(p))
            {
                case 'p': return 100;
                case 'n': return 320;
                case 'b': return 335;
                case 'r': return 500;
                case 'q': return 900;
                case 'k': return 20000;
                default: return 0;
            }
        }

        private void OnBoardClick(object s, MouseEventArgs e)
        {
            if (_paused || _gameOver || !_whiteTurn || _aiThinking) return;
            int cell; Rectangle br = GetBoardRect(out cell);
            int c = (e.X - br.X) / cell;
            int r = (e.Y - br.Y) / cell;
            if (r < 0 || r >= 8 || c < 0 || c >= 8) return;

            if (_selR < 0 || char.IsUpper(_board[r, c]))
            {
                if (char.IsUpper(_board[r, c]))
                {
                    _selR = r; _selC = c;
                    _selLegal = new List<Move>();
                    var all = GenerateLegalMoves(_board, true);
                    for (int i = 0; i < all.Count; i++)
                        if (all[i].R1 == r && all[i].C1 == c) _selLegal.Add(all[i]);
                    _boardPanel.Invalidate();
                }
                return;
            }

            Move chosen = default(Move); bool ok = false;
            for (int i = 0; i < _selLegal.Count; i++)
                if (_selLegal[i].R2 == r && _selLegal[i].C2 == c) { chosen = _selLegal[i]; ok = true; break; }
            if (!ok) { _selR = -1; _selC = -1; _selLegal.Clear(); _boardPanel.Invalidate(); return; }

            ApplyMove(_board, chosen);
            _selR = -1; _selC = -1; _selLegal.Clear();
            SoundFx.PlayClick();
            if (UpdateGameStateAfterMove(false)) { _boardPanel.Invalidate(); return; }

            _whiteTurn = false; _aiThinking = true; _status = "AI đang tính toán..."; _boardPanel.Invalidate();
            char[,] snap = (char[,])_board.Clone();
            int depth = (int)_diff;
            ThreadPool.QueueUserWorkItem(delegate
            {
                Move best; bool hasMove = PickBestAiMove(snap, depth, out best);
                try
                {
                    if (!IsDisposed && IsHandleCreated)
                        BeginInvoke((MethodInvoker)delegate
                        {
                            _aiThinking = false;
                            if (_gameOver) return;
                            if (!hasMove)
                            {
                                _status = IsInCheck(_board, false) ? "🏆 CHIẾU BÍ! BẠN THẮNG!" : "Hòa cờ (Stalemate)!";
                                _gameOver = true; SoundFx.PlayWin(); _boardPanel.Invalidate(); return;
                            }
                            ApplyMove(_board, best);
                            SoundFx.PlayClick();
                            if (!UpdateGameStateAfterMove(true))
                            {
                                _whiteTurn = true;
                                _status = IsInCheck(_board, true) ? "⚠ Bạn đang bị CHIẾU!" : "Lượt bạn (Trắng)";
                            }
                            _boardPanel.Invalidate();
                        });
                }
                catch { }
            });
        }

        private bool UpdateGameStateAfterMove(bool sideToMoveWhite)
        {
            var legal = GenerateLegalMoves(_board, sideToMoveWhite);
            if (legal.Count == 0)
            {
                bool chk = IsInCheck(_board, sideToMoveWhite);
                _gameOver = true;
                if (chk)
                {
                    _status = sideToMoveWhite ? "AI CHIẾU BÍ! Bấm Ván mới để đấu lại." : "🏆 CHIẾU BÍ! BẠN CHIẾN THẮNG!";
                    if (sideToMoveWhite) SoundFx.PlayMiss(); else SoundFx.PlayWin();
                }
                else _status = "Hòa cờ (Stalemate)!";
                return true;
            }
            return false;
        }

        private static bool PickBestAiMove(char[,] board, int depth, out Move best)
        {
            best = default(Move);
            var moves = GenerateLegalMoves(board, false);
            if (moves.Count == 0) return false;
            best = moves[0];
            int bestScore = int.MaxValue;
            int alpha = int.MinValue / 2, beta = int.MaxValue / 2;
            for (int i = 0; i < moves.Count; i++)
            {
                char[,] copy = (char[,])board.Clone();
                ApplyMove(copy, moves[i]);
                int sc = Minimax(copy, depth - 1, true, alpha, beta);
                if (sc < bestScore) { bestScore = sc; best = moves[i]; }
                if (sc < beta) beta = sc;
            }
            return true;
        }

        private static int Minimax(char[,] b, int depth, bool maxWhite, int alpha, int beta)
        {
            if (depth <= 0) return Evaluate(b);
            var moves = GenerateLegalMoves(b, maxWhite);
            if (moves.Count == 0) return IsInCheck(b, maxWhite) ? (maxWhite ? -18000 - depth : 18000 + depth) : 0;
            if (maxWhite)
            {
                int val = int.MinValue / 2;
                for (int i = 0; i < moves.Count; i++)
                {
                    char[,] copy = (char[,])b.Clone(); ApplyMove(copy, moves[i]);
                    val = Math.Max(val, Minimax(copy, depth - 1, false, alpha, beta));
                    alpha = Math.Max(alpha, val); if (beta <= alpha) break;
                }
                return val;
            }
            else
            {
                int val = int.MaxValue / 2;
                for (int i = 0; i < moves.Count; i++)
                {
                    char[,] copy = (char[,])b.Clone(); ApplyMove(copy, moves[i]);
                    val = Math.Min(val, Minimax(copy, depth - 1, true, alpha, beta));
                    beta = Math.Min(beta, val); if (beta <= alpha) break;
                }
                return val;
            }
        }

        private static int Evaluate(char[,] b)
        {
            int sc = 0;
            for (int r = 0; r < 8; r++) for (int c = 0; c < 8; c++)
            {
                char p = b[r, c]; if (p == '.') continue;
                bool w = char.IsUpper(p);
                int pr = w ? r : (7 - r);
                int v = PieceValue(p);
                char lp = char.ToLower(p);
                if (lp == 'p') v += PawnPst[pr, c];
                else if (lp == 'n') v += KnightPst[pr, c];
                else if (lp == 'b' || lp == 'q') v += (3 - Math.Abs(3 - c)) * 5;
                sc += w ? v : -v;
            }
            return sc;
        }

        private static void ApplyMove(char[,] b, Move m)
        {
            char p = b[m.R1, m.C1];
            b[m.R2, m.C2] = p;
            b[m.R1, m.C1] = '.';
            if (p == 'P' && m.R2 == 0) b[m.R2, m.C2] = 'Q';
            if (p == 'p' && m.R2 == 7) b[m.R2, m.C2] = 'q';
        }

        private static bool IsInCheck(char[,] b, bool white)
        {
            char king = white ? 'K' : 'k';
            int kr = -1, kc = -1;
            for (int r = 0; r < 8; r++) for (int c = 0; c < 8; c++) if (b[r, c] == king) { kr = r; kc = c; break; }
            if (kr < 0) return true;
            var enemy = GeneratePseudoMoves(b, !white);
            for (int i = 0; i < enemy.Count; i++) if (enemy[i].R2 == kr && enemy[i].C2 == kc) return true;
            return false;
        }

        private static List<Move> GenerateLegalMoves(char[,] b, bool white)
        {
            var pseudo = GeneratePseudoMoves(b, white);
            var legal = new List<Move>();
            for (int i = 0; i < pseudo.Count; i++)
            {
                char[,] copy = (char[,])b.Clone();
                ApplyMove(copy, pseudo[i]);
                if (!IsInCheck(copy, white)) legal.Add(pseudo[i]);
            }
            legal.Sort(delegate(Move a, Move c) { return c.Score.CompareTo(a.Score); });
            return legal;
        }

        private static List<Move> GeneratePseudoMoves(char[,] b, bool white)
        {
            var list = new List<Move>();
            for (int r = 0; r < 8; r++) for (int c = 0; c < 8; c++)
            {
                char p = b[r, c];
                if (p == '.' || (white ? !char.IsUpper(p) : !char.IsLower(p))) continue;
                char lp = char.ToLower(p);
                if (lp == 'p')
                {
                    int dir = white ? -1 : 1;
                    int nr = r + dir;
                    if (nr >= 0 && nr < 8 && b[nr, c] == '.')
                    {
                        list.Add(new Move(r, c, nr, c, 0));
                        if ((white && r == 6) || (!white && r == 1))
                            if (b[r + dir * 2, c] == '.') list.Add(new Move(r, c, r + dir * 2, c, 5));
                    }
                    int[] dcs = new int[] { -1, 1 };
                    for (int k = 0; k < 2; k++)
                    {
                        int nc = c + dcs[k];
                        if (nr >= 0 && nr < 8 && nc >= 0 && nc < 8 && b[nr, nc] != '.' && (white ? char.IsLower(b[nr, nc]) : char.IsUpper(b[nr, nc])))
                            list.Add(new Move(r, c, nr, nc, PieceValue(b[nr, nc]) * 10 - PieceValue(p)));
                    }
                }
                else if (lp == 'n')
                {
                    int[,] d = new int[,] { { -2, -1 }, { -2, 1 }, { -1, -2 }, { -1, 2 }, { 1, -2 }, { 1, 2 }, { 2, -1 }, { 2, 1 } };
                    for (int k = 0; k < 8; k++)
                    {
                        int nr = r + d[k, 0], nc = c + d[k, 1];
                        if (nr >= 0 && nr < 8 && nc >= 0 && nc < 8 && (b[nr, nc] == '.' || (white ? char.IsLower(b[nr, nc]) : char.IsUpper(b[nr, nc]))))
                            list.Add(new Move(r, c, nr, nc, b[nr, nc] != '.' ? PieceValue(b[nr, nc]) * 10 - PieceValue(p) : 0));
                    }
                }
                else if (lp == 'k')
                {
                    for (int dr = -1; dr <= 1; dr++) for (int dc = -1; dc <= 1; dc++)
                    {
                        if (dr == 0 && dc == 0) continue;
                        int nr = r + dr, nc = c + dc;
                        if (nr >= 0 && nr < 8 && nc >= 0 && nc < 8 && (b[nr, nc] == '.' || (white ? char.IsLower(b[nr, nc]) : char.IsUpper(b[nr, nc]))))
                            list.Add(new Move(r, c, nr, nc, b[nr, nc] != '.' ? PieceValue(b[nr, nc]) * 10 : 0));
                    }
                }
                else
                {
                    int[,] dirs = lp == 'r' ? new int[,] { { 1, 0 }, { -1, 0 }, { 0, 1 }, { 0, -1 } }
                        : (lp == 'b' ? new int[,] { { 1, 1 }, { 1, -1 }, { -1, 1 }, { -1, -1 } }
                        : new int[,] { { 1, 0 }, { -1, 0 }, { 0, 1 }, { 0, -1 }, { 1, 1 }, { 1, -1 }, { -1, 1 }, { -1, -1 } });
                    for (int k = 0; k < dirs.GetLength(0); k++)
                    {
                        int nr = r + dirs[k, 0], nc = c + dirs[k, 1];
                        while (nr >= 0 && nr < 8 && nc >= 0 && nc < 8)
                        {
                            if (b[nr, nc] == '.') list.Add(new Move(r, c, nr, nc, 0));
                            else
                            {
                                if (white ? char.IsLower(b[nr, nc]) : char.IsUpper(b[nr, nc])) list.Add(new Move(r, c, nr, nc, PieceValue(b[nr, nc]) * 10 - PieceValue(p)));
                                break;
                            }
                            nr += dirs[k, 0]; nc += dirs[k, 1];
                        }
                    }
                }
            }
            return list;
        }
    }

    // ======================== 3. XIANGQI (CỜ TƯỚNG) WITH ALPHA-BETA + FLYING GENERAL ========================
    public sealed class XiangqiGameForm : Form
    {
        private new struct Move { public int R1, C1, R2, C2, Score; public Move(int r1, int c1, int r2, int c2, int sc) { R1 = r1; C1 = c1; R2 = r2; C2 = c2; Score = sc; } }

        private char[,] _board = new char[10, 9]; // Upper = Red (user, bottom), Lower = Black (AI, top)
        private int _selR = -1, _selC = -1;
        private List<Move> _selLegal = new List<Move>();
        private bool _redTurn = true, _paused = false, _gameOver = false, _aiThinking = false;
        private string _status = "Lượt bạn (Đỏ)";
        private AiDifficulty _diff = AiDifficulty.Medium;
        private readonly Button _btnPause;
        private readonly Panel _panel;

        public XiangqiGameForm()
        {
            Text = "將 Cờ Tướng AI (Alpha-Beta • Luật chuẩn) — RoboGuard OLED";
            Size = new Size(620, 720);
            MinimumSize = new Size(420, 500);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(14, 12, 10);
            ForeColor = Color.White;

            var top = new Panel { Dock = DockStyle.Top, Height = 44, BackColor = Color.FromArgb(24, 20, 16), Padding = new Padding(8, 6, 8, 6) };
            var cboDiff = new ComboBox { Width = 140, DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Left, BackColor = Color.FromArgb(36, 28, 22), ForeColor = Color.White };
            cboDiff.Items.AddRange(new object[] { "AI: Dễ (Sâu 1)", "AI: Trung bình (Sâu 2)", "AI: Khó (Sâu 3)" });
            cboDiff.SelectedIndex = 1;
            cboDiff.SelectedIndexChanged += delegate { _diff = (AiDifficulty)(cboDiff.SelectedIndex + 1); };

            _btnPause = new Button { Text = "⏸ Tạm dừng", Width = 104, Dock = DockStyle.Right, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(180, 83, 9), ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            _btnPause.FlatAppearance.BorderSize = 0;
            _btnPause.Click += delegate { _paused = !_paused; _btnPause.Text = _paused ? "▶ Tiếp tục" : "⏸ Tạm dừng"; _panel.Invalidate(); };

            var btnNew = new Button { Text = "↻ Ván mới", Width = 90, Dock = DockStyle.Right, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(14, 116, 144), ForeColor = Color.White, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            btnNew.FlatAppearance.BorderSize = 0;
            btnNew.Click += delegate { ResetBoard(); };

            top.Controls.Add(cboDiff);
            top.Controls.Add(btnNew);
            top.Controls.Add(_btnPause);

            _panel = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(18, 14, 10) };
            _panel.GetType().GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(_panel, true, null);
            _panel.Paint += PaintBoard;
            _panel.MouseDown += OnBoardClick;
            _panel.Resize += delegate { _panel.Invalidate(); };

            Controls.Add(_panel);
            Controls.Add(top);
            ResetBoard();
        }

        private void ResetBoard()
        {
            string[] rows = new string[]
            {
                "rnbakabnr",
                ".........",
                ".c.....c.",
                "p.p.p.p.p",
                ".........",
                ".........",
                "P.P.P.P.P",
                ".C.....C.",
                ".........",
                "RNBAKABNR"
            };
            for (int r = 0; r < 10; r++) for (int c = 0; c < 9; c++) _board[r, c] = rows[r][c];
            _selR = -1; _selC = -1; _selLegal.Clear(); _redTurn = true; _gameOver = false; _paused = false; _aiThinking = false; _status = "Lượt bạn (Đỏ)";
            _panel.Invalidate();
        }

        private void GetGridMetrics(out int ox, out int oy, out int cell)
        {
            int cw = (_panel.ClientSize.Width - 60) / 8;
            int ch = (_panel.ClientSize.Height - 86) / 9;
            cell = Math.Max(26, Math.Min(cw, ch));
            ox = (_panel.ClientSize.Width - cell * 8) / 2;
            oy = 28;
        }

        private void PaintBoard(object s, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int ox, oy, cell;
            GetGridMetrics(out ox, out oy, out cell);
            bool redCheck = IsInCheck(_board, true);
            bool blkCheck = IsInCheck(_board, false);

            using (var bg = new SolidBrush(Color.FromArgb(217, 179, 124)))
                g.FillRectangle(bg, ox - cell / 2, oy - cell / 2, cell * 9, cell * 10);
            using (var lp = new Pen(Color.FromArgb(62, 39, 35), 1.5f))
            {
                for (int r = 0; r < 10; r++) g.DrawLine(lp, ox, oy + r * cell, ox + 8 * cell, oy + r * cell);
                for (int c = 0; c < 9; c++)
                {
                    if (c == 0 || c == 8) g.DrawLine(lp, ox + c * cell, oy, ox + c * cell, oy + 9 * cell);
                    else { g.DrawLine(lp, ox + c * cell, oy, ox + c * cell, oy + 4 * cell); g.DrawLine(lp, ox + c * cell, oy + 5 * cell, ox + c * cell, oy + 9 * cell); }
                }
                g.DrawLine(lp, ox + 3 * cell, oy, ox + 5 * cell, oy + 2 * cell);
                g.DrawLine(lp, ox + 5 * cell, oy, ox + 3 * cell, oy + 2 * cell);
                g.DrawLine(lp, ox + 3 * cell, oy + 7 * cell, ox + 5 * cell, oy + 9 * cell);
                g.DrawLine(lp, ox + 5 * cell, oy + 7 * cell, ox + 3 * cell, oy + 9 * cell);
            }
            using (var f = new Font("Segoe UI", Math.Max(10f, cell * 0.28f), FontStyle.Bold))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                g.DrawString("SÔNG HÁN  •  SỞ HÀ", f, Brushes.SaddleBrown, new RectangleF(ox, oy + 4 * cell, 8 * cell, cell), sf);

            for (int r = 0; r < 10; r++) for (int c = 0; c < 9; c++)
            {
                char p = _board[r, c]; if (p == '.') continue;
                int px = ox + c * cell, py = oy + r * cell, rad = Math.Max(12, cell * 42 / 100);
                bool red = char.IsUpper(p);
                bool checkedGen = (p == 'K' && redCheck) || (p == 'k' && blkCheck);
                g.FillEllipse(checkedGen ? Brushes.MistyRose : Brushes.Cornsilk, px - rad, py - rad, rad * 2, rad * 2);
                using (var pen = new Pen(r == _selR && c == _selC ? Color.Cyan : (checkedGen ? Color.Red : (red ? Color.DarkRed : Color.Black)), (r == _selR && c == _selC) || checkedGen ? 3f : 2f))
                    g.DrawEllipse(pen, px - rad, py - rad, rad * 2, rad * 2);
                using (var f = new Font("Microsoft YaHei", Math.Max(10f, rad * 0.86f), FontStyle.Bold))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    g.DrawString(PieceLabel(p), f, red ? Brushes.Crimson : Brushes.Black, new RectangleF(px - rad, py - rad, rad * 2, rad * 2), sf);
            }
            for (int i = 0; i < _selLegal.Count; i++)
            {
                int px = ox + _selLegal[i].C2 * cell, py = oy + _selLegal[i].R2 * cell;
                int dot = Math.Max(10, cell / 4);
                using (var db = new SolidBrush(Color.FromArgb(180, 16, 185, 129)))
                    g.FillEllipse(db, px - dot / 2, py - dot / 2, dot, dot);
            }
            using (var f = new Font("Segoe UI", 10f, FontStyle.Bold))
                g.DrawString(_status, f, Brushes.Gold, ox, oy + 9 * cell + cell / 2 + 6);
            if (_paused)
            {
                using (var br = new SolidBrush(Color.FromArgb(170, 0, 0, 0))) g.FillRectangle(br, 0, 0, _panel.Width, _panel.Height);
                using (var f = new Font("Segoe UI", 18f, FontStyle.Bold))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    g.DrawString("TẠM DỪNG", f, Brushes.Gold, new RectangleF(0, 0, _panel.Width, _panel.Height), sf);
            }
        }

        private static string PieceLabel(char p)
        {
            switch (p)
            {
                case 'K': return "帥"; case 'k': return "將";
                case 'A': return "仕"; case 'a': return "士";
                case 'B': return "相"; case 'b': return "象";
                case 'N': return "傌"; case 'n': return "馬";
                case 'R': return "俥"; case 'r': return "車";
                case 'C': return "炮"; case 'c': return "砲";
                case 'P': return "兵"; default: return "卒";
            }
        }

        private static int PieceValue(char p)
        {
            switch (char.ToLower(p))
            {
                case 'k': return 20000;
                case 'r': return 900;
                case 'c': return 450;
                case 'n': return 410;
                case 'b': return 200;
                case 'a': return 200;
                default: return 100;
            }
        }

        private void OnBoardClick(object s, MouseEventArgs e)
        {
            if (_paused || _gameOver || !_redTurn || _aiThinking) return;
            int ox, oy, cell; GetGridMetrics(out ox, out oy, out cell);
            int c = (int)Math.Round((e.X - ox) / (double)cell);
            int r = (int)Math.Round((e.Y - oy) / (double)cell);
            if (r < 0 || r >= 10 || c < 0 || c >= 9) return;
            if (_selR < 0 || char.IsUpper(_board[r, c]))
            {
                if (char.IsUpper(_board[r, c]))
                {
                    _selR = r; _selC = c;
                    _selLegal = new List<Move>();
                    var all = GenerateLegalMoves(_board, true);
                    for (int i = 0; i < all.Count; i++) if (all[i].R1 == r && all[i].C1 == c) _selLegal.Add(all[i]);
                    _panel.Invalidate();
                }
                return;
            }

            Move chosen = default(Move); bool ok = false;
            for (int i = 0; i < _selLegal.Count; i++) if (_selLegal[i].R2 == r && _selLegal[i].C2 == c) { chosen = _selLegal[i]; ok = true; break; }
            if (!ok) { _selR = -1; _selC = -1; _selLegal.Clear(); _panel.Invalidate(); return; }

            _board[chosen.R2, chosen.C2] = _board[chosen.R1, chosen.C1]; _board[chosen.R1, chosen.C1] = '.';
            _selR = -1; _selC = -1; _selLegal.Clear();
            SoundFx.PlayClick();
            if (GenerateLegalMoves(_board, false).Count == 0)
            {
                _status = "🏆 CHIẾU BÍ! BẠN CHIẾN THẮNG!";
                _gameOver = true; SoundFx.PlayWin(); _panel.Invalidate(); return;
            }

            _redTurn = false; _aiThinking = true; _status = "AI đang tính toán..."; _panel.Invalidate();
            char[,] snap = (char[,])_board.Clone();
            int depth = (int)_diff;
            ThreadPool.QueueUserWorkItem(delegate
            {
                Move best; bool hasMove = PickBestAiMove(snap, depth, out best);
                try
                {
                    if (!IsDisposed && IsHandleCreated)
                        BeginInvoke((MethodInvoker)delegate
                        {
                            _aiThinking = false;
                            if (_gameOver) return;
                            if (!hasMove) { _status = "🏆 CHIẾU BÍ! BẠN thắng!"; _gameOver = true; SoundFx.PlayWin(); _panel.Invalidate(); return; }
                            _board[best.R2, best.C2] = _board[best.R1, best.C1]; _board[best.R1, best.C1] = '.';
                            SoundFx.PlayClick();
                            if (GenerateLegalMoves(_board, true).Count == 0) { _status = "AI CHIẾU BÍ! Bấm Ván mới để đấu lại."; _gameOver = true; SoundFx.PlayMiss(); }
                            else { _redTurn = true; _status = IsInCheck(_board, true) ? "⚠ Tướng Đỏ đang bị CHIẾU!" : "Lượt bạn (Đỏ)"; }
                            _panel.Invalidate();
                        });
                }
                catch { }
            });
        }

        private static bool PickBestAiMove(char[,] board, int depth, out Move best)
        {
            best = default(Move);
            var moves = GenerateLegalMoves(board, false);
            if (moves.Count == 0) return false;
            best = moves[0]; int bestScore = int.MaxValue;
            int alpha = int.MinValue / 2, beta = int.MaxValue / 2;
            for (int i = 0; i < moves.Count; i++)
            {
                char[,] copy = (char[,])board.Clone();
                copy[moves[i].R2, moves[i].C2] = copy[moves[i].R1, moves[i].C1]; copy[moves[i].R1, moves[i].C1] = '.';
                int sc = Minimax(copy, depth - 1, true, alpha, beta);
                if (sc < bestScore) { bestScore = sc; best = moves[i]; }
                if (sc < beta) beta = sc;
            }
            return true;
        }

        private static int Minimax(char[,] b, int depth, bool maxRed, int alpha, int beta)
        {
            if (depth <= 0) return Evaluate(b);
            var moves = GenerateLegalMoves(b, maxRed);
            if (moves.Count == 0) return maxRed ? -18000 - depth : 18000 + depth;
            if (maxRed)
            {
                int v = int.MinValue / 2;
                for (int i = 0; i < moves.Count; i++)
                {
                    char[,] cp = (char[,])b.Clone(); cp[moves[i].R2, moves[i].C2] = cp[moves[i].R1, moves[i].C1]; cp[moves[i].R1, moves[i].C1] = '.';
                    v = Math.Max(v, Minimax(cp, depth - 1, false, alpha, beta)); alpha = Math.Max(alpha, v); if (beta <= alpha) break;
                }
                return v;
            }
            else
            {
                int v = int.MaxValue / 2;
                for (int i = 0; i < moves.Count; i++)
                {
                    char[,] cp = (char[,])b.Clone(); cp[moves[i].R2, moves[i].C2] = cp[moves[i].R1, moves[i].C1]; cp[moves[i].R1, moves[i].C1] = '.';
                    v = Math.Min(v, Minimax(cp, depth - 1, true, alpha, beta)); beta = Math.Min(beta, v); if (beta <= alpha) break;
                }
                return v;
            }
        }

        private static int Evaluate(char[,] b)
        {
            int sc = 0;
            for (int r = 0; r < 10; r++) for (int c = 0; c < 9; c++)
            {
                char p = b[r, c]; if (p == '.') continue;
                bool red = char.IsUpper(p);
                int v = PieceValue(p);
                char lp = char.ToLower(p);
                if (lp == 'p')
                {
                    bool crossed = red ? r <= 4 : r >= 5;
                    if (crossed) v += 90 + (4 - Math.Abs(4 - c)) * 8;
                }
                else if (lp == 'n' || lp == 'c') v += (4 - Math.Abs(4 - c)) * 6;
                else if (lp == 'r') v += (4 - Math.Abs(4 - c)) * 4;
                sc += red ? v : -v;
            }
            return sc;
        }

        private static bool GeneralsFacing(char[,] b)
        {
            int rr = -1, rc = -1, br = -1, bc = -1;
            for (int r = 0; r < 10; r++) for (int c = 3; c <= 5; c++)
            {
                if (b[r, c] == 'K') { rr = r; rc = c; }
                if (b[r, c] == 'k') { br = r; bc = c; }
            }
            if (rr < 0 || br < 0 || rc != bc) return false;
            for (int r = br + 1; r < rr; r++) if (b[r, rc] != '.') return false;
            return true;
        }

        private static bool IsInCheck(char[,] b, bool red)
        {
            char king = red ? 'K' : 'k';
            int kr = -1, kc = -1;
            for (int r = 0; r < 10; r++) for (int c = 3; c <= 5; c++) if (b[r, c] == king) { kr = r; kc = c; break; }
            if (kr < 0) return true;
            if (GeneralsFacing(b)) return true;
            var enemy = GeneratePseudoMoves(b, !red);
            for (int i = 0; i < enemy.Count; i++) if (enemy[i].R2 == kr && enemy[i].C2 == kc) return true;
            return false;
        }

        private static List<Move> GenerateLegalMoves(char[,] b, bool red)
        {
            var pseudo = GeneratePseudoMoves(b, red);
            var legal = new List<Move>();
            for (int i = 0; i < pseudo.Count; i++)
            {
                char[,] cp = (char[,])b.Clone();
                cp[pseudo[i].R2, pseudo[i].C2] = cp[pseudo[i].R1, pseudo[i].C1];
                cp[pseudo[i].R1, pseudo[i].C1] = '.';
                if (!IsInCheck(cp, red)) legal.Add(pseudo[i]);
            }
            legal.Sort(delegate(Move a, Move c) { return c.Score.CompareTo(a.Score); });
            return legal;
        }

        private static bool Enemy(char dst, bool red) { return dst == '.' || (red ? char.IsLower(dst) : char.IsUpper(dst)); }

        private static List<Move> GeneratePseudoMoves(char[,] b, bool red)
        {
            var list = new List<Move>();
            for (int r = 0; r < 10; r++) for (int c = 0; c < 9; c++)
            {
                char p = b[r, c];
                if (p == '.' || (red ? !char.IsUpper(p) : !char.IsLower(p))) continue;
                char lp = char.ToLower(p);
                if (lp == 'k')
                {
                    int[,] d = new int[,] { { 1, 0 }, { -1, 0 }, { 0, 1 }, { 0, -1 } };
                    for (int k = 0; k < 4; k++)
                    {
                        int nr = r + d[k, 0], nc = c + d[k, 1];
                        if (nc >= 3 && nc <= 5 && ((red && nr >= 7 && nr <= 9) || (!red && nr >= 0 && nr <= 2)) && Enemy(b[nr, nc], red))
                            list.Add(new Move(r, c, nr, nc, b[nr, nc] != '.' ? PieceValue(b[nr, nc]) * 10 : 0));
                    }
                }
                else if (lp == 'a')
                {
                    int[,] d = new int[,] { { 1, 1 }, { 1, -1 }, { -1, 1 }, { -1, -1 } };
                    for (int k = 0; k < 4; k++)
                    {
                        int nr = r + d[k, 0], nc = c + d[k, 1];
                        if (nc >= 3 && nc <= 5 && ((red && nr >= 7 && nr <= 9) || (!red && nr >= 0 && nr <= 2)) && Enemy(b[nr, nc], red))
                            list.Add(new Move(r, c, nr, nc, b[nr, nc] != '.' ? PieceValue(b[nr, nc]) * 10 : 0));
                    }
                }
                else if (lp == 'b')
                {
                    int[,] d = new int[,] { { 2, 2 }, { 2, -2 }, { -2, 2 }, { -2, -2 } };
                    for (int k = 0; k < 4; k++)
                    {
                        int nr = r + d[k, 0], nc = c + d[k, 1];
                        if (nr >= 0 && nr < 10 && nc >= 0 && nc < 9 && ((red && nr >= 5) || (!red && nr <= 4)) &&
                            b[r + d[k, 0] / 2, c + d[k, 1] / 2] == '.' && Enemy(b[nr, nc], red))
                            list.Add(new Move(r, c, nr, nc, b[nr, nc] != '.' ? PieceValue(b[nr, nc]) * 10 : 0));
                    }
                }
                else if (lp == 'n')
                {
                    int[,] d = new int[,] { { -2, -1, -1, 0 }, { -2, 1, -1, 0 }, { 2, -1, 1, 0 }, { 2, 1, 1, 0 }, { -1, -2, 0, -1 }, { 1, -2, 0, -1 }, { -1, 2, 0, 1 }, { 1, 2, 0, 1 } };
                    for (int k = 0; k < 8; k++)
                    {
                        int nr = r + d[k, 0], nc = c + d[k, 1], lr = r + d[k, 2], lc = c + d[k, 3];
                        if (nr >= 0 && nr < 10 && nc >= 0 && nc < 9 && b[lr, lc] == '.' && Enemy(b[nr, nc], red))
                            list.Add(new Move(r, c, nr, nc, b[nr, nc] != '.' ? PieceValue(b[nr, nc]) * 10 - PieceValue(p) : 0));
                    }
                }
                else if (lp == 'r' || lp == 'c')
                {
                    int[,] d = new int[,] { { 1, 0 }, { -1, 0 }, { 0, 1 }, { 0, -1 } };
                    for (int k = 0; k < 4; k++)
                    {
                        int nr = r + d[k, 0], nc = c + d[k, 1]; bool jumped = false;
                        while (nr >= 0 && nr < 10 && nc >= 0 && nc < 9)
                        {
                            if (b[nr, nc] == '.') { if (!jumped) list.Add(new Move(r, c, nr, nc, 0)); }
                            else
                            {
                                if (lp == 'r') { if (Enemy(b[nr, nc], red)) list.Add(new Move(r, c, nr, nc, PieceValue(b[nr, nc]) * 10 - PieceValue(p))); break; }
                                else { if (!jumped) jumped = true; else { if (Enemy(b[nr, nc], red)) list.Add(new Move(r, c, nr, nc, PieceValue(b[nr, nc]) * 10 - PieceValue(p))); break; } }
                            }
                            nr += d[k, 0]; nc += d[k, 1];
                        }
                    }
                }
                else if (lp == 'p')
                {
                    int dir = red ? -1 : 1;
                    int nr = r + dir;
                    if (nr >= 0 && nr < 10 && Enemy(b[nr, c], red)) list.Add(new Move(r, c, nr, c, b[nr, c] != '.' ? PieceValue(b[nr, c]) * 10 : 5));
                    bool crossed = red ? r <= 4 : r >= 5;
                    if (crossed)
                    {
                        if (c > 0 && Enemy(b[r, c - 1], red)) list.Add(new Move(r, c, r, c - 1, b[r, c - 1] != '.' ? PieceValue(b[r, c - 1]) * 10 : 2));
                        if (c < 8 && Enemy(b[r, c + 1], red)) list.Add(new Move(r, c, r, c + 1, b[r, c + 1] != '.' ? PieceValue(b[r, c + 1]) * 10 : 2));
                    }
                }
            }
            return list;
        }
    }
}
