using System.Drawing.Drawing2D;

namespace YMH219_FlappyBird;

public class Form1 : Form
{
    // Game over animasyonu zaman çizelgesi (kare sayısı, ~60 kare = 1 saniye)
    private const int OpenEnd = 25;       // kara delik açılıyor
    private const int SuckEnd = 155;      // her şey içine çekiliyor
    private const int CollapseEnd = 190;  // kara delik çöküyor, yazı beliriyor

    private readonly GameEngine _game;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 16 };
    private readonly Button _btnNew = new();
    private readonly Random _rnd = new();
    private bool _flapKeyHeld;
    private int _frame;      // kanat animasyonu için kare sayacı
    private int _overFrame;  // game over animasyonu için kare sayacı
    private float _scroll;   // zemin ve bulutların kayma miktarı
    private float _suck;     // 0..1 arası çekim ilerlemesi
    private PointF _hole;    // kara deliğin merkezi

    private static readonly Font ScoreFont = new("Consolas", 16, FontStyle.Bold);
    private static readonly Font TitleFont = new("Consolas", 30, FontStyle.Bold);
    private static readonly Font MidFont = new("Consolas", 14, FontStyle.Bold);
    private static readonly Font SmallFont = new("Consolas", 10, FontStyle.Bold);

    public Form1()
    {
        Text = "YMH219 - Pterodactyl Run";
        ClientSize = new Size(480, 640);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        DoubleBuffered = true;
        KeyPreview = true;

        _game = new GameEngine(ClientSize.Width, ClientSize.Height);
        _hole = new PointF(ClientSize.Width / 2f, 300f);

        _btnNew.Text = "Yeni Oyun (R)";
        _btnNew.Size = new Size(130, 32);
        _btnNew.Location = new Point(8, 8);
        _btnNew.FlatStyle = FlatStyle.Flat;
        _btnNew.BackColor = Color.Gainsboro;
        _btnNew.TabStop = false;
        _btnNew.Click += (_, _) => Restart();
        Controls.Add(_btnNew);

        _timer.Tick += (_, _) =>
        {
            _game.Tick();
            if (_game.State == GameState.GameOver) _overFrame++;
            else
            {
                _overFrame = 0;
                _frame++;
            }
            if (_game.State == GameState.Running) _scroll += _game.Speed;
            Invalidate();
        };
        _timer.Start();
    }

    private void Restart()
    {
        _game.Reset();
        _overFrame = 0;
        ActiveControl = null; // Space tuşu butonu tetiklemesin
        Invalidate();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.KeyCode is Keys.Space or Keys.Up)
        {
            if (!_flapKeyHeld) _game.Flap();
            _flapKeyHeld = true;
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.R)
        {
            Restart();
        }
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (e.KeyCode is Keys.Space or Keys.Up) _flapKeyHeld = false;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        bool over = _game.State == GameState.GameOver;
        int f = _overFrame;

        // Animasyon aşamaları
        float open = over ? Math.Clamp(f / (float)OpenEnd, 0f, 1f) : 0f;
        _suck = over ? Math.Clamp((f - OpenEnd) / (float)(SuckEnd - OpenEnd), 0f, 1f) : 0f;
        float collapse = over ? Math.Clamp((f - SuckEnd) / (float)(CollapseEnd - SuckEnd), 0f, 1f) : 0f;
        float dark = over ? Math.Clamp(f / 50f, 0f, 1f) : 0f;

        // Her 10 puanda gündüz/gece değişir; game over'da her şey kararır
        bool night = (_game.Score / 10) % 2 == 1;
        Color bg = Lerp(night ? Color.FromArgb(32, 33, 36) : Color.FromArgb(247, 247, 247), Color.Black, dark);
        Color fg = Lerp(night ? Color.FromArgb(172, 172, 172) : Color.FromArgb(83, 83, 83), Color.FromArgb(215, 215, 215), dark);
        Color cloud = Lerp(night ? Color.FromArgb(62, 63, 66) : Color.FromArgb(222, 222, 222), Color.FromArgb(70, 70, 78), dark);

        using var fgBrush = new SolidBrush(fg);
        using var bgBrush = new SolidBrush(bg);
        using var cloudBrush = new SolidBrush(cloud);
        using var groundPen = new Pen(fg, 2);

        g.Clear(bg);

        // Kara delik yarıçapı
        float holeR = 0f;
        if (over)
        {
            if (f < OpenEnd) holeR = 70f * (1f - (1f - open) * (1f - open));
            else if (f < SuckEnd) holeR = 70f + 30f * _suck;
            else holeR = 100f * (1f - collapse) * (1f - collapse);
        }

        // Ekran sarsıntısı (çekim sırasında)
        if (over && f < SuckEnd)
        {
            float amp = 1.5f + 3.5f * _suck;
            g.TranslateTransform((float)(_rnd.NextDouble() * 2 - 1) * amp,
                                 (float)(_rnd.NextDouble() * 2 - 1) * amp);
        }

        // ---- Sahne ----
        DrawClouds(g, cloudBrush);
        if (night) DrawMoon(g, fgBrush, bgBrush);
        DrawGround(g, fgBrush, groundPen);

        foreach (var p in _game.Pipes)
        {
            var top = p.TopRect;
            var bottom = p.BottomRect(_game.GroundY);

            bool v1 = BeginPull(g, Center(top), 360f, out var s1);
            if (v1) DrawCactus(g, fgBrush, top, hanging: true);
            g.Restore(s1);

            bool v2 = BeginPull(g, Center(bottom), -360f, out var s2);
            if (v2) DrawCactus(g, fgBrush, bottom, hanging: false);
            g.Restore(s2);
        }

        var bird = _game.Bird.Bounds;
        bool vb = BeginPull(g, Center(bird), 1080f, out var sb);
        if (vb) DrawPterodactyl(g, fgBrush, bgBrush, bird);
        g.Restore(sb);

        // ---- Kara delik ----
        if (over && f < SuckEnd) DrawDebris(g, _hole, holeR, f, open);
        if (over && holeR > 0.5f) DrawBlackHole(g, _hole, holeR, f);
        if (over && f >= SuckEnd && f < SuckEnd + 40) DrawShockwave(g, _hole, (f - SuckEnd) / 40f);

        g.ResetTransform();

        // ---- Arayüz ----
        if (!(over && f >= SuckEnd))
        {
            string scoreText = $"HI {_game.HighScore:00000}  {_game.Score:00000}";
            var size = g.MeasureString(scoreText, ScoreFont);
            g.DrawString(scoreText, ScoreFont, fgBrush, ClientSize.Width - size.Width - 10, 10);
            g.DrawString($"HIZ {_game.Speed:0.0}", SmallFont, fgBrush, 10, 48);
        }

        if (_game.State == GameState.Ready)
        {
            DrawCentered(g, "SPACE ile başla", MidFont, fgBrush, 300);
        }
        else if (over && f >= CollapseEnd - 15)
        {
            float t = Math.Clamp((f - (CollapseEnd - 15)) / 50f, 0f, 1f);
            int alpha = (int)(255 * t);
            float pulse = 0.65f + 0.35f * MathF.Sin(f * 0.1f);

            DrawGlowText(g, "G A M E   O V E R", TitleFont, Color.Crimson, 255, alpha, pulse);

            using var scoreBrush = new SolidBrush(Color.FromArgb(alpha, 235, 235, 235));
            DrawCentered(g, $"SKOR  {_game.Score:00000}", MidFont, scoreBrush, 315);

            if ((f / 30) % 2 == 0)
            {
                using var hintBrush = new SolidBrush(Color.FromArgb(alpha, 140, 140, 140));
                DrawCentered(g, "R ile yeniden başlat", SmallFont, hintBrush, 360);
            }
        }
    }

    // ================= Kara delik çekimi =================

    // Nesneyi kara deliğe doğru spiral çizerek çeker. Nesne tamamen yutulduysa false döner.
    // Çağıran taraf her zaman g.Restore(state) yapmalıdır.
    private bool BeginPull(Graphics g, PointF c, float spin, out GraphicsState state)
    {
        state = g.Save();
        if (_suck <= 0f) return true;

        float dx = c.X - _hole.X, dy = c.Y - _hole.Y;
        float dist = MathF.Sqrt(dx * dx + dy * dy);
        float delay = Math.Min(0.55f, dist / 1100f);   // yakın olan önce çekilir
        float p = Math.Clamp((_suck - delay) / (1f - delay), 0f, 1f);

        if (p >= 1f) return false;
        if (p <= 0f) return true;

        float ease = p * p;                             // giderek hızlanır
        float swirl = ease * MathF.PI * 2.5f;           // spiral dönüş
        float cos = MathF.Cos(swirl), sin = MathF.Sin(swirl);
        float k = 1f - ease;

        float nx = _hole.X + (dx * cos - dy * sin) * k;
        float ny = _hole.Y + (dx * sin + dy * cos) * k;

        g.TranslateTransform(nx, ny);
        g.RotateTransform(ease * spin);
        float s = 1f - 0.9f * ease;
        g.ScaleTransform(s, s);
        g.TranslateTransform(-c.X, -c.Y);
        return true;
    }

    private static PointF Center(RectangleF r) => new(r.X + r.Width / 2, r.Y + r.Height / 2);

    private static void DrawBlackHole(Graphics g, PointF c, float r, int f)
    {
        // Dış parıltı
        for (int i = 7; i >= 1; i--)
        {
            float gr = r * (1f + i * 0.3f);
            using var glow = new SolidBrush(Color.FromArgb(10 + (8 - i) * 3, 255, 120, 30));
            g.FillEllipse(glow, c.X - gr, c.Y - gr, gr * 2, gr * 2);
        }

        DrawDiskArcs(g, c, r, f, 180f);   // diskin arka yarısı

        g.FillEllipse(Brushes.Black, c.X - r, c.Y - r, r * 2, r * 2);   // olay ufku

        using var halo = new Pen(Color.FromArgb(70, 255, 190, 110), Math.Max(4f, r * 0.12f));
        g.DrawEllipse(halo, c.X - r * 1.04f, c.Y - r * 1.04f, r * 2.08f, r * 2.08f);
        using var ring = new Pen(Color.FromArgb(240, 255, 225, 170), Math.Max(1.5f, r * 0.04f));
        g.DrawEllipse(ring, c.X - r, c.Y - r, r * 2, r * 2);

        DrawDiskArcs(g, c, r, f, 0f);     // diskin ön yarısı (deliğin önünden geçer)
    }

    private static void DrawDiskArcs(Graphics g, PointF c, float r, int f, float startAngle)
    {
        var st = g.Save();
        g.TranslateTransform(c.X, c.Y);
        g.RotateTransform(-18f);

        for (int i = 0; i < 6; i++)
        {
            float w = r * (2.8f - i * 0.28f);
            float h = w * 0.24f;
            var col = Color.FromArgb(235 - i * 12, 255, 110 + i * 28, 20 + i * 38);
            using var pen = new Pen(col, 3.4f - i * 0.4f);
            pen.DashPattern = new[] { 14f - i, 2f };
            pen.DashOffset = -f * (0.35f + i * 0.08f);   // disk dönüyormuş gibi
            g.DrawArc(pen, -w, -h, w * 2, h * 2, startAngle, 180f);
        }

        g.Restore(st);
    }

    // Deliğe doğru spiral çizerek düşen ışıklı parçacıklar
    private static void DrawDebris(Graphics g, PointF c, float r, int f, float strength)
    {
        for (int i = 0; i < 44; i++)
        {
            float life = (i * 0.173f + f * 0.011f) % 1f;      // 0 = dışta, 1 = deliğe düşüyor
            float dist = r * 1.15f + (1f - life) * (70f + (i % 5) * 38f);
            float angle = i * 2.399f + life * 7f;
            float x = c.X + MathF.Cos(angle) * dist;
            float y = c.Y + MathF.Sin(angle) * dist * 0.5f;
            int a = (int)(Math.Clamp(life * 1.6f, 0f, 1f) * 230f * strength);
            float s = 1.5f + life * 2f;

            using var b = new SolidBrush(Color.FromArgb(a, 255, 200 + (int)(life * 55), 120 + (int)(life * 120)));
            g.FillEllipse(b, x - s / 2, y - s / 2, s, s);
        }
    }

    // Kara delik çökerken yayılan şok dalgası
    private static void DrawShockwave(Graphics g, PointF c, float t)
    {
        float rr = 20f + t * 520f;
        int a = (int)(220 * (1f - t));
        using var pen = new Pen(Color.FromArgb(a, 255, 235, 200), 4f * (1f - t) + 1f);
        g.DrawEllipse(pen, c.X - rr, c.Y - rr, rr * 2, rr * 2);
    }

    // ================= Sahne nesneleri =================

    private void DrawPterodactyl(Graphics g, Brush fg, Brush bg, RectangleF b)
    {
        float x = b.X, y = b.Y;
        bool wingUp = (_frame / 8) % 2 == 0; // kanat çırpma animasyonu

        g.FillEllipse(fg, x + 4, y + 11, 24, 12);   // gövde
        g.FillEllipse(fg, x + 24, y + 7, 12, 10);   // kafa
        g.FillPolygon(fg, new[]                      // gaga
        {
            new PointF(x + 34, y + 10), new PointF(x + 46, y + 13), new PointF(x + 34, y + 15)
        });
        g.FillPolygon(fg, new[]                      // kuyruk
        {
            new PointF(x + 6, y + 14), new PointF(x - 8, y + 12), new PointF(x + 6, y + 20)
        });
        g.FillEllipse(bg, x + 30, y + 9, 3, 3);     // göz

        PointF[] wing = wingUp
            ? new[] { new PointF(x + 8, y + 14), new PointF(x + 18, y - 10), new PointF(x + 27, y + 14) }
            : new[] { new PointF(x + 8, y + 19), new PointF(x + 18, y + 36), new PointF(x + 27, y + 19) };
        g.FillPolygon(fg, wing);
    }

    private static void DrawCactus(Graphics g, Brush fg, RectangleF r, bool hanging)
    {
        const float trunkW = 24, cap = 24;
        float trunkX = r.X + r.Width / 2 - trunkW / 2;

        if (hanging) // tavandan sarkan kaktüs
        {
            g.FillRectangle(fg, trunkX, r.Top, trunkW, r.Height - cap / 2);
            g.FillEllipse(fg, trunkX, r.Bottom - cap, trunkW, cap);
        }
        else
        {
            g.FillRectangle(fg, trunkX, r.Top + cap / 2, trunkW, r.Height - cap / 2);
            g.FillEllipse(fg, trunkX, r.Top, trunkW, cap);
        }

        float tipY = hanging ? r.Bottom : r.Top;
        float dir = hanging ? -1 : 1;
        DrawArm(g, fg, trunkX, tipY + dir * 34, left: true, hanging);
        DrawArm(g, fg, trunkX + trunkW, tipY + dir * 52, left: false, hanging);
    }

    private static void DrawArm(Graphics g, Brush fg, float sideX, float armY, bool left, bool hanging)
    {
        const float len = 16, thick = 9, rise = 24;

        float hx = left ? sideX - len : sideX;
        g.FillRectangle(fg, hx, armY - thick / 2, len, thick);          // yatay parça

        float vx = left ? sideX - len : sideX + len - thick;
        float vy = hanging ? armY - thick / 2 : armY + thick / 2 - rise;
        g.FillRectangle(fg, vx, vy, thick, rise);                       // dikey parça
    }

    private void DrawMoon(Graphics g, Brush fg, Brush bg)
    {
        bool v = BeginPull(g, new PointF(414, 98), 360f, out var st);
        if (v)
        {
            g.FillEllipse(fg, 390, 80, 36, 36);
            g.FillEllipse(bg, 402, 74, 36, 36);
        }
        g.Restore(st);
    }

    private void DrawGround(Graphics g, Brush fg, Pen pen)
    {
        int gy = _game.GroundY;
        int width = ClientSize.Width;

        // Zemin çizgisi parçalar hâlinde çizilir, böylece kara delik parça parça yutabilir
        const int segs = 8;
        float segW = width / (float)segs;
        for (int i = 0; i < segs; i++)
        {
            bool v = BeginPull(g, new PointF(i * segW + segW / 2, gy), 540f, out var st);
            if (v) g.DrawLine(pen, i * segW, gy, (i + 1) * segW, gy);
            g.Restore(st);
        }

        // Zemindeki çakıllar
        int span = width + 60;
        for (int i = 0; i < 18; i++)
        {
            float x = (i * 47 + 20 - _scroll) % span;
            if (x < 0) x += span;
            x -= 30;
            float y = gy + 10 + (i % 4) * 16;
            float w = 4 + (i % 3) * 6;

            bool v = BeginPull(g, new PointF(x + w / 2, y + 1), 720f, out var st);
            if (v) g.FillRectangle(fg, x, y, w, 2);
            g.Restore(st);
        }
    }

    private void DrawClouds(Graphics g, Brush brush)
    {
        int span = ClientSize.Width + 120;
        for (int i = 0; i < 3; i++)
        {
            float x = (i * 230 + 60 - _scroll * 0.25f) % span;
            if (x < 0) x += span;
            x -= 60;
            float y = 90 + i * 45;

            bool v = BeginPull(g, new PointF(x + 25, y), 360f, out var st);
            if (v)
            {
                g.FillEllipse(brush, x, y, 50, 14);
                g.FillEllipse(brush, x + 12, y - 8, 28, 16);
            }
            g.Restore(st);
        }
    }

    // ================= Yardımcılar =================

    private void DrawCentered(Graphics g, string text, Font font, Brush brush, float y)
    {
        var size = g.MeasureString(text, font);
        g.DrawString(text, font, brush, (ClientSize.Width - size.Width) / 2, y);
    }

    // Parıldayan (glow) yazı
    private void DrawGlowText(Graphics g, string text, Font font, Color color, float y, int alpha, float pulse)
    {
        var size = g.MeasureString(text, font);
        float x = (ClientSize.Width - size.Width) / 2;

        using var glow = new SolidBrush(Color.FromArgb((int)(alpha * pulse * 0.18f), color));
        foreach (int d in new[] { 2, 4, 6 })
        {
            g.DrawString(text, font, glow, x - d, y);
            g.DrawString(text, font, glow, x + d, y);
            g.DrawString(text, font, glow, x, y - d);
            g.DrawString(text, font, glow, x, y + d);
        }

        using var main = new SolidBrush(Color.FromArgb(alpha, color));
        g.DrawString(text, font, main, x, y);
    }

    private static Color Lerp(Color a, Color b, float t) => Color.FromArgb(
        (int)(a.R + (b.R - a.R) * t),
        (int)(a.G + (b.G - a.G) * t),
        (int)(a.B + (b.B - a.B) * t));
}