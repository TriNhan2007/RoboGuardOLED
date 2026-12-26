using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RoboGuardOLED
{
    public enum SelectedMiniGameKind
    {
        None = 0,
        CameraAi5Min = 1,
        Typing5Min = 2,
        FruitNinja5Min = 3,
        SpaceAlien5Min = 4,
        FlappyBird5Min = 5,
        Snake5Min = 6,
        Puzzle40965Min = 7,
        Arkanoid5Min = 8,
        Asteroid = 9,
        ChessAi = 10,
        XiangqiAi = 11
    }

    public class GameChooserForm : Form
    {
        public SelectedMiniGameKind SelectedGame { get; private set; }

        private static string Pick8(string lang, string vi, string en, string zh, string ja, string ko, string de, string fr, string es)
        {
            switch (lang)
            {
                case "en": return en;
                case "zh": return zh;
                case "ja": return ja;
                case "ko": return ko;
                case "de": return de;
                case "fr": return fr;
                case "es": return es;
                default: return vi;
            }
        }

        public GameChooserForm(string lang = "vi")
        {
            string l = AppL10n.NormalizeCode(lang);
            SelectedGame = SelectedMiniGameKind.None;
            Text = Pick8(l,
                "Bạn muốn chơi trò nào?",
                "Which mini-game would you like to play?",
                "想玩哪款专注小游戏？",
                "どの集中ミニゲームを遊びますか？",
                "어떤 집중 미니게임을 하시겠어요?",
                "Welches Fokus-Minispiel möchtest du spielen?",
                "À quel mini-jeu de concentration veux-tu jouer ?",
                "¿Qué minijuego de enfoque quieres jugar?");
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            TopMost = true;
            BackColor = Color.FromArgb(12, 16, 26);
            ForeColor = Color.White;
            Size = new Size(710, 620);
            DoubleBuffered = true;

            Paint += delegate(object s, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var pen = new Pen(Color.FromArgb(0, 220, 255), 2f))
                    e.Graphics.DrawRectangle(pen, 1, 1, Width - 3, Height - 3);
            };

            Controls.Add(new Label
            {
                Text = Pick8(l,
                    "BẠN MUỐN CHƠI TRÒ NÀO? (8 GAME OLED)",
                    "CHOOSE AN OLED FOCUS GAME (8 MODES)",
                    "选择 OLED 专注小游戏（8 款）",
                    "OLED 集中ゲームを選択（8 種類）",
                    "OLED 집중 게임 선택 (8가지)",
                    "WÄHLE EIN OLED FOKUS-SPIEL (8 MODI)",
                    "CHOISIS UN JEU DE FOCUS OLED (8 MODES)",
                    "ELIGE UN JUEGO DE ENFOQUE OLED (8 MODOS)"),
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 240, 255),
                Location = new Point(20, 14),
                Size = new Size(Width - 40, 28),
                TextAlign = ContentAlignment.MiddleCenter,
                UseMnemonic = false
            });

            Controls.Add(new Label
            {
                Text = Pick8(l,
                    "Chế độ Thử thách Tối đa: Hiển thị điểm & thua là Game Over ngay • Thắng nhận Gold mua phụ kiện!",
                    "Max Challenge Mode: Live Score & High Score • Losing triggers instant Game Over • Win Gold!",
                    "极限挑战模式：实时显示分数与最高纪录 • 失败即 Game Over • 获胜赚金币！",
                    "ハイスコア挑戦モード • ミス即ゲームオーバー • クリアでゴールド獲得！",
                    "최고 난이도 도전 모드 • 실수 시 즉시 게임 오버 • 승리 시 골드 획득!",
                    "Maximal-Modus: Live-Score & Highscore • Niederlage = sofort Game Over • Gold gewinnen!",
                    "Mode Défi Max : Score en direct • Défaite = Game Over immédiat • Gagne de l'Or !",
                    "Modo Desafío Máx.: Puntaje en vivo • Perder = Game Over inmediato • ¡Gana Oro!"),
                Font = new Font("Segoe UI", 9.0f),
                ForeColor = Color.FromArgb(203, 213, 225),
                Location = new Point(20, 44),
                Size = new Size(Width - 40, 24),
                TextAlign = ContentAlignment.MiddleCenter,
                UseMnemonic = false
            });

            int colW = (Width - 58) / 2;
            int leftX = 22;
            int rightX = leftX + colW + 14;
            int startY = 78;
            int rowStep = 86;

            AddCard(
                Pick8(l, "📹 1. Camera AI (Google Meet)", "📹 1. Camera AI (Meet Style)", "📹 1. 体感相机 AI（Google Meet风）", "📹 1. カメラAI（Meet風）", "📹 1. 카메라 AI (Meet 스타일)", "📹 1. Kamera-KI (Meet-Stil)", "📹 1. Caméra IA (Style Meet)", "📹 1. Cámara IA (Estilo Meet)"),
                Pick8(l, "Động tác đầu & tay tốc độ cao • Hết giờ = Game Over", "Fast head & hand reflex combos • Time up = Game Over", "高速头部与手势连击 • 超时即 Game Over", "頭と手の反射コンボ • 時間切れで終了", "빠른 동작 콤보 • 시간 초과 시 종료", "Kopf- & Hand-Combos • Zeit abgelaufen = Ende", "Combos tête & mains rapides • Temps écoulé = Fin", "Combos rápidos de cabeza y manos • Tiempo agotado = Fin"),
                Color.FromArgb(14, 116, 144), Color.FromArgb(0, 240, 255), leftX, startY + rowStep * 0, colW, SelectedMiniGameKind.CameraAi5Min);
            AddCard(
                Pick8(l, "⌨️ 2. Luyện Gõ Đánh Máy", "⌨️ 2. Neon Speed Typing", "⌨️ 2. 霓虹极速打字", "⌨️ 2. ネオン高速タイピング", "⌨️ 2. 네온 스피드 타자", "⌨️ 2. Neon-Speed-Tippen", "⌨️ 2. Frappe Néon Rapide", "⌨️ 2. Mecanografía Neón"),
                Pick8(l, "Hiệu ứng gõ chữ neon • Hết giờ hoặc sai 5 lỗi = Game Over", "Neon spark keystrokes • Time up or 5 typos = Game Over", "按键火花特效 • 超时或错 5 次即 Game Over", "ネオン火花エフェクト • 5ミスまたは時間切れで終了", "네온 스파크 효과 • 오타 5회 또는 시간 초과 시 종료", "Neon-Funken • Zeit abgelaufen oder 5 Fehler = Ende", "Étincelles néon • Temps ou 5 fautes = Game Over", "Chispas neón • Tiempo o 5 errores = Game Over"),
                Color.FromArgb(91, 33, 182), Color.FromArgb(192, 132, 252), rightX, startY + rowStep * 0, colW, SelectedMiniGameKind.Typing5Min);

            AddCard(
                Pick8(l, "🍉 3. Chém Hoa Quả OLED", "🍉 3. OLED Fruit Ninja", "🍉 3. OLED 切水果", "🍉 3. OLED フルーツ斬り", "🍉 3. OLED 과일 베기", "🍉 3. OLED Fruit Ninja", "🍉 3. OLED Fruit Ninja", "🍉 3. OLED Corta Frutas"),
                Pick8(l, "Rê chuột chém trái • Chạm Bom hoặc rơi 3 trái = Game Over", "Hover mouse to slice • Hit Bomb or drop 3 = Game Over", "悬停滑动切水果 • 碰炸弹或漏 3 个即结束", "マウス移動で斬る • 爆弾か3個落下で終了", "마우스로 베기 • 폭탄 또는 3개 낙하시 종료", "Mit Maus schneiden • Bombe oder 3 verpasst = Ende", "Glisser pour trancher • Bombe ou 3 ratés = Fin", "Mueve el ratón para cortar • Bomba o 3 caídas = Fin"),
                Color.FromArgb(180, 83, 9), Color.FromArgb(251, 191, 36), leftX, startY + rowStep * 1, colW, SelectedMiniGameKind.FruitNinja5Min);
            AddCard(
                Pick8(l, "🚀 4. Bắn Alien Không Gian", "🚀 4. Space Alien Shooter", "🚀 4. 太空击落外星舰队", "🚀 4. 宇宙エイリアン迎撃", "🚀 4. 우주 에일리언 슈터", "🚀 4. Weltraum-Alien-Shooter", "🚀 4. Tir Spatial Alien", "🚀 4. Naves y Alienígenas"),
                Pick8(l, "Chuột / Phím lái phi thuyền bắn hạm đội • Trúng đạn = Game Over", "Mouse / Keys pilot ship vs fleet • Hit by laser = Game Over", "鼠标/键盘驾驶战机躲避激光并击退外星波次", "自機を操作してレーザーを回避し撃墜！", "우주선 조종해 적 함대 격추 • 피격 시 종료", "Schiff steuern & Laser ausweichen • Treffer = Ende", "Piloter et esquiver les lasers • Touché = Fin", "Pilota tu nave y esquiva láseres • Impacto = Fin"),
                Color.FromArgb(30, 58, 138), Color.FromArgb(96, 165, 250), rightX, startY + rowStep * 1, colW, SelectedMiniGameKind.SpaceAlien5Min);

            AddCard(
                Pick8(l, "🐦 5. Flappy Bird OLED", "🐦 5. OLED Flappy Bird", "🐦 5. OLED 像素飞鸟", "🐦 5. OLED フラッピーバード", "🐦 5. OLED 플래피 버드", "🐦 5. OLED Flappy Bird", "🐦 5. OLED Flappy Bird", "🐦 5. OLED Flappy Bird"),
                Pick8(l, "Space / Click vỗ cánh vượt ống cống • Chạm cột = Game Over", "Space / Click to fly past pipes • Hit obstacle = Game Over", "空格/点击飞越管道 • 碰撞即 Game Over", "Space/クリックで障害物を回避 • 衝突で終了", "Space/클릭으로 비행 • 장애물 충돌 시 종료", "Leertaste/Klick zum Fliegen • Kollision = Ende", "Espace/Clic pour voler • Collision = Game Over", "Espacio/Clic para volar • Choque = Game Over"),
                Color.FromArgb(15, 118, 110), Color.FromArgb(45, 212, 191), leftX, startY + rowStep * 2, colW, SelectedMiniGameKind.FlappyBird5Min);
            AddCard(
                Pick8(l, "🐍 6. Rắn Săn Mồi (Snake)", "🐍 6. Neon Snake", "🐍 6. 霓虹贪吃蛇", "🐍 6. ネオンスネーク", "🐍 6. 네온 스네이크", "🐍 6. Neon Snake", "🐍 6. Serpent Néon", "🐍 6. Serpiente Neón"),
                Pick8(l, "Phím mũi tên / WASD ăn táo dài ra • Đụng tường/thân = Game Over", "Arrows / WASD eat apples to grow • Wall/self crash = Game Over", "方向键 / WASD 吃苹果变长 • 撞墙或咬身即结束", "矢印/WASDで成長 • 壁や自分の体で終了", "방향키/WASD로 사과 먹기 • 벽/몸 충돌 시 종료", "Pfeile/WASD Äpfel sammeln • Wand/Selbstkollision = Ende", "Flèches/WASD manger des pommes • Mur/corps = Fin", "Flechas/WASD comer manzanas • Muro/cuerpo = Fin"),
                Color.FromArgb(21, 128, 61), Color.FromArgb(74, 222, 128), rightX, startY + rowStep * 2, colW, SelectedMiniGameKind.Snake5Min);

            AddCard(
                Pick8(l, "🔢 7. Ghép Số 4096 OLED", "🔢 7. OLED 4096 Puzzle", "🔢 7. OLED 4096 合成", "🔢 7. OLED 4096 パズル", "🔢 7. OLED 4096 퍼즐", "🔢 7. OLED 4096 Puzzle", "🔢 7. Puzzle 4096 OLED", "🔢 7. Puzle 4096 OLED"),
                Pick8(l, "Phím mũi tên / WASD / Quẹt chuột gộp bội số của 2 tới 4096!", "Arrows / WASD / Swipe to merge powers of 2 up to 4096!", "方向键 / WASD / 滑动合并 2 的倍数冲刺 4096！", "矢印/スワイプで数字を合体して4096を目指そう！", "방향키/드래그로 숫자를 합쳐 4096 달성!", "Pfeile/Wischen: Zweierpotenzen bis 4096 vereinen!", "Flèches/Glisser pour fusionner jusqu'à 4096 !", "Flechas/Deslizar para unir potencias hasta 4096"),
                Color.FromArgb(157, 23, 77), Color.FromArgb(244, 114, 182), leftX, startY + rowStep * 3, colW, SelectedMiniGameKind.Puzzle40965Min);
            AddCard(
                Pick8(l, "🧱 8. Phá Gạch Arkanoid", "🧱 8. OLED Arkanoid", "🧱 8. OLED 打砖块", "🧱 8. OLED ブロック崩し", "🧱 8. OLED 벽돌깨기", "🧱 8. OLED Arkanoid", "🧱 8. Casse-Briques OLED", "🧱 8. Arkanoid OLED"),
                Pick8(l, "Chuột / Phím điều khiển thanh hứng phá gạch bọc thép!", "Mouse / A-D paddle to smash armored bricks!", "鼠标/A-D 移动挡板击碎装甲砖块！", "マウス/A-Dでバーを操り装甲ブロックを破壊！", "마우스/A-D로 패들을 움직여 블록 파괴!", "Maus/A-D Schläger steuern & Panzersteine brechen!", "Souris/A-D pour détruire les briques blindées !", "¡Ratón/A-D para romper los bloques blindados!"),
                Color.FromArgb(153, 27, 27), Color.FromArgb(248, 113, 113), rightX, startY + rowStep * 3, colW, SelectedMiniGameKind.Arkanoid5Min);

            AddCard("☄ 9. Asteroid Né Thiên Thạch", "Lái tàu vũ trụ bắn & né thiên thạch (Pause: P)",
                Color.FromArgb(30, 64, 175), Color.FromArgb(96, 165, 250), leftX, startY + rowStep * 4, colW, SelectedMiniGameKind.Asteroid);
            AddCard("♟ 10. Cờ Vua AI (Minimax)", "Chọn độ khó AI Dễ / Trung bình / Khó • Có Pause",
                Color.FromArgb(51, 65, 85), Color.FromArgb(203, 213, 225), rightX, startY + rowStep * 4, colW, SelectedMiniGameKind.ChessAi);
            AddCard("將 11. Cờ Tướng AI (Xiangqi)", "Bàn 9x10 chuẩn • AI Minimax 3 cấp • Có Pause",
                Color.FromArgb(120, 53, 15), Color.FromArgb(251, 191, 36), leftX, startY + rowStep * 5, Width - 44, SelectedMiniGameKind.XiangqiAi);

            var btnCancel = new Button
            {
                Text = Pick8(l, "Đóng (Để sau)", "Close (Later)", "关闭（稍后再玩）", "閉じる (あとで)", "닫기 (나중에)", "Schließen (Später)", "Fermer (Plus tard)", "Cerrar (Luego)"),
                Size = new Size(164, 34),
                Location = new Point((Width - 164) / 2, Height - 48),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(40, 48, 66),
                ForeColor = Color.FromArgb(203, 213, 225),
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                UseMnemonic = false
            };
            btnCancel.FlatAppearance.BorderSize = 0;
            btnCancel.Click += delegate { SoundFx.PlayClick(); DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(btnCancel);
        }

        private void AddCard(string title, string sub, Color bg, Color border, int left, int top, int width, SelectedMiniGameKind kind)
        {
            var b = new Button
            {
                Text = title + "\r\n" + sub,
                Location = new Point(left, top),
                Size = new Size(width, 76),
                FlatStyle = FlatStyle.Flat,
                BackColor = bg,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 10, 0),
                Cursor = Cursors.Hand,
                UseMnemonic = false
            };
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = border;
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(
                Math.Min(255, bg.R + 24), Math.Min(255, bg.G + 24), Math.Min(255, bg.B + 24));
            b.Click += delegate { SoundFx.PlaySelect(); SelectedGame = kind; DialogResult = DialogResult.OK; Close(); };
            Controls.Add(b);
        }
    }
}
