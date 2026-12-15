using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace HostLens
{
    // ================= 设计系统 =================
    public static class Ui
    {
        public static float K = 1f;                       // DPI 缩放系数
        public static int S(int v) { return (int)Math.Round(v * K); }
        public static float SF(float v) { return v * K; }

        public static readonly Color Bg = Color.FromArgb(0xF4, 0xF5, 0xF9);
        public static readonly Color Card = Color.White;
        public static readonly Color Line = Color.FromArgb(0xE6, 0xE9, 0xF0);
        public static readonly Color TextDark = Color.FromArgb(0x0F, 0x17, 0x29);
        public static readonly Color TextMid = Color.FromArgb(0x55, 0x60, 0x72);
        public static readonly Color TextLight = Color.FromArgb(0x93, 0x9D, 0xAE);
        public static readonly Color Accent = Color.FromArgb(0x25, 0x63, 0xEB);
        public static readonly Color AccentDeep = Color.FromArgb(0x1D, 0x4E, 0xD8);
        public static readonly Color AccentSoft = Color.FromArgb(0xEF, 0xF4, 0xFF);
        public static readonly Color Green = Color.FromArgb(0x15, 0x9E, 0x5B);
        public static readonly Color Red = Color.FromArgb(0xDC, 0x26, 0x26);
        public static readonly Color Amber = Color.FromArgb(0xB4, 0x53, 0x09);
        public static readonly Color ConsoleBg = Color.FromArgb(0x0B, 0x12, 0x20);
        public static readonly Color ConsoleText = Color.FromArgb(0xC9, 0xD1, 0xD9);

        static Font _fTitle, _fH1, _fBody, _fBold, _fSmall, _fMono, _fNum;

        static Font Make(float size, FontStyle st)
        {
            string name = "Microsoft YaHei UI";
            try
            {
                using (InstalledFontCollection fc = new InstalledFontCollection())
                {
                    bool ok = false;
                    foreach (FontFamily ff in fc.Families) { if (ff.Name == name) { ok = true; break; } }
                    if (!ok) name = "Microsoft YaHei";
                }
            }
            catch { name = "Microsoft YaHei"; }
            try { return new Font(name, size, st, GraphicsUnit.Point); }
            catch { return new Font(FontFamily.GenericSansSerif, size, st, GraphicsUnit.Point); }
        }

        public static Font Title { get { if (_fTitle == null) _fTitle = Make(12.5f, FontStyle.Bold); return _fTitle; } }
        public static Font H1 { get { if (_fH1 == null) _fH1 = Make(10.5f, FontStyle.Bold); return _fH1; } }
        public static Font Body { get { if (_fBody == null) _fBody = Make(9.5f, FontStyle.Regular); return _fBody; } }
        public static Font Bold { get { if (_fBold == null) _fBold = Make(9.5f, FontStyle.Bold); return _fBold; } }
        public static Font Small { get { if (_fSmall == null) _fSmall = Make(8.25f, FontStyle.Regular); return _fSmall; } }
        public static Font Num { get { if (_fNum == null) _fNum = Make(8.75f, FontStyle.Regular); return _fNum; } }
        public static Font Mono
        {
            get
            {
                if (_fMono == null)
                {
                    try { _fMono = new Font("Consolas", 9f, FontStyle.Regular, GraphicsUnit.Point); }
                    catch { _fMono = Make(9f, FontStyle.Regular); }
                }
                return _fMono;
            }
        }

        public static GraphicsPath Round(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            int d = radius * 2;
            if (d <= 0) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d - 1, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d - 1, r.Bottom - d - 1, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d - 1, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void FillRound(Graphics g, Rectangle r, int radius, Color c)
        {
            using (GraphicsPath p = Round(r, radius))
            using (SolidBrush b = new SolidBrush(c))
                g.FillPath(b, p);
        }

        public static void StrokeRound(Graphics g, Rectangle r, int radius, Color c, float w)
        {
            using (GraphicsPath p = Round(r, radius))
            using (Pen pen = new Pen(c, w))
                g.DrawPath(pen, p);
        }

        public static void Text(Graphics g, string s, Font f, Color c, Point pt)
        {
            TextRenderer.DrawText(g, s, f, pt, c, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }

        public static Size TextSize(string s, Font f)
        {
            return TextRenderer.MeasureText(s, f, new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }

        public static void Shadow(Graphics g, Rectangle r, int radius)
        {
            for (int i = 3; i >= 1; i--)
            {
                Rectangle rr = new Rectangle(r.X - i, r.Y + i, r.Width + i * 2, r.Height + i);
                using (GraphicsPath p = Round(rr, radius + i))
                using (SolidBrush b = new SolidBrush(Color.FromArgb(7, 16, 24, 40)))
                    g.FillPath(b, p);
            }
        }
    }

    // ================= 按钮 =================
    public enum BtnStyle { Accent, Ghost, Soft, Danger }

    public class FlatButton : Control
    {
        public BtnStyle Style = BtnStyle.Ghost;
        public int Radius = 10;
        bool hover, press;

        public FlatButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Font = Ui.Body;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; press = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { press = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { press = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Color bg, fg, border;

            switch (Style)
            {
                case BtnStyle.Accent:
                    bg = !Enabled ? Color.FromArgb(0xD8, 0xDE, 0xEB) : (press ? Ui.AccentDeep : (hover ? Color.FromArgb(0x3B, 0x78, 0xF6) : Ui.Accent));
                    fg = Color.White; border = Color.Empty;
                    break;
                case BtnStyle.Danger:
                    bg = press ? Color.FromArgb(0xB9, 0x1C, 0x1C) : (hover ? Color.FromArgb(0xEF, 0x44, 0x44) : Ui.Red);
                    fg = Color.White; border = Color.Empty;
                    break;
                case BtnStyle.Soft:
                    bg = press ? Color.FromArgb(0xE3, 0xEB, 0xFC) : (hover ? Color.FromArgb(0xE8, 0xEF, 0xFE) : Ui.AccentSoft);
                    fg = Ui.Accent; border = Color.Empty;
                    break;
                default:
                    bg = press ? Color.FromArgb(0xEC, 0xEF, 0xF5) : (hover ? Color.FromArgb(0xF3, 0xF5, 0xF9) : Color.White);
                    fg = Enabled ? Ui.TextDark : Ui.TextLight;
                    border = Ui.Line;
                    break;
            }

            using (GraphicsPath p = Ui.Round(r, Radius))
            using (SolidBrush b = new SolidBrush(bg))
            using (Pen pen = new Pen(border == Color.Empty ? bg : border, 1f))
            {
                g.FillPath(b, p);
                if (border != Color.Empty) g.DrawPath(pen, p);
            }

            Size ts = Ui.TextSize(Text, Font);
            Ui.Text(g, Text, Font, fg, new Point((Width - ts.Width) / 2, (Height - ts.Height) / 2));
        }
    }

    // ================= 窗口按钮 =================
    public class WinBtn : Control
    {
        public int Kind;     // 0 最小化 1 最大化 2 关闭
        bool hover;

        public WinBtn(int kind)
        {
            Kind = kind;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (hover)
            {
                Color c = Kind == 2 ? Color.FromArgb(0xE8, 0x18, 0x2C) : Color.FromArgb(0xEC, 0xEF, 0xF5);
                using (SolidBrush b = new SolidBrush(c)) g.FillRectangle(b, ClientRectangle);
            }
            Color fg = (hover && Kind == 2) ? Color.White : Ui.TextMid;
            float s = Ui.K;
            int cx = Width / 2, cy = Height / 2;
            using (Pen pen = new Pen(fg, Math.Max(1f, 1.05f * s)))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                int a = (int)(5 * s);
                if (Kind == 0) g.DrawLine(pen, cx - a, cy, cx + a, cy);
                else if (Kind == 1)
                {
                    int b2 = (int)(4.5f * s);
                    g.DrawRectangle(pen, cx - b2, cy - b2, b2 * 2, b2 * 2);
                }
                else
                {
                    g.DrawLine(pen, cx - a, cy - a, cx + a, cy + a);
                    g.DrawLine(pen, cx + a, cy - a, cx - a, cy + a);
                }
            }
        }
    }

    // ================= 卡片 =================
    public class Card : Panel
    {
        public string Caption = "";
        public string Hint = "";

        public Card()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Ui.Bg;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            Rectangle r = new Rectangle(Ui.S(2), Ui.S(2), Width - Ui.S(5), Height - Ui.S(5));
            Ui.Shadow(g, r, Ui.S(12));
            Ui.FillRound(g, r, Ui.S(12), Ui.Card);
            Ui.StrokeRound(g, r, Ui.S(12), Ui.Line, 1f);

            if (Caption != "")
                Ui.Text(g, Caption, Ui.H1, Ui.TextDark, new Point(Ui.S(18), Ui.S(16)));
            if (Hint != "")
            {
                Size ts = Ui.TextSize(Hint, Ui.Small);
                Ui.Text(g, Hint, Ui.Small, Ui.TextLight, new Point(Width - Ui.S(18) - ts.Width, Ui.S(19)));
            }
        }
    }

    // ================= 进度条 =================
    public class ThinProgress : Control
    {
        double _v;
        public double Value
        {
            get { return _v; }
            set { _v = value < 0 ? 0 : (value > 1 ? 1 : value); Invalidate(); }
        }

        public ThinProgress()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int h = Ui.S(8);
            Rectangle bg = new Rectangle(0, (Height - h) / 2, Width, h);
            Ui.FillRound(g, bg, h / 2, Color.FromArgb(0xEB, 0xEE, 0xF4));
            int w = (int)(Width * _v);
            if (w > h)
            {
                Rectangle fg = new Rectangle(0, (Height - h) / 2, w, h);
                using (LinearGradientBrush lb = new LinearGradientBrush(
                    new Rectangle(0, 0, Math.Max(w, 2), h), Ui.Accent, Color.FromArgb(0x60, 0xA5, 0xFA), LinearGradientMode.Horizontal))
                using (GraphicsPath p = Ui.Round(fg, h / 2))
                    g.FillPath(lb, p);
            }
        }
    }

    // ================= 输入框 =================
    public class TextField : Panel
    {
        public TextBox Box;
        bool focus;

        public TextField()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Ui.Bg;
            Box = new TextBox();
            Box.BorderStyle = BorderStyle.None;
            Box.Font = Ui.Body;
            Box.BackColor = Color.FromArgb(0xF8, 0xF9, 0xFC);
            Box.ForeColor = Ui.TextDark;
            Box.GotFocus += delegate { focus = true; Invalidate(); };
            Box.LostFocus += delegate { focus = false; Invalidate(); };
            Controls.Add(Box);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Box.SetBounds(Ui.S(14), (Height - Box.Height) / 2, Width - Ui.S(28), Box.Height);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Ui.FillRound(g, r, Ui.S(9), Box.BackColor);
            Ui.StrokeRound(g, r, Ui.S(9), focus ? Ui.Accent : Ui.Line, 1f);
        }
    }

    // ================= 复选列表 =================
    public class CheckList : Control
    {
        class Row { public bool IsGroup; public int G; public int I; public int Y; public int H; }

        public List<Group> Groups = new List<Group>();
        public event EventHandler SelectionChanged;
        public Item HoverItem;

        List<Row> rows = new List<Row>();
        int scroll, contentH;
        bool dragBar; int dragY, dragScroll;
        int hoverRow = -1;
        bool downRow = false; int downIdx = -1;

        public CheckList()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.White;
        }

        public void SetGroups(List<Group> gs)
        {
            Groups = gs;
            Recalc();
            Invalidate();
        }

        void Recalc()
        {
            rows.Clear();
            int y = Ui.S(6);
            for (int gi = 0; gi < Groups.Count; gi++)
            {
                Row gh = new Row();
                gh.IsGroup = true; gh.G = gi; gh.Y = y; gh.H = Ui.S(38);
                rows.Add(gh);
                y += gh.H;
                for (int ii = 0; ii < Groups[gi].Items.Count; ii++)
                {
                    Row r = new Row();
                    r.IsGroup = false; r.G = gi; r.I = ii; r.Y = y; r.H = Ui.S(34);
                    rows.Add(r);
                    y += r.H;
                }
                y += Ui.S(6);
            }
            contentH = y + Ui.S(6);
            scroll = Clamp(scroll);
        }

        int Clamp(int v)
        {
            int max = Math.Max(0, contentH - Height);
            if (v < 0) return 0;
            if (v > max) return max;
            return v;
        }

        int RowAt(Point pt)
        {
            Point p = new Point(pt.X, pt.Y + scroll);
            for (int i = 0; i < rows.Count; i++)
                if (p.Y >= rows[i].Y && p.Y < rows[i].Y + rows[i].H)
                    return i;
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragBar)
            {
                int track = Height - Ui.S(4);
                int thumbH = ThumbH();
                int maxScroll = Math.Max(1, contentH - Height);
                int delta = (e.Y - dragY) * maxScroll / Math.Max(1, track - thumbH);
                scroll = Clamp(dragScroll + delta);
                Invalidate();
                return;
            }
            int idx = RowAt(e.Location);
            if (idx != hoverRow) { hoverRow = idx; Invalidate(); }
            HoverItem = (idx >= 0 && !rows[idx].IsGroup) ? Groups[rows[idx].G].Items[rows[idx].I] : null;
            Cursor = idx >= 0 ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hoverRow = -1; HoverItem = null; Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (ScrollbarRect().Contains(e.Location) && contentH > Height)
            {
                dragBar = true; dragY = e.Y; dragScroll = scroll;
                return;
            }
            downIdx = RowAt(e.Location);
            downRow = downIdx >= 0;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (dragBar) { dragBar = false; return; }
            int idx = RowAt(e.Location);
            if (downRow && idx == downIdx && idx >= 0) Toggle(rows[idx]);
            downRow = false; downIdx = -1;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            int delta = e.Delta / 120 * Ui.S(52);
            scroll = Clamp(scroll - delta);
            Invalidate();
            base.OnMouseWheel(e);
        }

        public void SelectAll(bool v)
        {
            foreach (Group g in Groups) { g.Selected = v; foreach (Item it in g.Items) it.Selected = v; }
            Invalidate();
            OnChanged();
        }

        void Toggle(Row r)
        {
            if (r.IsGroup)
            {
                Group g = Groups[r.G];
                bool all = true;
                foreach (Item it in g.Items) if (!it.Selected) { all = false; break; }
                bool nv = !all;
                g.Selected = nv;
                foreach (Item it in g.Items) it.Selected = nv;
            }
            else
            {
                Item it = Groups[r.G].Items[r.I];
                it.Selected = !it.Selected;
                Groups[r.G].Selected = AllSelected(Groups[r.G]);
            }
            Invalidate();
            OnChanged();
        }

        public static bool AllSelected(Group g)
        {
            foreach (Item it in g.Items) if (!it.Selected) return false;
            return true;
        }

        void OnChanged()
        {
            if (SelectionChanged != null) SelectionChanged(this, EventArgs.Empty);
        }

        Rectangle ScrollbarRect()
        {
            return new Rectangle(Width - Ui.S(9), 0, Ui.S(6), Height);
        }

        int ThumbH()
        {
            if (contentH <= 0) return Height;
            int h = (int)((double)Height * Height / contentH);
            return Math.Max(Ui.S(36), Math.Min(Height, h));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush bg = new SolidBrush(Color.White)) g.FillRectangle(bg, ClientRectangle);

            for (int i = 0; i < rows.Count; i++)
            {
                Row r = rows[i];
                int y = r.Y - scroll;
                if (y + r.H < 0 || y > Height) continue;

                if (r.IsGroup)
                {
                    Group g2 = Groups[r.G];
                    int barH = Ui.S(15);
                    Rectangle bar = new Rectangle(Ui.S(16), y + (r.H - barH) / 2 - Ui.S(3), Ui.S(3), barH);
                    bool any = false;
                    foreach (Item it in g2.Items) if (it.Selected) { any = true; break; }
                    Ui.FillRound(g, bar, Ui.S(2), any ? Ui.Accent : Color.FromArgb(0xD8, 0xDE, 0xE9));
                    Ui.Text(g, g2.Title, Ui.H1, Ui.TextDark, new Point(Ui.S(28), y + Ui.S(8)));

                    int sel = 0;
                    foreach (Item it in g2.Items) if (it.Selected) sel++;
                    string cnt = sel + "/" + g2.Items.Count;
                    Size cs = Ui.TextSize(cnt, Ui.Num);
                    Ui.Text(g, cnt, Ui.Num, sel == g2.Items.Count ? Ui.Accent : Ui.TextLight,
                        new Point(Width - Ui.S(22) - cs.Width, y + Ui.S(10)));
                }
                else
                {
                    Item it = Groups[r.G].Items[r.I];
                    bool hov = (i == hoverRow);
                    Rectangle rr = new Rectangle(Ui.S(10), y + Ui.S(1), Width - Ui.S(26), r.H - Ui.S(2));
                    if (hov) Ui.FillRound(g, rr, Ui.S(8), Color.FromArgb(0xF4, 0xF6, 0xFC));

                    int bs = Ui.S(17);
                    Rectangle box = new Rectangle(Ui.S(30), y + (r.H - bs) / 2, bs, bs);
                    if (it.Selected)
                    {
                        Ui.FillRound(g, box, Ui.S(5), Ui.Accent);
                        using (Pen pen = new Pen(Color.White, Math.Max(1.4f, 1.8f * Ui.K)))
                        {
                            pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                            Point p1 = new Point(box.X + (int)(bs * 0.24), box.Y + (int)(bs * 0.53));
                            Point p2 = new Point(box.X + (int)(bs * 0.43), box.Y + (int)(bs * 0.72));
                            Point p3 = new Point(box.X + (int)(bs * 0.76), box.Y + (int)(bs * 0.30));
                            g.DrawLines(pen, new Point[] { p1, p2, p3 });
                        }
                    }
                    else
                    {
                        Ui.FillRound(g, box, Ui.S(5), Color.White);
                        Ui.StrokeRound(g, box, Ui.S(5), hov ? Color.FromArgb(0xB8, 0xC2, 0xD4) : Color.FromArgb(0xCB, 0xD3, 0xE0), 1.2f);
                    }

                    Ui.Text(g, it.Name, Ui.Body, it.Selected ? Ui.TextDark : Ui.TextMid,
                        new Point(Ui.S(58), y + (r.H - Ui.TextSize("测", Ui.Body).Height) / 2));

                    if (it.Preview != "")
                    {
                        Size ps = Ui.TextSize(it.Preview, Ui.Small);
                        int maxW = Width - Ui.S(58) - Ui.S(120);
                        string pv = it.Preview;
                        if (ps.Width > maxW)
                        {
                            while (pv.Length > 4 && Ui.TextSize(pv + "…", Ui.Small).Width > maxW)
                                pv = pv.Substring(0, pv.Length - 1);
                            pv = pv + "…";
                            ps = Ui.TextSize(pv, Ui.Small);
                        }
                        Ui.Text(g, pv, Ui.Small, Color.FromArgb(0xA6, 0xAE, 0xBC),
                            new Point(Width - Ui.S(24) - ps.Width, y + (r.H - ps.Height) / 2 + Ui.S(1)));
                    }
                }
            }

            // 底部渐隐，避免半行文字被硬切
            if (contentH > Height)
            {
                int fadeH = Ui.S(26);
                Rectangle fr = new Rectangle(0, Height - fadeH, Width, fadeH);
                using (LinearGradientBrush lb = new LinearGradientBrush(fr,
                    Color.FromArgb(0, 255, 255, 255), Color.White, LinearGradientMode.Vertical))
                    g.FillRectangle(lb, fr);
            }

            if (contentH > Height)
            {
                int th = ThumbH();
                int maxScroll = contentH - Height;
                int ty = (int)((double)scroll / Math.Max(1, maxScroll) * (Height - th));
                Rectangle track = ScrollbarRect();
                Ui.FillRound(g, new Rectangle(track.X, 0, track.Width, Height), Ui.S(3), Color.FromArgb(0xF1, 0xF3, 0xF8));
                Ui.FillRound(g, new Rectangle(track.X, ty, track.Width, th), Ui.S(3), Color.FromArgb(0xC7, 0xD0, 0xDF));
            }
        }
    }

    // ================= 控制台 =================
    public class LogLine
    {
        public string Time;
        public string Text;
        public Color Color;
        public LogLine(string t, string s, Color c) { Time = t; Text = s; Color = c; }
    }

    public class ConsoleBox : Control
    {
        public List<LogLine> Lines = new List<LogLine>();
        int scroll;

        public ConsoleBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Ui.ConsoleBg;
        }

        public void Clear() { Lines.Clear(); scroll = 0; Invalidate(); }

        public void Add(string text, Color color)
        {
            Lines.Add(new LogLine(DateTime.Now.ToString("HH:mm:ss"), text, color));
            if (Lines.Count > 1200) Lines.RemoveRange(0, 300);
            scroll = int.MaxValue;   // 自动贴底
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            int lineH = Ui.S(21);
            int max = Math.Max(0, Lines.Count * lineH - Height + Ui.S(16));
            scroll -= e.Delta / 120 * Ui.S(48);
            if (scroll < 0) scroll = 0;
            if (scroll > max) scroll = max;
            Invalidate();
            base.OnMouseWheel(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Ui.FillRound(g, r, Ui.S(10), Ui.ConsoleBg);
            g.SetClip(Ui.Round(new Rectangle(0, 0, Width, Height), Ui.S(10)));

            int lineH = Ui.S(21);
            int total = Lines.Count * lineH;
            int max = Math.Max(0, total - Height + Ui.S(16));
            if (scroll > max) scroll = max;
            if (scroll < 0) scroll = 0;

            if (Lines.Count == 0)
            {
                Ui.Text(g, "等待开始采集…", Ui.Mono, Color.FromArgb(0x44, 0x4E, 0x5C), new Point(Ui.S(14), Ui.S(10)));
                g.ResetClip();
                return;
            }

            int startY = Ui.S(10) - scroll;
            for (int i = 0; i < Lines.Count; i++)
            {
                int y = startY + i * lineH;
                if (y + lineH < 0 || y > Height) continue;
                LogLine l = Lines[i];
                Ui.Text(g, l.Time, Ui.Mono, Color.FromArgb(0x4B, 0x55, 0x63), new Point(Ui.S(14), y + Ui.S(2)));
                Ui.Text(g, l.Text, Ui.Mono, l.Color, new Point(Ui.S(74), y + Ui.S(2)));
            }
            g.ResetClip();
        }
    }

    // ================= 数据模型 =================
    public enum ItemKind { Text, Csv, Copy, FileCopy, EventLogExport }

    public class Item
    {
        public string Name;
        public string Cmd;
        public string Src;              // FileCopy 时的源路径（含环境变量）
        public string Preview;
        public ItemKind Kind = ItemKind.Text;
        public bool Selected = true;
        public int TimeoutMs = 90000;   // 单条命令最长等待

        public Item(string name, string cmd)
        {
            Name = name; Cmd = cmd; Preview = Shorten(cmd);
        }

        public Item(string name, string cmd, ItemKind kind)
        {
            Name = name; Cmd = cmd; Kind = kind; Preview = Shorten(cmd);
        }

        public Item(string name, string cmd, ItemKind kind, int timeoutMs)
        {
            Name = name; Cmd = cmd; Kind = kind; TimeoutMs = timeoutMs; Preview = Shorten(cmd);
        }

        static string Shorten(string s)
        {
            s = s.Replace("\r", " ").Replace("\n", " ");
            if (s.Length > 90) return s.Substring(0, 90) + "…";
            return s;
        }
    }

    public class Group
    {
        public string Title;
        public List<Item> Items = new List<Item>();
        public bool Selected = true;
        public Group(string t) { Title = t; }
        public Group Add(string name, string cmd) { Items.Add(new Item(name, cmd)); return this; }
        // 默认不勾选（按需项）
        public Group AddOpt(string name, string cmd)
        {
            Item it = new Item(name, cmd);
            it.Selected = false;
            Items.Add(it);
            return this;
        }

        public Group AddOpt(string name, string cmd, ItemKind k, int timeoutMs)
        {
            Item it = new Item(name, cmd, k, timeoutMs);
            it.Selected = false;
            Items.Add(it);
            return this;
        }
        public Group Add(string name, string cmd, ItemKind k) { Items.Add(new Item(name, cmd, k)); return this; }
        public Group Add(string name, string cmd, ItemKind k, int timeoutMs) { Items.Add(new Item(name, cmd, k, timeoutMs)); return this; }

        // 直接复制单个文件（不走 cmd / xcopy，避免交互式提问）
        public Group AddFileCopy(string name, string src)
        {
            Item it = new Item(name, "复制文件 " + src, ItemKind.FileCopy);
            it.Src = src;
            Items.Add(it);
            return this;
        }
    }
}
