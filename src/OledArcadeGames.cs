using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RoboGuardOLED
{
    public partial class OledGameControl
    {
        // --- 4. Space Alien Shooter ---
        private class AlienEnemy { public float X, Y, Vx, W, H; public int Hp, MaxHp, Kind; }
        private class SpaceBullet { public float X, Y, Vx, Vy; public bool FromPlayer; public Color Col; }
        private float _shipX = 300f;
        private int _shipFireMs = 0;
        private int _alienSpawnMs = 0;
        private int _alienWave = 1;
        private bool _moveLeftDown = false;
        private bool _moveRightDown = false;
        private readonly List<AlienEnemy> _aliens = new List<AlienEnemy>();
        private readonly List<SpaceBullet> _bullets = new List<SpaceBullet>();

        // --- 5. Flappy Bird OLED ---
        private class FlappyPipe { public float X, GapY, GapH, Speed; public bool Scored; public float BobPhase; }
        private float _birdY = 120f;
        private float _birdVy = 0f;
        private int _pipeSpawnMs = 0;
        private readonly List<FlappyPipe> _pipes = new List<FlappyPipe>();

        // --- 6. Snake OLED ---
        private const int SnakeCols = 28;
        private const int SnakeRows = 16;
        private readonly List<Point> _snake = new List<Point>();
        private readonly Queue<int> _snakeDirQueue = new Queue<int>();
        private int _snakeDir = 0; // 0=R, 1=D, 2=L, 3=U
        private Point _snakeApple;
        private Point _snakeGoldApple;
        private bool _hasGoldApple = false;
        private int _goldAppleLifeMs = 0;
        private int _snakeStepAccumMs = 0;
        private Point _snakePrevTail;
        private int _snakeCurrentStepMs = 118;

        // --- 7. 4096 OLED Puzzle ---
        private int[,] _grid4096 = new int[4, 4];
        private float[,] _pop4096 = new float[4, 4];
        private int _maxTile4096 = 2;
        private Point _swipeStart4096;
        private bool _swiping4096 = false;

        // --- 8. Arkanoid OLED ---
        private class ArkaBrick { public float X, Y, W, H; public int Hp, MaxHp; public Color Col; }
        private class ArkaBall { public float X, Y, Vx, Vy, R; }
        private class ArkaPower { public float X, Y, Vy; public int Kind; } // 0=Wide, 1=MultiBall
        private float _paddleX = 300f;
        private float _paddleW = 92f;
        private int _paddleWideMs = 0;
        private int _arkaLevel = 1;
        private readonly List<ArkaBrick> _bricks = new List<ArkaBrick>();
        private readonly List<ArkaBall> _balls = new List<ArkaBall>();
        private readonly List<ArkaPower> _powers = new List<ArkaPower>();

        public void StartArcadeMode(OledActivityMode mode)
        {
            if (mode == OledActivityMode.SpaceAlien5Min) StartSpaceAlien5Min();
            else if (mode == OledActivityMode.FlappyBird5Min) StartFlappyBird5Min();
            else if (mode == OledActivityMode.Snake5Min) StartSnake5Min();
            else if (mode == OledActivityMode.Puzzle40965Min) Start40965Min();
            else if (mode == OledActivityMode.Arkanoid5Min) StartArkanoid5Min();
        }

        public void StartSpaceAlien5Min()
        {
            InitArcadeBase(OledActivityMode.SpaceAlien5Min);
            _shipX = Math.Max(40f, Width * 0.5f);
            _shipFireMs = 0;
            _alienSpawnMs = 150;
            _alienWave = 1;
            _moveLeftDown = false;
            _moveRightDown = false;
            _aliens.Clear();
            _bullets.Clear();
            SpawnAlienWave();
            Cursor = Cursors.Cross;
            Focus();
            StartHiResGameLoop();
            Invalidate();
        }

        public void StartFlappyBird5Min()
        {
            InitArcadeBase(OledActivityMode.FlappyBird5Min);
            _birdY = Math.Max(60f, Height * 0.45f);
            _birdVy = -4.2f;
            _pipeSpawnMs = 300;
            _pipes.Clear();
            Cursor = Cursors.Hand;
            Focus();
            StartHiResGameLoop();
            Invalidate();
        }

        public void StartSnake5Min()
        {
            InitArcadeBase(OledActivityMode.Snake5Min);
            _snake.Clear();
            _snakeDirQueue.Clear();
            _snakeDir = 0;
            _snakeStepAccumMs = 0;
            _snakeCurrentStepMs = 118;
            int cy = SnakeRows / 2;
            int cx = 8;
            for (int i = 0; i < 4; i++) _snake.Add(new Point(cx - i, cy));
            _snakePrevTail = _snake[_snake.Count - 1];
            _hasGoldApple = false;
            _goldAppleLifeMs = 0;
            SpawnSnakeApple();
            Cursor = Cursors.Default;
            Focus();
            StartHiResGameLoop();
            Invalidate();
        }

        public void Start40965Min()
        {
            InitArcadeBase(OledActivityMode.Puzzle40965Min);
            _grid4096 = new int[4, 4];
            _pop4096 = new float[4, 4];
            _maxTile4096 = 2;
            Spawn4096Tile();
            Spawn4096Tile();
            Cursor = Cursors.Hand;
            Focus();
            StartHiResGameLoop();
            Invalidate();
        }

        public void StartArkanoid5Min()
        {
            InitArcadeBase(OledActivityMode.Arkanoid5Min);
            _paddleX = Math.Max(60f, Width * 0.5f);
            _paddleW = 88f;
            _paddleWideMs = 0;
            _arkaLevel = 1;
            _moveLeftDown = false;
            _moveRightDown = false;
            _powers.Clear();
            _balls.Clear();
            BuildArkaBricks();
            SpawnArkaBall(false);
            Cursor = Cursors.SizeWE;
            Focus();
            StartHiResGameLoop();
            Invalidate();
        }

        private void InitArcadeBase(OledActivityMode m)
        {
            _mode = m;
            _lastStartedMode = m;
            _isGameOver = false;
            _gameOverReason = "";
            _score = 0;
            _combo = 1;
            _bestCombo = 1;
            _elapsedMs = 0;
            _rings.Clear();
            _floatTexts.Clear();
            _keySparks.Clear();
            _txtTypingInput.Visible = false;
            _btnRetryGame.Visible = false;
            _btnFinishEarly.Text = AppL10n.Pick(_langCode, "Dừng & Nhận Gold", "Stop & Claim Gold", "停止并领金币", "終了して報酬受取", "종료 및 골드 받기", "Stopp & Gold holen", "Arrêter & Prendre Or", "Parar y Reclamar Oro");
            _btnFinishEarly.Visible = true;
            LayoutSubControls();
        }

        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData & Keys.KeyCode)
            {
                case Keys.Up:
                case Keys.Down:
                case Keys.Left:
                case Keys.Right:
                case Keys.Space:
                case Keys.W:
                case Keys.A:
                case Keys.S:
                case Keys.D:
                    return true;
            }
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (_mode == OledActivityMode.None) return;

            if (e.KeyCode == Keys.Escape)
            {
                e.Handled = true;
                FinishCurrentGame(false);
                return;
            }
            if (_isGameOver && e.KeyCode == Keys.R)
            {
                e.Handled = true;
                _btnRetryGame.PerformClick();
                return;
            }
            if (_isGameOver) return;

            if (_mode == OledActivityMode.SpaceAlien5Min || _mode == OledActivityMode.Arkanoid5Min)
            {
                if (e.KeyCode == Keys.Left || e.KeyCode == Keys.A) { _moveLeftDown = true; e.Handled = true; }
                else if (e.KeyCode == Keys.Right || e.KeyCode == Keys.D) { _moveRightDown = true; e.Handled = true; }
                else if (e.KeyCode == Keys.Space && _mode == OledActivityMode.SpaceAlien5Min)
                {
                    FirePlayerLaser(true);
                    e.Handled = true;
                }
            }
            else if (_mode == OledActivityMode.FlappyBird5Min)
            {
                if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Up || e.KeyCode == Keys.W)
                {
                    FlapBird();
                    e.Handled = true;
                }
            }
            else if (_mode == OledActivityMode.Snake5Min)
            {
                int nd = -1;
                if (e.KeyCode == Keys.Right || e.KeyCode == Keys.D) nd = 0;
                else if (e.KeyCode == Keys.Down || e.KeyCode == Keys.S) nd = 1;
                else if (e.KeyCode == Keys.Left || e.KeyCode == Keys.A) nd = 2;
                else if (e.KeyCode == Keys.Up || e.KeyCode == Keys.W) nd = 3;
                if (nd >= 0)
                {
                    QueueSnakeDir(nd);
                    e.Handled = true;
                }
            }
            else if (_mode == OledActivityMode.Puzzle40965Min)
            {
                int dir = -1;
                if (e.KeyCode == Keys.Left || e.KeyCode == Keys.A) dir = 0;
                else if (e.KeyCode == Keys.Right || e.KeyCode == Keys.D) dir = 1;
                else if (e.KeyCode == Keys.Up || e.KeyCode == Keys.W) dir = 2;
                else if (e.KeyCode == Keys.Down || e.KeyCode == Keys.S) dir = 3;
                if (dir >= 0)
                {
                    Move4096(dir);
                    e.Handled = true;
                }
            }
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.A) _moveLeftDown = false;
            else if (e.KeyCode == Keys.Right || e.KeyCode == Keys.D) _moveRightDown = false;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (_mode == OledActivityMode.None || _isGameOver) return;
            Focus();
            if (e.Button == MouseButtons.Left)
            {
                if (_mode == OledActivityMode.FlappyBird5Min) FlapBird();
                else if (_mode == OledActivityMode.SpaceAlien5Min) FirePlayerLaser(true);
                else if (_mode == OledActivityMode.Puzzle40965Min) { _swipeStart4096 = e.Location; _swiping4096 = true; }
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_mode == OledActivityMode.Puzzle40965Min && _swiping4096 && !_isGameOver)
            {
                _swiping4096 = false;
                int dx = e.X - _swipeStart4096.X;
                int dy = e.Y - _swipeStart4096.Y;
                if (Math.Abs(dx) >= 18 || Math.Abs(dy) >= 18)
                {
                    if (Math.Abs(dx) > Math.Abs(dy)) Move4096(dx < 0 ? 0 : 1);
                    else Move4096(dy < 0 ? 2 : 3);
                }
            }
        }

        private void HandleArcadeMouseMove(int x, int y)
        {
            float padW = Math.Max(300f, Width);
            if (_mode == OledActivityMode.SpaceAlien5Min)
                _shipX = Math.Max(26f, Math.Min(padW - 26f, x));
            else if (_mode == OledActivityMode.Arkanoid5Min)
                _paddleX = Math.Max(_paddleW * 0.5f + 8f, Math.Min(padW - _paddleW * 0.5f - 8f, x));
        }

        private void TickArcadeGame(int dt, float s)
        {
            if (_elapsedMs >= FiveMinutesMs) { FinishCurrentGame(true); return; }

            if (_mode == OledActivityMode.SpaceAlien5Min) TickSpaceAlien(dt, s);
            else if (_mode == OledActivityMode.FlappyBird5Min) TickFlappyBird(dt, s);
            else if (_mode == OledActivityMode.Snake5Min) TickSnake(dt);
            else if (_mode == OledActivityMode.Puzzle40965Min) Tick4096Anim(s);
            else if (_mode == OledActivityMode.Arkanoid5Min) TickArkanoid(dt, s);

            Invalidate();
        }

        private void Tick4096Anim(float s)
        {
            for (int r = 0; r < 4; r++)
            {
                for (int c = 0; c < 4; c++)
                {
                    float v = _pop4096[r, c];
                    if (v > 0.01f)
                        _pop4096[r, c] = Math.Max(0f, v - 0.14f * s);
                }
            }
        }

        // ==================== 4. SPACE ALIEN ====================
        private void SpawnAlienWave()
        {
            float w = Math.Max(340f, Width);
            int cols = Math.Min(9, 5 + _alienWave / 2);
            float spacing = Math.Min(56f, (w - 80f) / Math.Max(1, cols));
            float startX = (w - (cols - 1) * spacing) * 0.5f;
            int rows = _alienWave >= 3 ? 2 : 1;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int hp = (r == 0 && _alienWave >= 2) ? 2 : 1;
                    if (_alienWave >= 5 && c == cols / 2) hp = 3;
                    _aliens.Add(new AlienEnemy
                    {
                        X = startX + c * spacing,
                        Y = 58f + r * 32f,
                        Vx = (1.6f + Math.Min(3.2f, _alienWave * 0.35f)) * ((r % 2 == 0) ? 1f : -1f),
                        W = 24f,
                        H = 18f,
                        Hp = hp,
                        MaxHp = hp,
                        Kind = hp >= 3 ? 2 : (hp == 2 ? 1 : 0)
                    });
                }
            }
        }

        private void FirePlayerLaser(bool manualBoost)
        {
            float y = Math.Max(120f, Height - 32f);
            _bullets.Add(new SpaceBullet { X = _shipX - 7f, Y = y - 10f, Vx = 0f, Vy = -9.5f, FromPlayer = true, Col = Color.FromArgb(0, 240, 255) });
            _bullets.Add(new SpaceBullet { X = _shipX + 7f, Y = y - 10f, Vx = 0f, Vy = -9.5f, FromPlayer = true, Col = Color.FromArgb(0, 240, 255) });
            if (manualBoost) SoundFx.PlayClick();
        }

        private void TickSpaceAlien(int dt, float s)
        {
            float w = Math.Max(320f, Width);
            float h = Math.Max(220f, Height);
            if (_moveLeftDown) _shipX -= 7.5f * s;
            if (_moveRightDown) _shipX += 7.5f * s;
            _shipX = Math.Max(24f, Math.Min(w - 24f, _shipX));

            _shipFireMs -= dt;
            if (_shipFireMs <= 0)
            {
                FirePlayerLaser(false);
                _shipFireMs = Math.Max(180, 280 - _alienWave * 10);
            }

            float shipY = h - 24f;
            for (int i = _aliens.Count - 1; i >= 0; i--)
            {
                AlienEnemy a = _aliens[i];
                a.X += a.Vx * s;
                a.Y += (0.12f + Math.Min(0.32f, _alienWave * 0.035f)) * s;
                if (a.X < 24f || a.X > w - 24f) { a.Vx = -a.Vx; a.X = Math.Max(24f, Math.Min(w - 24f, a.X)); a.Y += 6f; }

                int fireChance = (int)Math.Max(1, Math.Round(Math.Min(45, 7 + _alienWave * 4) * s));
                if (_rng.Next(1000) < fireChance)
                {
                    float bSpeed = 4.5f + Math.Min(3.8f, _alienWave * 0.45f);
                    _bullets.Add(new SpaceBullet { X = a.X, Y = a.Y + 10f, Vx = (float)(_rng.NextDouble() * 1.2 - 0.6), Vy = bSpeed, FromPlayer = false, Col = Color.FromArgb(244, 63, 94) });
                }

                if ((Math.Abs(a.X - _shipX) < 22f && Math.Abs(a.Y - shipY) < 18f) || a.Y >= shipY - 6f)
                {
                    TriggerGameOver("PHI THUYỀN BỊ ALIEN TẤN CÔNG!");
                    return;
                }
            }

            for (int i = _bullets.Count - 1; i >= 0; i--)
            {
                SpaceBullet b = _bullets[i];
                b.X += b.Vx * s;
                b.Y += b.Vy * s;
                if (b.Y < 42f || b.Y > h + 10f) { _bullets.RemoveAt(i); continue; }

                if (b.FromPlayer)
                {
                    bool hit = false;
                    for (int j = _aliens.Count - 1; j >= 0; j--)
                    {
                        AlienEnemy a = _aliens[j];
                        if (Math.Abs(b.X - a.X) <= a.W * 0.62f && Math.Abs(b.Y - a.Y) <= a.H * 0.62f)
                        {
                            hit = true;
                            a.Hp--;
                            if (a.Hp <= 0)
                            {
                                _aliens.RemoveAt(j);
                                int pts = (a.Kind + 1) * 15 + Math.Min(20, _combo * 2);
                                _score += pts;
                                _combo = Math.Min(10, _combo + 1);
                                if (_combo > _bestCombo) _bestCombo = _combo;
                                SoundFx.PlayHit();
                                Color killCol = a.Kind == 2 ? Color.Gold : Color.FromArgb(52, 211, 153);
                                AddGlowRing(a.X, a.Y, killCol);
                                AddBurstSparks(a.X, a.Y, killCol, 8, "");
                                _floatTexts.Add(new FloatText { X = a.X, Y = a.Y - 8f, Alpha = 255f, Text = "+" + pts, Color = killCol });
                            }
                            else
                            {
                                SoundFx.PlayClick();
                            }
                            break;
                        }
                    }
                    if (hit) _bullets.RemoveAt(i);
                }
                else
                {
                    if (Math.Abs(b.X - _shipX) < 14f && Math.Abs(b.Y - shipY) < 12f)
                    {
                        AddGlowRing(_shipX, shipY, Color.FromArgb(244, 63, 94));
                        TriggerGameOver("TRÚNG ĐẠN LASER CỦA ALIEN!");
                        return;
                    }
                }
            }

            if (_aliens.Count == 0)
            {
                _alienSpawnMs -= dt;
                if (_alienSpawnMs <= 0)
                {
                    _alienWave++;
                    _score += 50;
                    SoundFx.PlaySelect();
                    _floatTexts.Add(new FloatText { X = w * 0.5f, Y = 90f, Alpha = 255f, Text = "WAVE " + _alienWave + " (+50)", Color = Color.Gold });
                    SpawnAlienWave();
                    _alienSpawnMs = 350;
                }
            }
        }

        // ==================== 5. FLAPPY BIRD OLED ====================
        private void FlapBird()
        {
            _birdVy = -6.3f;
            SoundFx.PlayClick();
            AddGlowRing(Math.Max(70f, Width * 0.24f), _birdY, Color.FromArgb(45, 212, 191));
        }

        private void TickFlappyBird(int dt, float s)
        {
            float w = Math.Max(320f, Width);
            float h = Math.Max(220f, Height);
            float birdX = Math.Max(70f, w * 0.24f);

            _birdVy += 0.44f * s;
            _birdY += _birdVy * s;

            if (_birdY < 56f || _birdY > h - 14f)
            {
                TriggerGameOver("CHIM CHẠM TRẦN / MẶT ĐẤT!");
                return;
            }

            int pipesPassed = _score / 20;
            float speed = 4.2f + Math.Min(3.4f, pipesPassed * 0.14f);
            float gapH = Math.Max(76f, 108f - pipesPassed * 1.1f);

            _pipeSpawnMs -= dt;
            if (_pipeSpawnMs <= 0)
            {
                float minCenter = 60f + gapH * 0.5f + 16f;
                float maxCenter = Math.Max(minCenter + 12f, h - gapH * 0.5f - 20f);
                float gy = minCenter + (float)_rng.NextDouble() * (maxCenter - minCenter);
                _pipes.Add(new FlappyPipe { X = w + 34f, GapY = gy, GapH = gapH, Speed = speed, BobPhase = (float)(_rng.NextDouble() * Math.PI * 2) });
                _pipeSpawnMs = Math.Max(920, 1550 - pipesPassed * 24);
            }

            for (int i = _pipes.Count - 1; i >= 0; i--)
            {
                FlappyPipe p = _pipes[i];
                p.X -= speed * s;
                if (pipesPassed >= 6)
                {
                    p.BobPhase += 0.055f * s;
                    p.GapY += (float)Math.Sin(p.BobPhase) * 1.15f * s;
                }

                float pipeW = 36f;
                if (birdX + 10f > p.X && birdX - 10f < p.X + pipeW)
                {
                    if (_birdY - 10f < p.GapY - p.GapH * 0.5f || _birdY + 10f > p.GapY + p.GapH * 0.5f)
                    {
                        AddGlowRing(birdX, _birdY, Color.FromArgb(244, 63, 94));
                        TriggerGameOver("ĐÂM VÀO ỐNG CỐNG!");
                        return;
                    }
                }
                if (!p.Scored && p.X + pipeW < birdX - 10f)
                {
                    p.Scored = true;
                    _score += 20;
                    _combo++;
                    if (_combo > _bestCombo) _bestCombo = _combo;
                    SoundFx.PlayHit();
                    AddBurstSparks(birdX, _birdY, Color.FromArgb(52, 211, 153), 5, "");
                    _floatTexts.Add(new FloatText { X = birdX, Y = _birdY - 18f, Alpha = 255f, Text = "+20!", Color = Color.FromArgb(52, 211, 153) });
                }
                if (p.X + pipeW < -20f) _pipes.RemoveAt(i);
            }
        }

        // ==================== 6. SNAKE OLED ====================
        private void QueueSnakeDir(int nd)
        {
            int curLast = _snakeDirQueue.Count > 0 ? _snakeDirQueue.ToArray()[_snakeDirQueue.Count - 1] : _snakeDir;
            if ((curLast + 2) % 4 == nd || curLast == nd) return;
            if (_snakeDirQueue.Count < 2) _snakeDirQueue.Enqueue(nd);
        }

        private void SpawnSnakeApple()
        {
            for (int tries = 0; tries < 120; tries++)
            {
                Point p = new Point(_rng.Next(SnakeCols), _rng.Next(SnakeRows));
                if (!_snake.Contains(p)) { _snakeApple = p; break; }
            }
            if (!_hasGoldApple && _snake.Count >= 7 && _rng.Next(100) < 28)
            {
                for (int tries = 0; tries < 60; tries++)
                {
                    Point g = new Point(_rng.Next(SnakeCols), _rng.Next(SnakeRows));
                    if (!_snake.Contains(g) && g != _snakeApple)
                    {
                        _snakeGoldApple = g;
                        _hasGoldApple = true;
                        _goldAppleLifeMs = 6500;
                        break;
                    }
                }
            }
        }

        private void TickSnake(int dt)
        {
            if (_hasGoldApple)
            {
                _goldAppleLifeMs -= dt;
                if (_goldAppleLifeMs <= 0) _hasGoldApple = false;
            }

            int stepMs = Math.Max(56, 118 - (_snake.Count - 4) * 3);
            _snakeCurrentStepMs = stepMs;
            _snakeStepAccumMs += dt;
            if (_snakeStepAccumMs < stepMs) return;
            _snakeStepAccumMs -= stepMs;
            if (_snakeStepAccumMs >= stepMs) _snakeStepAccumMs = 0;

            if (_snakeDirQueue.Count > 0) _snakeDir = _snakeDirQueue.Dequeue();

            Point head = _snake[0];
            _snakePrevTail = _snake[_snake.Count - 1];
            int dx = _snakeDir == 0 ? 1 : (_snakeDir == 2 ? -1 : 0);
            int dy = _snakeDir == 1 ? 1 : (_snakeDir == 3 ? -1 : 0);
            Point next = new Point(head.X + dx, head.Y + dy);

            if (next.X < 0 || next.X >= SnakeCols || next.Y < 0 || next.Y >= SnakeRows)
            {
                TriggerGameOver("RẮN ĐỤNG TƯỜNG!");
                return;
            }

            bool ateApple = (next == _snakeApple);
            bool ateGold = (_hasGoldApple && next == _snakeGoldApple);
            int bodyLimit = (ateApple || ateGold) ? _snake.Count : _snake.Count - 1;
            for (int i = 0; i < bodyLimit; i++)
            {
                if (_snake[i] == next)
                {
                    TriggerGameOver("RẮN TỰ CẮN VÀO THÂN!");
                    return;
                }
            }

            _snake.Insert(0, next);
            if (ateApple)
            {
                int gained = 18 + Math.Min(24, _snake.Count);
                _score += gained;
                _combo++;
                if (_combo > _bestCombo) _bestCombo = _combo;
                SoundFx.PlayHit();
                float cw = Math.Max(8f, (Width - 48f) / SnakeCols);
                float ch = Math.Max(8f, (Height - 70f) / SnakeRows);
                AddBurstSparks(24f + next.X * cw + cw * 0.5f, 56f + next.Y * ch + ch * 0.5f, Color.FromArgb(244, 63, 94), 6, "");
                SpawnSnakeApple();
            }
            else if (ateGold)
            {
                _hasGoldApple = false;
                _score += 60;
                _combo += 2;
                if (_combo > _bestCombo) _bestCombo = _combo;
                SoundFx.PlaySelect();
                float cw = Math.Max(8f, (Width - 48f) / SnakeCols);
                float ch = Math.Max(8f, (Height - 70f) / SnakeRows);
                AddBurstSparks(24f + next.X * cw + cw * 0.5f, 56f + next.Y * ch + ch * 0.5f, Color.Gold, 10, "");
            }
            else
            {
                _snake.RemoveAt(_snake.Count - 1);
            }
        }

        // ==================== 7. 4096 OLED PUZZLE ====================
        private void Spawn4096Tile()
        {
            var empties = new List<Point>();
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 4; c++)
                    if (_grid4096[r, c] == 0) empties.Add(new Point(c, r));
            if (empties.Count == 0) return;
            Point p = empties[_rng.Next(empties.Count)];
            _grid4096[p.Y, p.X] = _rng.Next(100) < 82 ? 2 : 4;
            _pop4096[p.Y, p.X] = 0.85f;
        }

        private bool HasAny4096Move()
        {
            for (int r = 0; r < 4; r++)
            {
                for (int c = 0; c < 4; c++)
                {
                    int v = _grid4096[r, c];
                    if (v == 0) return true;
                    if (r < 3 && _grid4096[r + 1, c] == v) return true;
                    if (c < 3 && _grid4096[r, c + 1] == v) return true;
                }
            }
            return false;
        }

        public void Move4096(int dir) // 0=Left, 1=Right, 2=Up, 3=Down
        {
            if (_mode != OledActivityMode.Puzzle40965Min || _isGameOver) return;
            bool moved = false;
            int gained = 0;

            for (int line = 0; line < 4; line++)
            {
                int[] vals = new int[4];
                for (int i = 0; i < 4; i++)
                {
                    int r = (dir == 0 || dir == 1) ? line : (dir == 2 ? i : 3 - i);
                    int c = (dir == 2 || dir == 3) ? line : (dir == 0 ? i : 3 - i);
                    vals[i] = _grid4096[r, c];
                }

                var compacted = new List<int>(4);
                for (int i = 0; i < 4; i++) if (vals[i] != 0) compacted.Add(vals[i]);
                var merged = new int[4];
                int outIdx = 0;
                for (int i = 0; i < compacted.Count; i++)
                {
                    if (i + 1 < compacted.Count && compacted[i] == compacted[i + 1])
                    {
                        int nv = compacted[i] * 2;
                        merged[outIdx++] = nv;
                        gained += nv;
                        if (nv > _maxTile4096) _maxTile4096 = nv;
                        i++;
                    }
                    else
                    {
                        merged[outIdx++] = compacted[i];
                    }
                }

                for (int i = 0; i < 4; i++)
                {
                    int r = (dir == 0 || dir == 1) ? line : (dir == 2 ? i : 3 - i);
                    int c = (dir == 2 || dir == 3) ? line : (dir == 0 ? i : 3 - i);
                    if (_grid4096[r, c] != merged[i])
                    {
                        moved = true;
                        if (merged[i] > _grid4096[r, c] && merged[i] >= 4) _pop4096[r, c] = 1.0f;
                    }
                    _grid4096[r, c] = merged[i];
                }
            }

            if (moved)
            {
                _score += gained;
                if (gained > 0)
                {
                    _combo++;
                    if (_combo > _bestCombo) _bestCombo = _combo;
                    SoundFx.PlaySelect();
                }
                else
                {
                    SoundFx.PlayClick();
                }
                Spawn4096Tile();
                if (!HasAny4096Move())
                {
                    Invalidate();
                    TriggerGameOver("HẾT NƯỚC ĐI — KHÔNG THỂ GHÉP THÊM!");
                    return;
                }
                Invalidate();
            }
        }

        // ==================== 8. ARKANOID OLED ====================
        private void BuildArkaBricks()
        {
            _bricks.Clear();
            float w = Math.Max(340f, Width);
            int cols = 9;
            int rows = Math.Min(6, 4 + _arkaLevel / 2);
            float padX = 24f;
            float gap = 5f;
            float bw = (w - padX * 2f - gap * (cols - 1)) / cols;
            float bh = 16f;
            Color[] rowCols = new Color[]
            {
                Color.FromArgb(244, 63, 94), Color.FromArgb(251, 146, 60),
                Color.FromArgb(250, 204, 21), Color.FromArgb(52, 211, 153),
                Color.FromArgb(56, 189, 248), Color.FromArgb(168, 85, 247)
            };
            for (int r = 0; r < rows; r++)
            {
                int hp = (r == 0 && _arkaLevel >= 2) ? 3 : ((r <= 1 && _arkaLevel >= 1) ? 2 : 1);
                for (int c = 0; c < cols; c++)
                {
                    _bricks.Add(new ArkaBrick
                    {
                        X = padX + c * (bw + gap),
                        Y = 58f + r * (bh + gap),
                        W = bw,
                        H = bh,
                        Hp = hp,
                        MaxHp = hp,
                        Col = rowCols[r % rowCols.Length]
                    });
                }
            }
        }

        private void SpawnArkaBall(bool multiOffset)
        {
            float h = Math.Max(220f, Height);
            float spd = 5.4f + Math.Min(3.4f, _arkaLevel * 0.55f);
            float ang = multiOffset ? -1.1f : -1.28f;
            _balls.Add(new ArkaBall
            {
                X = _paddleX + (multiOffset ? 8f : 0f),
                Y = h - 38f,
                Vx = (float)Math.Cos(ang) * spd * (_rng.Next(2) == 0 ? 1f : -1f),
                Vy = (float)Math.Sin(ang) * spd,
                R = 6.5f
            });
        }

        private void TickArkanoid(int dt, float s)
        {
            float w = Math.Max(320f, Width);
            float h = Math.Max(220f, Height);
            if (_paddleWideMs > 0)
            {
                _paddleWideMs -= dt;
                if (_paddleWideMs <= 0) _paddleW = 88f;
            }
            if (_moveLeftDown) _paddleX -= 8.5f * s;
            if (_moveRightDown) _paddleX += 8.5f * s;
            _paddleX = Math.Max(_paddleW * 0.5f + 8f, Math.Min(w - _paddleW * 0.5f - 8f, _paddleX));

            float paddleY = h - 22f;

            for (int pi = _powers.Count - 1; pi >= 0; pi--)
            {
                ArkaPower pw = _powers[pi];
                pw.Y += pw.Vy * s;
                if (Math.Abs(pw.X - _paddleX) <= _paddleW * 0.55f && Math.Abs(pw.Y - paddleY) <= 14f)
                {
                    SoundFx.PlaySelect();
                    if (pw.Kind == 0) { _paddleW = 132f; _paddleWideMs = 8000; }
                    else if (_balls.Count < 4) SpawnArkaBall(true);
                    _powers.RemoveAt(pi);
                }
                else if (pw.Y > h + 15f)
                {
                    _powers.RemoveAt(pi);
                }
            }

            for (int bi = _balls.Count - 1; bi >= 0; bi--)
            {
                ArkaBall b = _balls[bi];
                b.X += b.Vx * s;
                b.Y += b.Vy * s;

                if (b.X - b.R < 6f) { b.X = 6f + b.R; b.Vx = Math.Abs(b.Vx); }
                if (b.X + b.R > w - 6f) { b.X = w - 6f - b.R; b.Vx = -Math.Abs(b.Vx); }
                if (b.Y - b.R < 52f) { b.Y = 52f + b.R; b.Vy = Math.Abs(b.Vy); }

                if (b.Vy > 0f && b.Y + b.R >= paddleY - 5f && b.Y - b.R <= paddleY + 7f &&
                    b.X >= _paddleX - _paddleW * 0.5f - 6f && b.X <= _paddleX + _paddleW * 0.5f + 6f)
                {
                    float offset = (b.X - _paddleX) / Math.Max(10f, _paddleW * 0.5f);
                    float speed = (float)Math.Sqrt(b.Vx * b.Vx + b.Vy * b.Vy);
                    speed = Math.Min(9.8f, speed * 1.015f);
                    double bounceAng = Math.Max(-2.55, Math.Min(-0.58, -Math.PI * 0.5 + offset * 1.05));
                    b.Vx = (float)Math.Cos(bounceAng) * speed;
                    b.Vy = (float)Math.Sin(bounceAng) * speed;
                    b.Y = paddleY - 5f - b.R;
                    SoundFx.PlayClick();
                }

                for (int k = _bricks.Count - 1; k >= 0; k--)
                {
                    ArkaBrick br = _bricks[k];
                    if (b.X + b.R >= br.X && b.X - b.R <= br.X + br.W && b.Y + b.R >= br.Y && b.Y - b.R <= br.Y + br.H)
                    {
                        float overlapL = (b.X + b.R) - br.X;
                        float overlapR = (br.X + br.W) - (b.X - b.R);
                        float overlapT = (b.Y + b.R) - br.Y;
                        float overlapB = (br.Y + br.H) - (b.Y - b.R);
                        if (Math.Min(overlapL, overlapR) < Math.Min(overlapT, overlapB)) b.Vx = -b.Vx;
                        else b.Vy = -b.Vy;

                        br.Hp--;
                        if (br.Hp <= 0)
                        {
                            _bricks.RemoveAt(k);
                            int pts = br.MaxHp * 15 + Math.Min(15, _combo);
                            _score += pts;
                            _combo++;
                            if (_combo > _bestCombo) _bestCombo = _combo;
                            SoundFx.PlayHit();
                            AddGlowRing(br.X + br.W * 0.5f, br.Y + br.H * 0.5f, br.Col);
                            AddBurstSparks(br.X + br.W * 0.5f, br.Y + br.H * 0.5f, br.Col, 6, "");
                            if (_rng.Next(100) < 16)
                                _powers.Add(new ArkaPower { X = br.X + br.W * 0.5f, Y = br.Y + br.H, Vy = 3.0f, Kind = _rng.Next(2) });
                        }
                        else
                        {
                            _score += 5;
                            SoundFx.PlayClick();
                        }
                        break;
                    }
                }

                if (b.Y > h + 16f) _balls.RemoveAt(bi);
            }

            if (_balls.Count == 0)
            {
                TriggerGameOver("ĐỂ RƠI BÓNG KHỎI THANH HỨNG!");
                return;
            }
            if (_bricks.Count == 0)
            {
                _arkaLevel++;
                _score += 100;
                SoundFx.PlaySelect();
                BuildArkaBricks();
                _balls.Clear();
                SpawnArkaBall(false);
            }
        }

        // ==================== ARCADE RENDERERS ====================
        private void PaintArcadeGame(Graphics g)
        {
            int secLeft = Math.Max(0, (FiveMinutesMs - _elapsedMs + 999) / 1000);
            int goldNow = CalculateGoldFromScore(_score, false);
            int bestHud = Math.Max(_score, _previousHighScore);

            // Lightweight twinkling OLED starfield backdrop for Space / Flappy / Arkanoid depth (zero bitmap allocations)
            using (var starBr = new SolidBrush(Color.FromArgb(65, 148, 163, 184)))
            {
                int wSafe = Math.Max(320, Width);
                int hSafe = Math.Max(200, Height - 60);
                int tickShift = (_elapsedMs / 85);
                for (int si = 0; si < 18; si++)
                {
                    int sx = ((si * 97 + tickShift * (1 + (si % 2))) % (wSafe - 16)) + 8;
                    int sy = 56 + ((si * 53) % Math.Max(40, hSafe));
                    g.FillEllipse(starBr, sx, sy, (si % 3 == 0) ? 2.5f : 1.5f, (si % 3 == 0) ? 2.5f : 1.5f);
                }
            }

            SolidBrush cyanBr = GetGameBrush(Color.FromArgb(0, 240, 255));
            SolidBrush goldBr = GetGameBrush(Color.FromArgb(251, 191, 36));
            {
                string title;
                string hint;
                if (_mode == OledActivityMode.SpaceAlien5Min)
                {
                    title = string.Format(AppL10n.Pick(_langCode,
                        "BẮN ALIEN 5P • ĐIỂM: {0} (KỶ LỤC {1})  WAVE {2}  |  +{3} GOLD",
                        "SPACE ALIEN 5M • SCORE: {0} (BEST {1})  WAVE {2}  |  +{3} GOLD",
                        "太空大战 5分钟 • 分数: {0} (最高 {1})  第{2}波  |  +{3} 金币",
                        "宇宙迎撃 5分 • スコア: {0} (最高 {1}) WAVE {2} | +{3} G",
                        "우주 슈터 5분 • 점수: {0} (최고 {1}) 웨이브 {2} | +{3} G",
                        "ALIEN SHOOTER • PUNKTE: {0} (BEST {1}) WELLE {2} | +{3} GOLD",
                        "TIR ALIEN 5M • SCORE: {0} (REC {1}) VAGUE {2} | +{3} OR",
                        "NAVES ALIEN 5M • PTS: {0} (RÉC {1}) OLEADA {2} | +{3} ORO"), _score, bestHud, _alienWave, goldNow);
                    hint = string.Format(AppL10n.Pick(_langCode,
                        "Còn: {0:00}:{1:00}  •  Chuột / A-D để né đạn & bắn rụng hạm đội Alien!",
                        "Left: {0:00}:{1:00}  •  Mouse / A-D to dodge lasers & shoot down Alien waves!",
                        "剩余: {0:00}:{1:00}  •  鼠标 / A-D 控制战机躲避激光并击退外星舰队！",
                        "残り: {0:00}:{1:00}  •  マウス / A-D でレーザー回避＆撃墜！",
                        "남음: {0:00}:{1:00}  •  마우스 / A-D로 레이저 회피 및 적 함대 격추!",
                        "Rest: {0:00}:{1:00}  •  Maus / A-D ausweichen & Aliens abschießen!",
                        "Reste: {0:00}:{1:00}  •  Souris / A-D esquiver et tirer sur les aliens !",
                        "Restante: {0:00}:{1:00}  •  Ratón / A-D esquiva láseres y dispara!"), secLeft / 60, secLeft % 60);
                }
                else if (_mode == OledActivityMode.FlappyBird5Min)
                {
                    title = string.Format(AppL10n.Pick(_langCode,
                        "FLAPPY BIRD OLED • ĐIỂM: {0} (KỶ LỤC {1})  COMBO: x{2}  |  +{3} GOLD",
                        "FLAPPY BIRD OLED • SCORE: {0} (BEST {1})  COMBO: x{2}  |  +{3} GOLD",
                        "FLAPPY BIRD OLED • 分数: {0} (最高 {1})  连击: x{2}  |  +{3} 金币",
                        "FLAPPY BIRD OLED • スコア: {0} (最高 {1}) コンボ x{2} | +{3} G",
                        "FLAPPY BIRD OLED • 점수: {0} (최고 {1}) 콤보 x{2} | +{3} G",
                        "FLAPPY BIRD OLED • PUNKTE: {0} (BEST {1}) KOMBO x{2} | +{3} G",
                        "FLAPPY BIRD OLED • SCORE: {0} (REC {1}) COMBO x{2} | +{3} OR",
                        "FLAPPY BIRD OLED • PTS: {0} (RÉC {1}) COMBO x{2} | +{3} ORO"), _score, bestHud, _combo, goldNow);
                    hint = string.Format(AppL10n.Pick(_langCode,
                        "Còn: {0:00}:{1:00}  •  Bấm Space / ↑ / Chuột trái để bay qua khe ống!",
                        "Left: {0:00}:{1:00}  •  Press Space / Up / Left Click to fly through pipe gaps!",
                        "剩余: {0:00}:{1:00}  •  空格 / ↑ / 左键点击振翅穿越管道！",
                        "残り: {0:00}:{1:00}  •  Space / ↑ / クリックでパイプをすり抜けよう！",
                        "남음: {0:00}:{1:00}  •  Space / ↑ / 좌클릭으로 파이프 통과!",
                        "Rest: {0:00}:{1:00}  •  Leertaste / ↑ / Klick zum Fliegen!",
                        "Reste: {0:00}:{1:00}  •  Espace / ↑ / Clic pour passer les tuyaux !",
                        "Restante: {0:00}:{1:00}  •  Espacio / ↑ / Clic para cruzar los tubos!"), secLeft / 60, secLeft % 60);
                }
                else if (_mode == OledActivityMode.Snake5Min)
                {
                    title = string.Format(AppL10n.Pick(_langCode,
                        "RẮN SĂN MỒI OLED • ĐIỂM: {0} (KỶ LỤC {1})  ĐỘ DÀI: {2}  |  +{3} GOLD",
                        "NEON SNAKE OLED • SCORE: {0} (BEST {1})  LEN: {2}  |  +{3} GOLD",
                        "霓虹贪吃蛇 • 分数: {0} (最高 {1})  长度: {2}  |  +{3} 金币",
                        "ネオンスネーク • スコア: {0} (最高 {1}) 長さ: {2} | +{3} G",
                        "네온 스네이크 • 점수: {0} (최고 {1}) 길이: {2} | +{3} G",
                        "NEON SNAKE OLED • PUNKTE: {0} (BEST {1}) LÄNGE: {2} | +{3} G",
                        "SERPENT NÉON • SCORE: {0} (REC {1}) LONG: {2} | +{3} OR",
                        "SERPIENTE NEÓN • PTS: {0} (RÉC {1}) LARGO: {2} | +{3} ORO"), _score, bestHud, _snake.Count, goldNow);
                    hint = string.Format(AppL10n.Pick(_langCode,
                        "Còn: {0:00}:{1:00}  •  Phím Mũi tên / WASD ăn táo — Đụng tường/thân = Game Over!",
                        "Left: {0:00}:{1:00}  •  Arrows / WASD eat apples — Hit wall/self = Game Over!",
                        "剩余: {0:00}:{1:00}  •  方向键 / WASD 吃苹果变长 — 撞墙或咬身即结束！",
                        "残り: {0:00}:{1:00}  •  矢印 / WASD で成長 — 壁や自分の体で終了！",
                        "남음: {0:00}:{1:00}  •  방향키 / WASD 사과 먹기 — 벽/몸 충돌 시 종료!",
                        "Rest: {0:00}:{1:00}  •  Pfeile / WASD Äpfel essen — Wand/Körper = Ende!",
                        "Reste: {0:00}:{1:00}  •  Flèches / WASD manger — Mur/corps = Game Over !",
                        "Restante: {0:00}:{1:00}  •  Flechas / WASD comer — ¡Muro/cuerpo = Fin!"), secLeft / 60, secLeft % 60);
                }
                else if (_mode == OledActivityMode.Puzzle40965Min)
                {
                    title = string.Format(AppL10n.Pick(_langCode,
                        "GHÉP SỐ 4096 OLED • ĐIỂM: {0} (KỶ LỤC {1})  Ô MAX: {2}  |  +{3} GOLD",
                        "4096 PUZZLE OLED • SCORE: {0} (BEST {1})  MAX: {2}  |  +{3} GOLD",
                        "OLED 4096 • 分数: {0} (最高 {1})  最大: {2}  |  +{3} 金币",
                        "4096 パズル • スコア: {0} (最高 {1}) 最大: {2} | +{3} G",
                        "4096 퍼즐 • 점수: {0} (최고 {1}) 최대: {2} | +{3} G",
                        "4096 PUZZLE • PUNKTE: {0} (BEST {1}) MAX: {2} | +{3} G",
                        "PUZZLE 4096 • SCORE: {0} (REC {1}) MAX: {2} | +{3} OR",
                        "PUZLE 4096 • PTS: {0} (RÉC {1}) MÁX: {2} | +{3} ORO"), _score, bestHud, _maxTile4096, goldNow);
                    hint = string.Format(AppL10n.Pick(_langCode,
                        "Còn: {0:00}:{1:00}  •  Phím Mũi tên / WASD hoặc Quẹt chuột để ghép bội số của 2!",
                        "Left: {0:00}:{1:00}  •  Arrows / WASD or Swipe to merge powers of 2!",
                        "剩余: {0:00}:{1:00}  •  方向键 / WASD 或鼠标滑动合并 2 的倍数！",
                        "残り: {0:00}:{1:00}  •  矢印 / WASD / スワイプで数字を合体！",
                        "남음: {0:00}:{1:00}  •  방향키 / WASD 또는 드래그로 숫자 합치기!",
                        "Rest: {0:00}:{1:00}  •  Pfeile / WASD / Wischen zum Vereinen!",
                        "Reste: {0:00}:{1:00}  •  Flèches / WASD / Glisser pour fusionner !",
                        "Restante: {0:00}:{1:00}  •  ¡Flechas / WASD / Deslizar para fusionar!"), secLeft / 60, secLeft % 60);
                }
                else
                {
                    title = string.Format(AppL10n.Pick(_langCode,
                        "PHÁ GẠCH ARKANOID • ĐIỂM: {0} (KỶ LỤC {1})  CẤP {2}  |  +{3} GOLD",
                        "ARKANOID OLED • SCORE: {0} (BEST {1})  LV {2}  |  +{3} GOLD",
                        "OLED 打砖块 • 分数: {0} (最高 {1})  第{2}关  |  +{3} 金币",
                        "ブロック崩し • スコア: {0} (最高 {1}) LV {2} | +{3} G",
                        "벽돌깨기 OLED • 점수: {0} (최고 {1}) LV {2} | +{3} G",
                        "ARKANOID OLED • PUNKTE: {0} (BEST {1}) LV {2} | +{3} G",
                        "ARKANOID OLED • SCORE: {0} (REC {1}) NIV {2} | +{3} OR",
                        "ARKANOID OLED • PTS: {0} (RÉC {1}) NV {2} | +{3} ORO"), _score, bestHud, _arkaLevel, goldNow);
                    hint = string.Format(AppL10n.Pick(_langCode,
                        "Còn: {0:00}:{1:00}  •  Chuột / A-D điều khiển thanh hứng — Đừng để rơi bóng!",
                        "Left: {0:00}:{1:00}  •  Mouse / A-D paddle — Don't drop the ball!",
                        "剩余: {0:00}:{1:00}  •  鼠标 / A-D 移动挡板 — 别让小球掉落！",
                        "残り: {0:00}:{1:00}  •  マウス / A-D で操作 — ボールを落とさないで！",
                        "남음: {0:00}:{1:00}  •  마우스 / A-D 패들 조작 — 공을 놓치지 마세요!",
                        "Rest: {0:00}:{1:00}  •  Maus / A-D Schläger — Ball nicht fallen lassen!",
                        "Reste: {0:00}:{1:00}  •  Souris / A-D raquette — Ne lâche pas la balle !",
                        "Restante: {0:00}:{1:00}  •  Ratón / A-D paleta — ¡No dejes caer la bola!"), secLeft / 60, secLeft % 60);
                }

                g.DrawString(title, HudFontCache, cyanBr, 14, 10);
                g.DrawString(hint, HudFontCache, goldBr, 14, 30);
            }

            if (_mode == OledActivityMode.SpaceAlien5Min)
            {
                float shipY = Height - 24f;
                PointF[] shipPts = new PointF[] { new PointF(_shipX, shipY - 14f), new PointF(_shipX - 15f, shipY + 8f), new PointF(_shipX, shipY + 2f), new PointF(_shipX + 15f, shipY + 8f) };
                using (var shipBr = new SolidBrush(Color.FromArgb(0, 240, 255))) g.FillPolygon(shipBr, shipPts);
                foreach (var b in _bullets)
                {
                    using (var br = new SolidBrush(b.Col))
                        g.FillRectangle(br, b.X - 2f, b.Y - 6f, 4f, 12f);
                }
                foreach (var a in _aliens)
                {
                    Color ac = a.Hp >= 3 ? Color.Gold : (a.Hp == 2 ? Color.FromArgb(168, 85, 247) : Color.FromArgb(244, 63, 94));
                    using (var br = new SolidBrush(ac))
                        g.FillRectangle(br, a.X - a.W * 0.5f, a.Y - a.H * 0.5f, a.W, a.H);
                    using (var eye = new SolidBrush(Color.Black))
                    {
                        g.FillRectangle(eye, a.X - 6f, a.Y - 3f, 4f, 4f);
                        g.FillRectangle(eye, a.X + 2f, a.Y - 3f, 4f, 4f);
                    }
                }
            }
            else if (_mode == OledActivityMode.FlappyBird5Min)
            {
                float birdX = Math.Max(70f, Width * 0.24f);
                using (var pipeBr = new SolidBrush(Color.FromArgb(16, 185, 129)))
                using (var pipePen = new Pen(Color.FromArgb(110, 231, 183), 1.5f))
                {
                    foreach (var p in _pipes)
                    {
                        float topH = Math.Max(0f, p.GapY - p.GapH * 0.5f - 50f);
                        float botY = p.GapY + p.GapH * 0.5f;
                        g.FillRectangle(pipeBr, p.X, 50f, 36f, topH);
                        g.DrawRectangle(pipePen, p.X, 50f, 36f, topH);
                        g.FillRectangle(pipeBr, p.X, botY, 36f, Math.Max(0f, Height - botY - 4f));
                        g.DrawRectangle(pipePen, p.X, botY, 36f, Math.Max(0f, Height - botY - 4f));
                    }
                }
                using (var birdBr = new SolidBrush(Color.FromArgb(250, 204, 21)))
                using (var wingBr = new SolidBrush(Color.White))
                {
                    g.FillEllipse(birdBr, birdX - 12f, _birdY - 10f, 24f, 20f);
                    g.FillEllipse(wingBr, birdX - 6f, _birdY - 2f, 10f, 7f);
                    g.FillEllipse(wingBr, birdX + 4f, _birdY - 6f, 5f, 5f);
                }
            }
            else if (_mode == OledActivityMode.Snake5Min)
            {
                float padX = 24f, topY = 56f;
                float cellW = Math.Max(8f, (Width - padX * 2f) / SnakeCols);
                float cellH = Math.Max(8f, (Height - topY - 14f) / SnakeRows);
                g.DrawRectangle(GetGamePen(Color.FromArgb(40, 0, 240, 255), 1f), padX, topY, cellW * SnakeCols, cellH * SnakeRows);

                g.FillEllipse(GetGameBrush(Color.FromArgb(244, 63, 94)), padX + _snakeApple.X * cellW + 2f, topY + _snakeApple.Y * cellH + 2f, cellW - 4f, cellH - 4f);
                if (_hasGoldApple)
                    g.FillEllipse(GetGameBrush(Color.Gold), padX + _snakeGoldApple.X * cellW + 1f, topY + _snakeGoldApple.Y * cellH + 1f, cellW - 2f, cellH - 2f);

                // Smooth 60 FPS sub-cell glide interpolation between grid ticks!
                float glide = Math.Max(0f, Math.Min(1f, (float)_snakeStepAccumMs / Math.Max(1, _snakeCurrentStepMs)));
                for (int i = _snake.Count - 1; i >= 0; i--)
                {
                    Point cur = _snake[i];
                    Point fromPt = (i == _snake.Count - 1 && _snake.Count > 1)
                        ? _snakePrevTail
                        : ((i + 1 < _snake.Count) ? _snake[i + 1] : cur);
                    float ix = fromPt.X + (cur.X - fromPt.X) * glide;
                    float iy = fromPt.Y + (cur.Y - fromPt.Y) * glide;
                    Color c = i == 0 ? Color.FromArgb(0, 240, 255) : Color.FromArgb(16, 185, 129);
                    g.FillRectangle(GetGameBrush(c), padX + ix * cellW + 1f, topY + iy * cellH + 1f, Math.Max(4f, cellW - 2f), Math.Max(4f, cellH - 2f));
                }
            }
            else if (_mode == OledActivityMode.Puzzle40965Min)
            {
                float boardSz = Math.Max(140f, Math.Min(Width - 60f, Height - 70f));
                float bx = (Width - boardSz) * 0.5f;
                float by = 56f + Math.Max(0f, (Height - 66f - boardSz) * 0.5f);
                float gap = 6f;
                float cell = (boardSz - gap * 5f) / 4f;
                g.FillRectangle(GetGameBrush(Color.FromArgb(16, 24, 38)), bx, by, boardSz, boardSz);
                using (var f = new Font("Segoe UI", Math.Max(9f, cell * 0.30f), FontStyle.Bold))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    for (int r = 0; r < 4; r++)
                    {
                        for (int c = 0; c < 4; c++)
                        {
                            int val = _grid4096[r, c];
                            float pop = _pop4096[r, c] > 0f ? (float)Math.Sin(_pop4096[r, c] * Math.PI) * (cell * 0.10f) : 0f;
                            float cx = bx + gap + c * (cell + gap) - pop * 0.5f;
                            float cy = by + gap + r * (cell + gap) - pop * 0.5f;
                            float cSz = cell + pop;
                            Color tc = Get4096Color(val);
                            g.FillRectangle(GetGameBrush(tc), cx, cy, cSz, cSz);
                            if (val > 0)
                                g.DrawString(val.ToString(), f, GetGameBrush(val <= 4 ? Color.FromArgb(15, 23, 42) : Color.White), new RectangleF(cx, cy, cSz, cSz), sf);
                        }
                    }
                }
            }
            else if (_mode == OledActivityMode.Arkanoid5Min)
            {
                foreach (var brk in _bricks)
                {
                    Color fill = brk.Hp >= 3 ? Color.Gold : (brk.Hp == 2 ? ControlPaintLight(brk.Col) : brk.Col);
                    using (var sb = new SolidBrush(fill)) g.FillRectangle(sb, brk.X, brk.Y, brk.W, brk.H);
                }
                foreach (var pw in _powers)
                {
                    using (var pb = new SolidBrush(pw.Kind == 0 ? Color.FromArgb(56, 189, 248) : Color.FromArgb(52, 211, 153)))
                        g.FillEllipse(pb, pw.X - 7f, pw.Y - 7f, 14f, 14f);
                }
                float paddleY = Height - 22f;
                using (var padBr = new SolidBrush(Color.FromArgb(0, 240, 255)))
                    g.FillRectangle(padBr, _paddleX - _paddleW * 0.5f, paddleY - 5f, _paddleW, 10f);
                foreach (var b in _balls)
                {
                    using (var bb = new SolidBrush(Color.White))
                        g.FillEllipse(bb, b.X - b.R, b.Y - b.R, b.R * 2f, b.R * 2f);
                }
            }
        }

        private static Color ControlPaintLight(Color c)
        {
            return Color.FromArgb(Math.Min(255, c.R + 50), Math.Min(255, c.G + 50), Math.Min(255, c.B + 50));
        }

        private static Color Get4096Color(int val)
        {
            switch (val)
            {
                case 0: return Color.FromArgb(26, 36, 54);
                case 2: return Color.FromArgb(186, 230, 253);
                case 4: return Color.FromArgb(125, 211, 252);
                case 8: return Color.FromArgb(16, 185, 129);
                case 16: return Color.FromArgb(59, 130, 246);
                case 32: return Color.FromArgb(139, 92, 246);
                case 64: return Color.FromArgb(219, 39, 119);
                case 128: return Color.FromArgb(234, 88, 12);
                case 256: return Color.FromArgb(217, 119, 6);
                case 512: return Color.FromArgb(239, 68, 68);
                case 1024: return Color.FromArgb(192, 38, 211);
                case 2048: return Color.FromArgb(250, 204, 21);
                default: return Color.FromArgb(34, 211, 238);
            }
        }
    }
}
