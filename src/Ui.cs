// TV Screen - colours, icons and controls. All icons are drawn here.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

static class Ui
{
    public static readonly Color Back = Color.FromArgb(18, 20, 26), Card = Color.FromArgb(28, 32, 43), Line = Color.FromArgb(50, 57, 76),
        Text = Color.FromArgb(240, 242, 248), Dim = Color.FromArgb(158, 167, 188), Accent = Color.FromArgb(59, 130, 246), Accent2 = Color.FromArgb(124, 92, 255),
        Good = Color.FromArgb(45, 212, 160), Warn = Color.FromArgb(251, 176, 72), Bad = Color.FromArgb(239, 91, 91), Teal = Color.FromArgb(45, 212, 191), Orange = Color.FromArgb(251, 146, 60);
    public static float K = 1;
    public static int S(float v) { return (int)Math.Round(v * K); }
    public static Color Mix(Color a, Color b, float t) { return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t)); }

    public static GraphicsPath Round(RectangleF r, float radius)
    {
        float d = Math.Max(1, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
        GraphicsPath g = new GraphicsPath(); g.AddArc(r.Left, r.Top, d, d, 180, 90); g.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        g.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); g.AddArc(r.Left, r.Bottom - d, d, d, 90, 90); g.CloseFigure(); return g;
    }
    public static void Box(Graphics g, RectangleF r, float radius, Color fill, Color line, float width)
    {
        using (GraphicsPath p = Round(r, radius)) { using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, p); if (width > 0) using (Pen pen = new Pen(line, width)) g.DrawPath(pen, p); }
    }
    public static void Write(Graphics g, string t, Font f, Rectangle r, Color c, TextFormatFlags flags) { TextRenderer.DrawText(g, t, f, r, c, flags | TextFormatFlags.NoPrefix); }

    // A round-cornered badge with an icon in it.
    public static void Badge(Graphics g, string icon, RectangleF r, Color c, bool on)
    {
        Box(g, r, r.Width * .28f, on ? Mix(Card, c, .26f) : Mix(Card, Color.White, .05f), Color.Empty, 0);
        float p = r.Width * .24f; Icon(g, icon, new RectangleF(r.X + p, r.Y + p, r.Width - 2 * p, r.Height - 2 * p), on ? c : Color.FromArgb(120, 128, 148));
    }

    // Icons live on a 24 x 24 grid.
    public static void Icon(Graphics g, string name, RectangleF r, Color c)
    {
        GraphicsState keep = g.Save(); g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TranslateTransform(r.X, r.Y); g.ScaleTransform(r.Width / 24f, r.Height / 24f);
        using (Pen p = new Pen(c, 2f)) using (SolidBrush b = new SolidBrush(c))
        {
            p.StartCap = p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round;
            switch (name)
            {
                case "extend":
                    using (GraphicsPath a = Round(new RectangleF(1, 6, 9, 8), 1.5f)) g.DrawPath(p, a);
                    using (GraphicsPath a = Round(new RectangleF(13, 3, 10, 11), 1.5f)) { g.FillPath(b, a); g.DrawPath(p, a); }
                    g.DrawLine(p, 3, 18, 8, 18); g.DrawLine(p, 15, 18, 21, 18); break;
                case "copy":
                    using (GraphicsPath a = Round(new RectangleF(7, 2, 16, 11), 1.5f)) g.DrawPath(p, a);
                    using (GraphicsPath a = Round(new RectangleF(1, 9, 14, 10), 1.5f)) { g.FillPath(b, a); g.DrawPath(p, a); }
                    g.DrawLine(p, 5, 22.5f, 11, 22.5f); break;
                case "box":
                    using (GraphicsPath a = Round(new RectangleF(1.5f, 8, 21, 9), 3)) g.DrawPath(p, a);
                    g.FillEllipse(b, 16.6f, 11.2f, 2.8f, 2.8f); break;
                case "tv":
                    using (GraphicsPath a = Round(new RectangleF(1.5f, 4, 21, 13), 2)) g.DrawPath(p, a);
                    g.DrawLine(p, 8, 21, 16, 21); break;
                case "sliders": foreach (float v in new[] { 5f, 12f, 19f }) g.DrawLine(p, 2, v, 22, v); g.FillEllipse(b, 13, 1.8f, 6.4f, 6.4f); g.FillEllipse(b, 5, 8.8f, 6.4f, 6.4f); g.FillEllipse(b, 14, 15.8f, 6.4f, 6.4f); break;
                case "laptop":
                    using (GraphicsPath a = Round(new RectangleF(4, 4, 16, 11), 1.8f)) g.DrawPath(p, a);
                    g.DrawLine(p, 1.5f, 19, 22.5f, 19); break;
                case "cast":
                    using (GraphicsPath a = new GraphicsPath()) { a.AddLines(new[] { new PointF(2, 8), new PointF(2, 4), new PointF(22, 4), new PointF(22, 19), new PointF(14, 19) }); g.DrawPath(p, a); }
                    g.DrawArc(p, -5, 12.5f, 14, 14, 270, 90); g.DrawArc(p, -9.5f, 8.5f, 22.5f, 22.5f, 270, 90); g.FillEllipse(b, .8f, 17.6f, 3.2f, 3.2f); break;
                case "stop": using (GraphicsPath a = Round(new RectangleF(5, 5, 14, 14), 2.5f)) g.FillPath(b, a); break;
                case "speaker": case "mute":
                    using (GraphicsPath a = new GraphicsPath()) { a.AddPolygon(new[] { new PointF(2, 9), new PointF(6, 9), new PointF(11, 4.5f), new PointF(11, 19.5f), new PointF(6, 15), new PointF(2, 15) }); g.FillPath(b, a); g.DrawPath(p, a); }
                    if (name == "speaker") { g.DrawArc(p, 9.5f, 8, 8, 8, -50, 100); g.DrawArc(p, 8, 4.5f, 14.5f, 15, -52, 104); }
                    else { g.DrawLine(p, 16, 9, 22, 15); g.DrawLine(p, 22, 9, 16, 15); }
                    break;
                case "swap":
                    g.DrawLines(p, new[] { new PointF(17, 3), new PointF(21, 7), new PointF(17, 11) }); g.DrawLine(p, 3, 7, 20, 7);
                    g.DrawLines(p, new[] { new PointF(7, 13), new PointF(3, 17), new PointF(7, 21) }); g.DrawLine(p, 4, 17, 21, 17); break;
                case "motion": g.FillPolygon(b, new[] { new PointF(12, 4), new PointF(22, 12), new PointF(12, 20) }); g.DrawLine(p, 2, 7, 8, 7); g.DrawLine(p, 4, 12, 9, 12); g.DrawLine(p, 2, 17, 8, 17); break;
                case "clock": g.DrawEllipse(p, 2, 2, 20, 20); g.DrawLines(p, new[] { new PointF(12, 6.5f), new PointF(12, 12), new PointF(16, 14.5f) }); break;
                case "wifi": g.DrawArc(p, 1, 4, 22, 22, 225, 90); g.DrawArc(p, 5.5f, 9, 13, 13, 225, 90); g.FillEllipse(b, 10, 16, 4, 4); break;
                case "gauge": g.DrawArc(p, 2, 4, 20, 20, 180, 180); g.DrawLine(p, 12, 14, 16.5f, 8.5f); g.FillEllipse(b, 10, 12.2f, 4, 4); g.DrawLine(p, 5, 19.5f, 19, 19.5f); break;
                case "chip":
                    using (GraphicsPath a = Round(new RectangleF(6, 6, 12, 12), 2)) g.DrawPath(p, a);
                    foreach (float v in new[] { 9f, 15f }) { g.DrawLine(p, v, 2, v, 5); g.DrawLine(p, v, 19, v, 22); g.DrawLine(p, 2, v, 5, v); g.DrawLine(p, 19, v, 22, v); }
                    break;
                case "arrange":
                    using (GraphicsPath a = Round(new RectangleF(2, 8, 11, 8), 1.5f)) g.DrawPath(p, a);
                    using (GraphicsPath a = Round(new RectangleF(16, 5, 6, 11), 1.5f)) g.DrawPath(p, a);
                    g.DrawLine(p, 5, 20, 19, 20); break;
                case "log": g.DrawLines(p, new[] { new PointF(14, 2), new PointF(5, 2), new PointF(5, 22), new PointF(19, 22), new PointF(19, 7), new PointF(14, 2) }); g.DrawLine(p, 9, 11, 15, 11); g.DrawLine(p, 9, 16, 15, 16); break;
                case "shield": g.DrawLines(p, new[] { new PointF(12, 2), new PointF(21, 5), new PointF(20, 14), new PointF(12, 22), new PointF(4, 14), new PointF(3, 5), new PointF(12, 2) }); g.DrawLines(p, new[] { new PointF(8, 11), new PointF(11, 14.5f), new PointF(16, 8.5f) }); break;
                case "down": g.DrawLines(p, new[] { new PointF(5, 9), new PointF(12, 16), new PointF(19, 9) }); break;
                case "check": g.DrawLines(p, new[] { new PointF(4, 12.5f), new PointF(10, 18), new PointF(20, 6) }); break;
                case "search": g.DrawEllipse(p, 3, 3, 13, 13); g.DrawLine(p, 15, 15, 21, 21); break;
                case "alert": g.DrawLines(p, new[] { new PointF(12, 3), new PointF(22.5f, 21), new PointF(1.5f, 21), new PointF(12, 3) }); g.DrawLine(p, 12, 10, 12, 14.5f); g.FillEllipse(b, 10.8f, 16.8f, 2.4f, 2.4f); break;
            }
        }
        g.Restore(keep);
    }
}

// The picture at the top. The TV in it shows what the real one is doing.
class Hero : Control
{
    public const int Off = 0, Joining = 1, Extend = 2, Copy = 3;
    readonly Image[] art = new Image[6]; int state, from, to; bool laptop; float fade = 1, phase; Bitmap still;
    readonly Timer clock = new Timer();
    public Hero()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true); SetStyle(ControlStyles.Selectable, false);
        clock.Interval = 50; clock.Tick += delegate { Step(); };
    }
    static Image Load(string n, Size s)
    {
        using (System.IO.Stream f = typeof(Hero).Assembly.GetManifestResourceStream(n)) using (Image i = Image.FromStream(f))
        {
            Bitmap b = new Bitmap(s.Width, s.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(i, new Rectangle(Point.Empty, s)); }
            return b;
        }
    }
    int Picture(int s) { return (s == Extend ? 1 : s == Copy ? 2 : 0) + (laptop ? 3 : 0); }
    public int State
    {
        get { return state; }
        set { if (state == value && to == Picture(value)) return; from = to; to = Picture(value); state = value; fade = from == to ? 1 : 0; if (still != null) still.Dispose(); still = null; phase = 0; clock.Enabled = true; Invalidate(); }
    }
    public bool Laptop { set { laptop = value; } }      // takes effect with the next State
    void Step()
    {
        Form f = FindForm(); if (f == null || !f.Visible || f.WindowState == FormWindowState.Minimized) return;
        phase += .05f;
        if (fade < 1) { fade = Math.Min(1, fade + .1f); if (still != null) still.Dispose(); still = null; Invalidate(); }
        else if (state == Off) { clock.Enabled = false; Invalidate(); }
        else Invalidate(new Rectangle(Ui.S(196), Ui.S(84), Ui.S(122), Ui.S(62)));
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        string[] names = { "off", "extend", "copy", "mac_off", "mac_extend", "mac_copy" };
        foreach (int i in new[] { from, to }) if (art[i] == null) art[i] = Load("hero_" + names[i] + ".png", Size);
        if (still == null)
        {
            still = new Bitmap(Width, Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(still))
            {
                g.DrawImage(art[fade < 1 ? from : to], new Rectangle(0, 0, Width, Height));
                if (fade < 1) using (System.Drawing.Imaging.ImageAttributes a = new System.Drawing.Imaging.ImageAttributes())
                { System.Drawing.Imaging.ColorMatrix m = new System.Drawing.Imaging.ColorMatrix(); m.Matrix33 = fade; a.SetColorMatrix(m); g.DrawImage(art[to], new Rectangle(0, 0, Width, Height), 0, 0, Width, Height, GraphicsUnit.Pixel, a); }
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                using (Font f = new Font("Segoe UI Semibold", 18f)) using (SolidBrush b = new SolidBrush(Ui.Text)) g.DrawString("TV Screen", f, b, Ui.S(20), Ui.S(12));
                using (Font f = new Font("Segoe UI", 9f)) using (SolidBrush b = new SolidBrush(Color.FromArgb(190, 198, 220))) g.DrawString("Wireless monitor for your PC", f, b, Ui.S(23), Ui.S(44));
            }
        }
        Graphics v = e.Graphics; v.DrawImage(still, new Rectangle(0, 0, Width, Height)); v.SmoothingMode = SmoothingMode.AntiAlias;
        // Signal between PC and TV.
        Color c = state == Joining ? Ui.Accent : state == Extend ? Ui.Teal : state == Copy ? Ui.Orange : Color.FromArgb(96, 104, 140);
        for (int i = 0; i < 7; i++)
        {
            float x = 206 + i * 16.5f, y = 116 - (float)Math.Sin(i / 6.0 * Math.PI) * 14, glow = .3f;
            if (state != Off) { double d = (phase * (state == Joining ? 1.4 : .7) - i / 7.0) % 1.0; if (d < 0) d += 1; glow = (float)Math.Max(.25, 1 - d * 1.6); }
            float r = 2.2f + glow * 1.8f;
            using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(255 * glow), c))) v.FillEllipse(b, Ui.K * (x - r), Ui.K * (y - r), Ui.K * 2 * r, Ui.K * 2 * r);
        }
    }
}

class Pressable : Button
{
    protected bool Hot;
    public Pressable()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        Cursor = Cursors.Hand; FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0;
    }
    protected override void OnMouseEnter(EventArgs e) { Hot = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { Hot = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    protected RectangleF Frame { get { float o = Math.Max(1, Ui.K); return new RectangleF(o, o, Width - 1 - 2 * o, Height - 1 - 2 * o); } }
    protected Graphics Begin(PaintEventArgs e) { Graphics g = e.Graphics; g.Clear(Parent.BackColor); g.SmoothingMode = SmoothingMode.AntiAlias; return g; }
}

class BigButton : Pressable
{
    public string Picture; public bool Quiet; public bool Danger;
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = Begin(e); RectangleF r = Frame; Color text = Ui.Text;
        using (GraphicsPath p = Ui.Round(r, Ui.S(12)))
        {
            if (!Enabled) { using (SolidBrush b = new SolidBrush(Color.FromArgb(38, 43, 56))) g.FillPath(b, p); text = Color.FromArgb(116, 124, 144); }
            else if (Quiet || Danger) { Color c = Danger ? Ui.Mix(Ui.Card, Ui.Bad, Hot ? .5f : .34f) : Ui.Mix(Ui.Card, Color.White, Hot ? .12f : .04f); using (SolidBrush b = new SolidBrush(c)) g.FillPath(b, p); using (Pen pen = new Pen(Danger ? Ui.Bad : Ui.Line, Ui.K)) g.DrawPath(pen, p); }
            else using (LinearGradientBrush b = new LinearGradientBrush(r, Hot ? Ui.Mix(Ui.Accent, Color.White, .12f) : Ui.Accent, Hot ? Ui.Mix(Ui.Accent2, Color.White, .12f) : Ui.Accent2, 0f)) g.FillPath(b, p);
            if (Focused && ShowFocusCues) using (Pen pen = new Pen(Color.White, 2 * Ui.K)) g.DrawPath(pen, p);
        }
        Size t = TextRenderer.MeasureText(g, Text, Font, Size, TextFormatFlags.NoPrefix); int i = Picture == null ? 0 : (int)(Font.Height * 1.0f), gap = Picture == null ? 0 : Ui.S(8);
        int x = (Width - t.Width - i - gap) / 2;
        if (Picture != null) Ui.Icon(g, Picture, new RectangleF(x, (Height - i) / 2f, i, i), text);
        Ui.Write(g, Text, Font, new Rectangle(x + i + gap, 0, t.Width + 4, Height), text, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
    }
}

// A card with an icon, a title and a line of explanation.
class CardButton : Pressable
{
    public string Picture, Sub, State; public Color StateTint; public bool Selected, Chevron; public Color Tint = Ui.Accent;
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = Begin(e); RectangleF r = Frame;
        Color fill = Selected ? Ui.Mix(Ui.Card, Tint, Enabled ? .16f : .08f) : Ui.Card; if (Hot && Enabled) fill = Ui.Mix(fill, Color.White, .05f);
        bool mark = Selected || (Focused && ShowFocusCues);
        Ui.Box(g, r, Ui.S(12), fill, mark ? Enabled ? Tint : Ui.Mix(Ui.Card, Tint, .5f) : Ui.Line, mark ? 2 * Ui.K : Ui.K);
        int pad = Ui.S(12), icon = Ui.S(38), right = Chevron ? Ui.S(34) : Selected ? Ui.S(28) : pad;
        bool tall = Height > Ui.S(80);
        Ui.Badge(g, Picture, new RectangleF(pad + 1, tall ? pad : (Height - icon) / 2f, icon, icon), Tint, Selected || Chevron);
        int x = pad + icon + Ui.S(11);
        Color title = Enabled || Selected ? Ui.Text : Ui.Dim;
        using (Font b = new Font("Segoe UI Semibold", Font.Size + .8f))
        {
            int h = b.Height, top = tall ? pad : (Height - h - Font.Height) / 2;
            Ui.Write(g, Text, b, new Rectangle(x, top, Width - x - right, h + 2), title, TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            Ui.Write(g, Sub, Font, new Rectangle(x, top + h, Width - x - pad, Height - top - h - Ui.S(4)), Ui.Dim, TextFormatFlags.Left | (tall ? TextFormatFlags.WordBreak : TextFormatFlags.EndEllipsis));
        }
        if (!string.IsNullOrEmpty(State))
        {
            int w = TextRenderer.MeasureText(g, State, Font, Size.Empty, TextFormatFlags.NoPadding).Width + 2, sx = Width - Ui.S(42) - w; float d = Ui.S(8);
            Ui.Write(g, State, Font, new Rectangle(sx, (Height - Font.Height) / 2, w + 2, Font.Height + 2), StateTint, TextFormatFlags.Left | TextFormatFlags.NoPadding);
            using (SolidBrush b = new SolidBrush(StateTint)) g.FillEllipse(b, sx - d - Ui.S(6), (Height - d) / 2f, d, d);
        }
        if (Chevron) Ui.Icon(g, "down", new RectangleF(Width - Ui.S(32), (Height - Ui.S(15)) / 2f, Ui.S(15), Ui.S(15)), Ui.Dim);
        else if (Selected) { float d = Ui.S(17); RectangleF c = new RectangleF(Width - d - Ui.S(10), Ui.S(10), d, d); using (SolidBrush b = new SolidBrush(Tint)) g.FillEllipse(b, c); c.Inflate(-d * .24f, -d * .24f); Ui.Icon(g, "check", c, Ui.Back); }
    }
}

// On/off switch with an icon; a CheckBox underneath, so keyboard and screen readers work.
class Switch : CheckBox
{
    public string Picture, Sub; public Color Tint = Ui.Accent; bool hot;
    public Switch() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true); AutoSize = false; Cursor = Cursors.Hand; }
    protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hot = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnCheckedChanged(EventArgs e) { Invalidate(); base.OnCheckedChanged(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; g.Clear(Parent.BackColor); g.SmoothingMode = SmoothingMode.AntiAlias;
        int i = Ui.S(30); Ui.Badge(g, Picture, new RectangleF(0, (Height - i) / 2f, i, i), Tint, Checked);
        float w = Ui.S(40), h = Ui.S(22); RectangleF t = new RectangleF(Width - w - 2, (Height - h) / 2f, w, h);
        Ui.Box(g, t, h / 2, Checked ? Tint : Color.FromArgb(hot ? 78 : 64, 72, 92), Focused && ShowFocusCues ? Color.White : Color.Empty, Focused && ShowFocusCues ? 1.5f * Ui.K : 0);
        float k = h - Ui.S(6); using (SolidBrush b = new SolidBrush(Color.White)) g.FillEllipse(b, Checked ? t.Right - k - Ui.S(3) : t.X + Ui.S(3), t.Y + Ui.S(3), k, k);
        int x = i + Ui.S(11), top = (Height - 2 * Font.Height) / 2; Rectangle r = new Rectangle(x, top, (int)t.X - x - Ui.S(6), Font.Height + 2);
        Ui.Write(g, Text, Font, r, Ui.Text, TextFormatFlags.Left | TextFormatFlags.EndEllipsis); r.Y += Font.Height;
        using (Font f = new Font(Font.FontFamily, Font.Size - .7f)) Ui.Write(g, Sub, f, r, Ui.Dim, TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
    }
}

// One of a few choices, side by side.
class Choice : RadioButton
{
    bool hot;
    public Choice() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true); Appearance = Appearance.Button; AutoSize = false; Cursor = Cursors.Hand; }
    protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hot = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnCheckedChanged(EventArgs e) { Invalidate(); base.OnCheckedChanged(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; g.Clear(Parent.BackColor); g.SmoothingMode = SmoothingMode.AntiAlias;
        if (Checked || hot) Ui.Box(g, new RectangleF(1, 1, Width - 3, Height - 3), Ui.S(7), Checked ? Ui.Accent : Ui.Mix(Parent.BackColor, Color.White, .07f), Color.White, Focused && ShowFocusCues ? Ui.K : 0);
        Ui.Write(g, Text, Font, ClientRectangle, Checked ? Color.White : Ui.Dim, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}

// Panel drawn as a rounded card.
class CardPanel : Panel
{
    public Color Fill = Ui.Card, Edge = Ui.Line; public float Radius = 12;
    public CardPanel() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true); }
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent.BackColor); e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Ui.Box(e.Graphics, new RectangleF(1, 1, Width - 3, Height - 3), Ui.S(Radius), Fill, Edge, Ui.K); base.OnPaint(e);
    }
}

// Live figure while connected; the first tile also draws the last minute.
class Tile : Control
{
    public string Picture, Caption, Value = "-", Note = ""; public Color Tint = Ui.Accent; public bool Live; public readonly List<float> History = new List<float>(); public float Top100 = 60;
    public Tile() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true); SetStyle(ControlStyles.Selectable, false); }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; g.Clear(Parent.BackColor); g.SmoothingMode = SmoothingMode.AntiAlias; RectangleF r = new RectangleF(1, 1, Width - 3, Height - 3);
        Ui.Box(g, r, Ui.S(12), Ui.Card, Ui.Line, Ui.K);
        if (Live && History.Count > 1)
        {
            float w = Width - Ui.S(4), h = Ui.S(20), step = w / 59f, x0 = Ui.S(2) + w - (History.Count - 1) * step, y1 = Height - Ui.S(4);
            List<PointF> p = new List<PointF>(); for (int i = 0; i < History.Count; i++) p.Add(new PointF(x0 + i * step, y1 - h * Math.Min(1, History[i] / Top100)));
            using (GraphicsPath clip = Ui.Round(r, Ui.S(12))) { g.SetClip(clip); List<PointF> a = new List<PointF>(p); a.Add(new PointF(p[p.Count - 1].X, Height)); a.Add(new PointF(p[0].X, Height)); using (SolidBrush b = new SolidBrush(Color.FromArgb(46, Tint))) g.FillPolygon(b, a.ToArray()); using (Pen pen = new Pen(Color.FromArgb(150, Tint), 1.5f * Ui.K)) g.DrawLines(pen, p.ToArray()); g.ResetClip(); }
        }
        int pad = Ui.S(10), ic = Ui.S(14); Color dim = Live ? Ui.Dim : Color.FromArgb(104, 112, 132);
        Ui.Icon(g, Picture, new RectangleF(pad, pad + Ui.S(1), ic, ic), Live ? Tint : dim);
        using (Font s = new Font(Font.FontFamily, 8.2f))
        {
            Ui.Write(g, Caption, s, new Rectangle(pad + ic + Ui.S(4), pad - Ui.S(1), Width - pad - ic, s.Height + 2), dim, TextFormatFlags.Left);
            using (Font b = new Font("Segoe UI Semibold", Value.Length > 8 ? 11f : 13f)) Ui.Write(g, Live ? Value : "-", b, new Rectangle(pad - Ui.S(3), pad + Ui.S(15), Width - pad, b.Height + 2), Live ? Ui.Text : dim, TextFormatFlags.Left);
            if (Live && Note != "") Ui.Write(g, Note, s, new Rectangle(pad - Ui.S(2), Height - s.Height - Ui.S(6), Width - pad, s.Height + 2), Ui.Mix(Ui.Dim, Color.White, .25f), TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        }
    }
}

class DarkMenu : ToolStripProfessionalRenderer
{
    class Colors : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return Ui.Card; } } public override Color MenuBorder { get { return Ui.Line; } } public override Color MenuItemBorder { get { return Ui.Accent; } }
        public override Color MenuItemSelected { get { return Color.FromArgb(46, 60, 92); } } public override Color MenuItemSelectedGradientBegin { get { return MenuItemSelected; } } public override Color MenuItemSelectedGradientEnd { get { return MenuItemSelected; } }
        public override Color ImageMarginGradientBegin { get { return Ui.Card; } } public override Color ImageMarginGradientMiddle { get { return Ui.Card; } } public override Color ImageMarginGradientEnd { get { return Ui.Card; } }
        public override Color SeparatorDark { get { return Ui.Line; } } public override Color SeparatorLight { get { return Ui.Card; } }
    }
    public DarkMenu() : base(new Colors()) { RoundedEdges = false; }
    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) { e.TextColor = e.Item.Enabled && !(e.Item.Tag is Color) ? Ui.Text : e.Item.Enabled ? (Color)e.Item.Tag : Ui.Dim; base.OnRenderItemText(e); }
}
