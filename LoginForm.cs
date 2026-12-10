/*
 * Simpletron Simulator (SML)
 * ------------------------------------------------------------
 * Owner : Zerubbabel Mercado and Ronn Harvy Cabili
 * File  : LoginForm.cs - Animated start page with the ENTER button.
 * ------------------------------------------------------------
 */




using System.Diagnostics;
using System.Drawing.Drawing2D;

namespace TROYJAN;

/// <summary>
/// First page: the animated hero picture with an ENTER button.
/// The animation keeps running until the user clicks the ENTER button.
/// Needs "hero.png" next to the .exe (see instructions); falls back to a plain background if missing.
/// </summary>
public class LoginForm : Form
{
    private const int W = 960, H = 720, BandH = 120;

    public string LoggedInUser { get; private set; } = "";

    private sealed class Ember { public float X, Y, Vx, Vy, Size, Life, MaxLife; }

    private readonly Button btnEnter;
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 33 };   // ~30 frames per second
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly List<Ember> embers = new();
    private readonly Random rng = new();
    private Bitmap background;
    private string message = "";
    private double lastT;

    public LoginForm()
    {
        Text = "Simpletron - Login";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(W, H);
        BackColor = Color.Black;
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);

        LoadBackground();

        int top = H - BandH;
        btnEnter = new Button
        {
            Text = "ENTER",
            Location = new Point((W - 260) / 2, top + 38),
            Size = new Size(260, 58),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(224, 78, 18),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 14f, FontStyle.Bold),
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };
        btnEnter.FlatAppearance.BorderSize = 0;
        btnEnter.MouseEnter += (s, e) => btnEnter.BackColor = Color.FromArgb(255, 110, 30);
        btnEnter.MouseLeave += (s, e) => btnEnter.BackColor = Color.FromArgb(224, 78, 18);
        btnEnter.Click += (s, e) => EnterApp();
        Controls.Add(btnEnter);

        AcceptButton = btnEnter;   // pressing the Enter key also works

        for (int i = 0; i < 70; i++)
        {
            var ember = new Ember();
            ResetEmber(ember, true);
            embers.Add(ember);
        }

        timer.Tick += (s, e) => OnTick();
        timer.Start();
        Shown += (s, e) => btnEnter.Focus();
        FormClosed += (s, e) => { timer.Stop(); timer.Dispose(); background?.Dispose(); };
    }

    // ---------------------------------------------------------------- setup
    private void LoadBackground()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "hero.png");
        if (File.Exists(path))
        {
            using var tmp = Image.FromFile(path);
            background = new Bitmap(tmp);      // copy, so the file isn't locked
        }
        else
        {
            message = "hero.png not found next to the program - showing a plain background.";
        }
    }

    private void ResetEmber(Ember e, bool initial)
    {
        e.MaxLife = 3f + (float)rng.NextDouble() * 4f;
        e.Life = initial ? (float)rng.NextDouble() * e.MaxLife : 0f;
        e.X = W * (0.50f + 0.48f * (float)rng.NextDouble());
        e.Y = initial ? H * (0.15f + 0.80f * (float)rng.NextDouble())
                      : H * (0.55f + 0.35f * (float)rng.NextDouble());
        e.Vx = (float)(rng.NextDouble() * 40 - 20);
        e.Vy = -(30f + (float)rng.NextDouble() * 80f);
        e.Size = 1.5f + (float)rng.NextDouble() * 3f;
    }

    // ---------------------------------------------------------------- animation
    private void OnTick()
    {
        double t = clock.Elapsed.TotalSeconds;
        float dt = Math.Min(0.1f, (float)(t - lastT));
        lastT = t;

        foreach (var e in embers)
        {
            e.X += (e.Vx + 14f * (float)Math.Sin(t * 2 + e.Y * 0.03)) * dt;
            e.Y += e.Vy * dt;
            e.Life += dt;
            if (e.Life >= e.MaxLife || e.Y < -10) ResetEmber(e, false);
        }
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBilinear;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

        double t = clock.Elapsed.TotalSeconds;
        DrawBackground(g, t);
        DrawFireGlow(g, t);
        DrawEmbers(g, t);
        DrawTitle(g);
        DrawBand(g);
    }

    private void DrawBackground(Graphics g, double t)
    {
        if (background == null)
        {
            using var br = new LinearGradientBrush(ClientRectangle, Color.FromArgb(90, 10, 5), Color.FromArgb(10, 0, 0), 90f);
            g.FillRectangle(br, ClientRectangle);
            return;
        }

        // Crop away the black letterbox bars of the picture.
        float baseW = background.Width;
        float baseY = background.Height * 0.049f;
        float baseH = background.Height * 0.903f;

        // Slow "breathing" zoom plus a gentle sway: the whole scene (hero included) drifts.
        float zoom = 1.08f + 0.04f * (float)Math.Sin(t * 0.6);
        float viewH = baseH / zoom;
        float viewW = viewH * W / H;
        if (viewW > baseW) { viewW = baseW; viewH = viewW * H / W; }

        float cx = baseW / 2f + baseW * 0.02f * (float)Math.Sin(t * 0.9);
        float cy = baseY + baseH / 2f + baseH * 0.012f * (float)Math.Sin(t * 1.3);
        cx = Math.Clamp(cx, viewW / 2f, baseW - viewW / 2f);
        cy = Math.Clamp(cy, baseY + viewH / 2f, baseY + baseH - viewH / 2f);

        var src = new RectangleF(cx - viewW / 2f, cy - viewH / 2f, viewW, viewH);
        g.DrawImage(background, new RectangleF(0, 0, W, H), src, GraphicsUnit.Pixel);
    }

    private void DrawFireGlow(Graphics g, double t)
    {
        // Flickering orange glow around the flames on the right.
        int a = (int)Math.Clamp(45 + 22 * Math.Sin(t * 3.1) + 10 * Math.Sin(t * 7.3), 5, 90);
        using var path = new GraphicsPath();
        path.AddEllipse(W * 0.40f, H * 0.10f, W * 0.72f, H * 0.85f);
        using var pgb = new PathGradientBrush(path)
        {
            CenterPoint = new PointF(W * 0.80f, H * 0.52f),
            CenterColor = Color.FromArgb(a, 255, 150, 40),
            SurroundColors = new[] { Color.FromArgb(0, 255, 90, 0) }
        };
        g.FillPath(pgb, path);
    }

    private void DrawEmbers(Graphics g, double t)
    {
        foreach (var e in embers)
        {
            float life = e.Life / e.MaxLife;
            double flicker = 0.7 + 0.3 * Math.Sin(t * 10 + e.X);
            int alpha = (int)Math.Clamp(255 * (1 - life) * flicker, 0, 255);
            using var halo = new SolidBrush(Color.FromArgb(alpha / 4, 255, 120, 20));
            using var core = new SolidBrush(Color.FromArgb(alpha, 255, 190 - (int)(90 * life), 50));
            g.FillEllipse(halo, e.X - e.Size, e.Y - e.Size, e.Size * 3, e.Size * 3);
            g.FillEllipse(core, e.X, e.Y, e.Size, e.Size);
        }
    }

    private void DrawTitle(Graphics g)
    {
        var rect = new RectangleF(W - 520, 20, 490, 64);
        using var fmt = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };
        using var family = new FontFamily("Segoe UI");
        using var path = new GraphicsPath();
        path.AddString("SIMPLETRON", family, (int)FontStyle.Bold, 52f, rect, fmt);

        using (var glow = new Pen(Color.FromArgb(70, 255, 120, 0), 12f) { LineJoin = LineJoin.Round })
            g.DrawPath(glow, path);
        using (var outline = new Pen(Color.FromArgb(230, 40, 5, 0), 5f) { LineJoin = LineJoin.Round })
            g.DrawPath(outline, path);
        using (var fill = new LinearGradientBrush(rect, Color.FromArgb(255, 250, 190), Color.FromArgb(255, 110, 20), 90f))
            g.FillPath(fill, path);

        using var sub = new Font("Segoe UI", 11f, FontStyle.Bold);
        var subRect = new RectangleF(W - 520, 84, 490, 24);
        using var shadow = new SolidBrush(Color.FromArgb(200, 0, 0, 0));
        g.DrawString("COMPUTER SIMULATOR", sub, shadow, new RectangleF(subRect.X + 1, subRect.Y + 1, subRect.Width, subRect.Height), fmt);
        g.DrawString("COMPUTER SIMULATOR", sub, Brushes.Gold, subRect, fmt);
    }

    private void DrawBand(Graphics g)
    {
        int top = H - BandH;
        using (var br = new SolidBrush(Color.FromArgb(190, 14, 6, 4)))
            g.FillRectangle(br, 0, top, W, BandH);
        using (var line = new Pen(Color.FromArgb(220, 255, 120, 20), 2f))
            g.DrawLine(line, 0, top, W, top);

        using var centered = new StringFormat { Alignment = StringAlignment.Center };
        using var small = new Font("Segoe UI", 10f, FontStyle.Bold);
        using var label = new SolidBrush(Color.FromArgb(255, 200, 140));
        g.DrawString("CLICK ENTER TO START", small, label, new RectangleF(0, top + 12, W, 22), centered);

        if (message.Length > 0)
        {
            using var msgFont = new Font("Segoe UI", 9f, FontStyle.Bold);
            using var msgBrush = new SolidBrush(Color.FromArgb(255, 120, 100));
            g.DrawString(message, msgFont, msgBrush, new RectangleF(0, top + 98, W, 20), centered);
        }
    }

    // ---------------------------------------------------------------- enter
    private void EnterApp()
    {
        timer.Stop();               // the animation stops once ENTER is clicked
        DialogResult = DialogResult.OK;
        Close();
    }
}