using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace HostLens
{
    public class ItemResult
    {
        public int Index;
        public string Name;
        public string Cmd;
        public bool Ok;          // 是否取到了内容
        public bool Warn;        // 取到了内容但命令返回非零
        public string Note;      // 成功说明 或 失败原因
    }

    // 采集结束后的结果窗口：把"没采到的项"直接摆给用户看
    public class ResultForm : Form
    {
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        int total, ok, fail, warn;
        double secs;
        string dir, reportPath;
        List<ItemResult> bad;
        bool cancelled;

        WinBtn btnClose;
        FlatButton btnCopy, btnDir, btnReport, btnOk;
        FailList list;

        public ResultForm(int total, int ok, int fail, double secs, string dir, string reportPath,
                          List<ItemResult> bad, bool cancelled, int warn)
        {
            this.total = total; this.ok = ok; this.fail = fail; this.secs = secs;
            this.dir = dir; this.reportPath = reportPath; this.bad = bad; this.cancelled = cancelled;
            this.warn = warn;

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.White;
            DoubleBuffered = true;
            AutoScaleMode = AutoScaleMode.None;
            ShowInTaskbar = false;
            KeyPreview = true;
            ClientSize = new Size(Ui.S(680), Ui.S(560));

            btnClose = new WinBtn(2);
            btnClose.Click += delegate { Close(); };
            Controls.Add(btnClose);

            list = new FailList();
            list.Items = bad;
            Controls.Add(list);

            btnCopy = new FlatButton(); btnCopy.Text = "复制清单"; btnCopy.Style = BtnStyle.Ghost; btnCopy.Font = Ui.Small;
            btnCopy.Click += delegate { CopyList(); };
            Controls.Add(btnCopy);

            btnDir = new FlatButton(); btnDir.Text = "打开输出目录"; btnDir.Style = BtnStyle.Soft; btnDir.Font = Ui.Small;
            btnDir.Click += delegate { OpenDir(); };
            Controls.Add(btnDir);

            btnReport = new FlatButton(); btnReport.Text = "查看报告"; btnReport.Style = BtnStyle.Ghost; btnReport.Font = Ui.Small;
            btnReport.Click += delegate { OpenReport(); };
            Controls.Add(btnReport);

            btnOk = new FlatButton(); btnOk.Text = "完成"; btnOk.Style = BtnStyle.Accent;
            btnOk.Click += delegate { Close(); };
            Controls.Add(btnOk);

            LayoutAll();
            Region = new Region(Ui.Round(new Rectangle(0, 0, Width, Height), Ui.S(12)));
        }

        void LayoutAll()
        {
            int pad = Ui.S(26);
            btnClose.SetBounds(Width - Ui.S(46), 0, Ui.S(46), Ui.S(46));

            int listTop = Ui.S(196);
            int listH = ClientSize.Height - listTop - Ui.S(78);
            list.SetBounds(pad, listTop, ClientSize.Width - pad * 2, listH);

            int by = ClientSize.Height - Ui.S(58);
            btnOk.SetBounds(ClientSize.Width - pad - Ui.S(96), by, Ui.S(96), Ui.S(36));
            btnReport.SetBounds(ClientSize.Width - pad - Ui.S(96) - Ui.S(8) - Ui.S(92), by, Ui.S(92), Ui.S(36));
            btnDir.SetBounds(pad, by, Ui.S(120), Ui.S(36));
            btnCopy.SetBounds(pad + Ui.S(128), by, Ui.S(100), Ui.S(36));
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x20000;
                return cp;
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && e.Y < Ui.S(52))
            {
                ReleaseCapture();
                SendMessage(Handle, 0xA1, 0x2, 0);
            }
            base.OnMouseDown(e);
        }

        void CopyList()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("HostLens Collector —— 未采集/异常项目");
            sb.AppendLine("输出目录：" + dir);
            sb.AppendLine();
            if (bad.Count == 0) sb.AppendLine("无异常，全部采集完成。");
            else
            {
                for (int i = 0; i < bad.Count; i++)
                    sb.AppendLine((i + 1) + ". " + bad[i].Name + " —— " + bad[i].Note);
            }
            try { Clipboard.SetText(sb.ToString()); btnCopy.Text = "已复制"; }
            catch { }
        }

        void OpenDir()
        {
            try { Process.Start("explorer.exe", "\"" + dir + "\""); } catch { }
        }

        void OpenReport()
        {
            try
            {
                if (File.Exists(reportPath)) Process.Start("notepad.exe", "\"" + reportPath + "\"");
                else OpenDir();
            }
            catch { }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush b = new SolidBrush(Color.White)) g.FillRectangle(b, ClientRectangle);

            // 顶部
            Ui.Text(g, cancelled ? "采集已中止" : (fail > 0 ? "采集完成，部分项目未取到" : "采集完成"),
                Ui.Title, Ui.TextDark, new Point(Ui.S(26), Ui.S(16)));
            Ui.Text(g, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  ·  用时 " + Math.Round(secs, 1) + " 秒" +
                (warn > 0 ? "  ·  另有 " + warn + " 项命令返回非零但已保存输出" : ""),
                Ui.Small, Ui.TextLight, new Point(Ui.S(27), Ui.S(38)));
            using (Pen p = new Pen(Ui.Line)) g.DrawLine(p, 0, Ui.S(62), Width, Ui.S(62));

            // 三个统计块
            DrawStat(g, Ui.S(26), Ui.S(78), "取到内容", ok.ToString(), Ui.Green);
            DrawStat(g, Ui.S(26) + Ui.S(158), Ui.S(78), "未取到", fail.ToString(), fail > 0 ? Ui.Red : Ui.TextLight);
            DrawStat(g, Ui.S(26) + Ui.S(316), Ui.S(78), "总计", total.ToString(), Ui.TextDark);

            // 列表标题
            string head = bad.Count > 0 ? ("未取到内容的项目（" + bad.Count + "）") : "全部项目均已采集";
            Ui.Text(g, head, Ui.H1, Ui.TextDark, new Point(Ui.S(26), Ui.S(166)));
            string hint = bad.Count > 0 ? "原因已列出，可复制清单或查看报告" : "";
            if (hint != "")
            {
                Size hs = Ui.TextSize(hint, Ui.Small);
                Ui.Text(g, hint, Ui.Small, Ui.TextLight, new Point(Width - Ui.S(26) - hs.Width, Ui.S(169)));
            }

            if (bad.Count == 0)
            {
                int cy = Ui.S(300);
                using (SolidBrush b = new SolidBrush(Color.FromArgb(0xE8, 0xF7, 0xEE)))
                    g.FillEllipse(b, Width / 2 - Ui.S(30), cy - Ui.S(70), Ui.S(60), Ui.S(60));
                using (Pen pen = new Pen(Ui.Green, Math.Max(2f, 3f * Ui.K)))
                {
                    pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                    Point a = new Point(Width / 2 - Ui.S(14), cy - Ui.S(38));
                    Point b2 = new Point(Width / 2 - Ui.S(4), cy - Ui.S(28));
                    Point c = new Point(Width / 2 + Ui.S(15), cy - Ui.S(48));
                    g.DrawLines(pen, new Point[] { a, b2, c });
                }
                string t = cancelled ? "已按你的操作停止" : "共 " + total + " 项全部采集成功";
                Size ts = Ui.TextSize(t, Ui.Body);
                Ui.Text(g, t, Ui.Body, Ui.TextMid, new Point((Width - ts.Width) / 2, cy + Ui.S(4)));
            }
        }

        void DrawStat(Graphics g, int x, int y, string label, string value, Color color)
        {
            int w = Ui.S(146), h = Ui.S(72);
            Rectangle r = new Rectangle(x, y, w, h);
            Ui.FillRound(g, r, Ui.S(10), Color.FromArgb(0xF7, 0xF8, 0xFB));
            Ui.StrokeRound(g, r, Ui.S(10), Ui.Line, 1f);
            Ui.Text(g, label, Ui.Small, Ui.TextLight, new Point(x + Ui.S(16), y + Ui.S(12)));
            Ui.Text(g, value, Ui.H1, color, new Point(x + Ui.S(16), y + Ui.S(32)));
        }
    }

    // 失败项列表（自绘，带滚动）
    public class FailList : Control
    {
        public List<ItemResult> Items = new List<ItemResult>();
        int scroll;
        int hover = -1;

        public FailList()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.White;
        }

        int RowH { get { return Ui.S(56); } }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            int max = Math.Max(0, Items.Count * RowH - Height);
            scroll -= e.Delta / 120 * Ui.S(56);
            if (scroll < 0) scroll = 0;
            if (scroll > max) scroll = max;
            Invalidate();
            base.OnMouseWheel(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int idx = (e.Y + scroll) / RowH;
            if (idx != hover) { hover = idx; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = -1; Invalidate(); base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            if (Items.Count == 0) return;

            for (int i = 0; i < Items.Count; i++)
            {
                int y = i * RowH - scroll;
                if (y + RowH < 0 || y > Height) continue;
                Rectangle r = new Rectangle(0, y + Ui.S(2), Width - Ui.S(2), RowH - Ui.S(6));
                if (i == hover) Ui.FillRound(g, r, Ui.S(8), Color.FromArgb(0xFA, 0xF2, 0xF2));

                ItemResult it = Items[i];
                // 序号
                using (SolidBrush b = new SolidBrush(Color.FromArgb(0xFD, 0xEC, 0xEC)))
                    g.FillEllipse(b, Ui.S(12), y + Ui.S(14), Ui.S(22), Ui.S(22));
                string num = it.Index.ToString();
                Size ns = Ui.TextSize(num, Ui.Small);
                Ui.Text(g, num, Ui.Small, Ui.Red, new Point(Ui.S(23) - ns.Width / 2, y + Ui.S(17)));

                Ui.Text(g, it.Name, Ui.Bold, Ui.TextDark, new Point(Ui.S(46), y + Ui.S(10)));
                string reason = it.Note;
                if (reason.Length > 96) reason = reason.Substring(0, 96) + "…";
                Ui.Text(g, reason, Ui.Small, Color.FromArgb(0xB4, 0x53, 0x09), new Point(Ui.S(46), y + Ui.S(31)));

                using (Pen p = new Pen(Color.FromArgb(0xF2, 0xF4, 0xF8)))
                    g.DrawLine(p, Ui.S(12), y + RowH - Ui.S(4), Width - Ui.S(12), y + RowH - Ui.S(4));
            }

            if (Items.Count * RowH > Height)
            {
                int fadeH = Ui.S(24);
                Rectangle fr = new Rectangle(0, Height - fadeH, Width, fadeH);
                using (LinearGradientBrush lb = new LinearGradientBrush(fr,
                    Color.FromArgb(0, 255, 255, 255), Color.White, LinearGradientMode.Vertical))
                    g.FillRectangle(lb, fr);
            }

            if (Items.Count * RowH > Height)
            {
                int th = Math.Max(Ui.S(30), (int)((double)Height * Height / (Items.Count * RowH)));
                int max = Items.Count * RowH - Height;
                int ty = (int)((double)scroll / Math.Max(1, max) * (Height - th));
                Ui.FillRound(g, new Rectangle(Width - Ui.S(6), 0, Ui.S(4), Height), Ui.S(2), Color.FromArgb(0xF1, 0xF3, 0xF8));
                Ui.FillRound(g, new Rectangle(Width - Ui.S(6), ty, Ui.S(4), th), Ui.S(2), Color.FromArgb(0xC7, 0xD0, 0xDF));
            }
        }
    }
}
