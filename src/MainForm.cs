using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace HostLens
{
    // 小复选框行（"采集完成后打开目录"）
    public class CheckLine : Control
    {
        public bool Checked = true;
        bool hover;

        public CheckLine()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            BackColor = Color.White;
            Font = Ui.Small;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { Checked = !Checked; Invalidate(); base.OnMouseDown(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            int bs = Ui.S(14);
            Rectangle box = new Rectangle(0, (Height - bs) / 2, bs, bs);
            if (Checked)
            {
                Ui.FillRound(g, box, Ui.S(4), Ui.Accent);
                using (Pen pen = new Pen(Color.White, Math.Max(1.2f, 1.5f * Ui.K)))
                {
                    pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                    g.DrawLines(pen, new Point[] {
                        new Point(box.X + (int)(bs * 0.24), box.Y + (int)(bs * 0.52)),
                        new Point(box.X + (int)(bs * 0.43), box.Y + (int)(bs * 0.71)),
                        new Point(box.X + (int)(bs * 0.76), box.Y + (int)(bs * 0.30)) });
                }
            }
            else
            {
                Ui.FillRound(g, box, Ui.S(4), Color.White);
                Ui.StrokeRound(g, box, Ui.S(4), Color.FromArgb(0xCB, 0xD3, 0xE0), 1.2f);
            }
            Size ts = Ui.TextSize(Text, Font);
            Ui.Text(g, Text, Font, hover ? Ui.TextDark : Ui.TextMid,
                new Point(box.Right + Ui.S(8), (Height - ts.Height) / 2));
        }
    }

    public class MainForm : Form
    {
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        const int WM_NCHITTEST = 0x84;

        Panel titleBar;
        WinBtn btnMin, btnMax, btnClose;

        Card cardList, cardOut, cardProg, cardLog;
        CheckList list;
        FlatButton btnAll, btnNone, btnBrowse, btnOpen, btnStart, btnStop, btnClear, btnAdmin;
        ThinProgress prog;
        Label lblCount, lblStatus;
        TextField txtDir;
        CheckLine chkOpen;
        ConsoleBox log;
        bool isAdmin;
        ToolTip tip;
        Item tipItem;

        List<Group> groups;
        List<Item> running = null;
        Thread worker;
        volatile bool cancel;
        DateTime startedAt;
        int okCount, failCount, warnCount;
        int curIdx, curTotal;
        string curName = "";
        DateTime itemStart;
        System.Windows.Forms.Timer uiTimer;

        public MainForm()
        {
            Text = "HostLens Collector";
            try { Icon ic = Icon.ExtractAssociatedIcon(Application.ExecutablePath); if (ic != null) Icon = ic; }
            catch { }
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ui.Bg;
            DoubleBuffered = true;
            AutoScaleMode = AutoScaleMode.None;
            KeyPreview = true;
            MinimumSize = new Size(Ui.S(1060), Ui.S(680));

            groups = Catalog.Build();
            BuildUi();
            ApplyBounds();
            Log("HostLens Collector已就绪，共 " + Catalog.Count(groups) + " 个采集项。", Color.FromArgb(0x58, 0xA6, 0xFF));
            Log("所有采集均在本机执行，结果只写入你指定的目录，不联网、不上传。", Color.FromArgb(0x8B, 0x94, 0x9E));
        }

        bool IsAdmin()
        {
            try
            {
                WindowsIdentity id = WindowsIdentity.GetCurrent();
                return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch { return false; }
        }


        // ---------------- 构建界面 ----------------
        void BuildUi()
        {
            titleBar = new Panel();
            titleBar.BackColor = Color.White;
            titleBar.Paint += TitleBarPaint;
            titleBar.MouseDown += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) Drag(); };
            Controls.Add(titleBar);

            btnMin = new WinBtn(0); btnMin.Click += delegate { WindowState = FormWindowState.Minimized; };
            btnMax = new WinBtn(1); btnMax.Click += delegate { WindowState = (WindowState == FormWindowState.Maximized) ? FormWindowState.Normal : FormWindowState.Maximized; };
            btnClose = new WinBtn(2); btnClose.Click += delegate { Close(); };
            titleBar.Controls.Add(btnMin); titleBar.Controls.Add(btnMax); titleBar.Controls.Add(btnClose);

            // ---- 采集项卡片 ----
            cardList = new Card();
            cardList.Caption = "采集项";
            Controls.Add(cardList);

            lblCount = new Label();
            lblCount.BackColor = Color.White;
            lblCount.ForeColor = Ui.TextLight;
            lblCount.Font = Ui.Small;
            lblCount.AutoSize = false;
            lblCount.TextAlign = ContentAlignment.MiddleLeft;
            cardList.Controls.Add(lblCount);

            btnAll = new FlatButton(); btnAll.Text = "全选"; btnAll.Style = BtnStyle.Soft; btnAll.Font = Ui.Small;
            btnAll.Click += delegate { list.SelectAll(true); RefreshCount(); };
            cardList.Controls.Add(btnAll);

            btnNone = new FlatButton(); btnNone.Text = "全不选"; btnNone.Style = BtnStyle.Ghost; btnNone.Font = Ui.Small;
            btnNone.Click += delegate { list.SelectAll(false); RefreshCount(); };
            cardList.Controls.Add(btnNone);

            list = new CheckList();
            list.SetGroups(groups);
            list.SelectionChanged += delegate { RefreshCount(); };
            cardList.Controls.Add(list);

            tip = new ToolTip();
            tip.InitialDelay = 420;
            tip.ReshowDelay = 80;
            tip.AutoPopDelay = 15000;
            list.MouseMove += delegate(object s, MouseEventArgs e)
            {
                Item it = list.HoverItem;
                if (it != null && it != tipItem)
                {
                    tipItem = it;
                    tip.Show("执行命令：\r\n" + it.Cmd, list, e.X + 18, e.Y + 20, 15000);
                }
                else if (it == null && tipItem != null)
                {
                    tipItem = null; tip.Hide(list);
                }
            };

            // ---- 输出设置 ----
            cardOut = new Card();
            cardOut.Caption = "输出设置";
            Controls.Add(cardOut);

            txtDir = new TextField();
            cardOut.Controls.Add(txtDir);

            btnBrowse = new FlatButton(); btnBrowse.Text = "浏览"; btnBrowse.Style = BtnStyle.Ghost; btnBrowse.Font = Ui.Small;
            btnBrowse.Click += delegate { BrowseDir(); };
            cardOut.Controls.Add(btnBrowse);

            btnOpen = new FlatButton(); btnOpen.Text = "打开"; btnOpen.Style = BtnStyle.Ghost; btnOpen.Font = Ui.Small;
            btnOpen.Click += delegate { OpenDir(); };
            cardOut.Controls.Add(btnOpen);

            chkOpen = new CheckLine(); chkOpen.Text = "采集完成后自动打开输出目录"; chkOpen.Checked = true;
            cardOut.Controls.Add(chkOpen);

            // ---- 开始/停止 ----
            btnStart = new FlatButton(); btnStart.Text = "开始采集"; btnStart.Style = BtnStyle.Accent;
            btnStart.Font = new Font(Ui.Body.FontFamily, 11f, FontStyle.Bold);
            btnStart.Click += delegate { StartCollect(); };
            Controls.Add(btnStart);

            btnStop = new FlatButton(); btnStop.Text = "停止"; btnStop.Style = BtnStyle.Ghost; btnStop.Enabled = false;
            btnStop.Click += delegate { StopCollect(); };
            Controls.Add(btnStop);

            // ---- 进度 ----
            cardProg = new Card();
            cardProg.Caption = "采集进度";
            Controls.Add(cardProg);

            prog = new ThinProgress();
            cardProg.Controls.Add(prog);

            lblStatus = new Label();
            lblStatus.BackColor = Color.White;
            lblStatus.ForeColor = Ui.TextMid;
            lblStatus.Font = Ui.Small;
            lblStatus.AutoSize = false;
            lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            lblStatus.Text = "就绪";
            cardProg.Controls.Add(lblStatus);

            // ---- 日志 ----
            cardLog = new Card();
            cardLog.Caption = "运行日志";
            Controls.Add(cardLog);

            btnClear = new FlatButton(); btnClear.Text = "清空"; btnClear.Style = BtnStyle.Ghost; btnClear.Font = Ui.Small;
            btnClear.Click += delegate { log.Clear(); };
            cardLog.Controls.Add(btnClear);

            log = new ConsoleBox();
            cardLog.Controls.Add(log);

            // ---- 底部管理员提示 ----
            btnAdmin = new FlatButton(); btnAdmin.Text = "以管理员身份重启"; btnAdmin.Style = BtnStyle.Soft; btnAdmin.Font = Ui.Small;
            btnAdmin.Click += delegate { RelaunchAdmin(); };
            Controls.Add(btnAdmin);

            isAdmin = IsAdmin();
            btnAdmin.Visible = !isAdmin;

            string baseDir = PathUtil.DownloadsDir();
            txtDir.Box.Text = Path.Combine(baseDir, "HostLens_取证_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));

            RefreshCount();
            UpdateSizeText();

            uiTimer = new System.Windows.Forms.Timer();
            uiTimer.Interval = 1000;
            uiTimer.Tick += delegate { OnTick(); };
        }

        void RefreshCount()
        {
            int sel = 0, total = 0;
            foreach (Group g in groups)
                foreach (Item it in g.Items) { total++; if (it.Selected) sel++; }
            lblCount.Text = "已选 " + sel + " / " + total;
            lblCount.ForeColor = sel == 0 ? Ui.Red : Ui.TextLight;
            btnStart.Enabled = (running == null) && sel > 0;
            btnStart.Text = sel == 0 ? "请选择采集项" : "开始采集";
        }

        void UpdateSizeText()
        {
            cardProg.Hint = (running == null ? "0" : "…") + " / " + Catalog.Count(groups);
        }

        // ---------------- 布局 ----------------
        void ApplyBounds()
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int w = Math.Min(Ui.S(1180), wa.Width - Ui.S(48));
            int h = Math.Min(Ui.S(760), wa.Height - Ui.S(48));
            ClientSize = new Size(w, h);
            LayoutAll();
            Region = new Region(Ui.Round(new Rectangle(0, 0, Width, Height), Ui.S(12)));
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (titleBar != null) LayoutAll();
        }

        void LayoutAll()
        {
            int pad = Ui.S(22);
            int barH = Ui.S(58);
            int footH = Ui.S(42);
            int leftW = Ui.S(472);
            int gap = Ui.S(16);

            titleBar.SetBounds(0, 0, ClientSize.Width, barH);
            int bw = Ui.S(46);
            btnClose.SetBounds(titleBar.Width - bw, 0, bw, barH);
            btnMax.SetBounds(titleBar.Width - bw * 2, 0, bw, barH);
            btnMin.SetBounds(titleBar.Width - bw * 3, 0, bw, barH);

            int contentTop = barH + Ui.S(14);
            int contentH = ClientSize.Height - contentTop - footH;
            int rightX = pad + leftW + gap;
            int rightW = ClientSize.Width - rightX - pad;

            cardList.SetBounds(pad, contentTop, leftW, contentH);
            lblCount.SetBounds(Ui.S(96), Ui.S(12), Ui.S(150), Ui.S(26));
            btnAll.SetBounds(cardList.Width - Ui.S(158), Ui.S(10), Ui.S(66), Ui.S(28));
            btnNone.SetBounds(cardList.Width - Ui.S(86), Ui.S(10), Ui.S(70), Ui.S(28));
            list.SetBounds(Ui.S(6), Ui.S(46), cardList.Width - Ui.S(12), cardList.Height - Ui.S(52));

            int hOut = Ui.S(120);
            cardOut.SetBounds(rightX, contentTop, rightW, hOut);
            int fieldW = cardOut.Width - Ui.S(18) * 2 - Ui.S(72) * 2 - Ui.S(8);
            txtDir.SetBounds(Ui.S(18), Ui.S(44), fieldW, Ui.S(36));
            btnBrowse.SetBounds(Ui.S(18) + fieldW + Ui.S(8), Ui.S(44), Ui.S(64), Ui.S(36));
            btnOpen.SetBounds(Ui.S(18) + fieldW + Ui.S(8) + Ui.S(70), Ui.S(44), Ui.S(64), Ui.S(36));
            chkOpen.SetBounds(Ui.S(18), Ui.S(84), Ui.S(300), Ui.S(22));

            int btnY = cardOut.Bottom + Ui.S(14);
            btnStart.SetBounds(rightX, btnY, Ui.S(236), Ui.S(52));
            btnStop.SetBounds(rightX + Ui.S(248), btnY, Ui.S(104), Ui.S(52));

            int progY = btnY + Ui.S(52) + Ui.S(14);
            cardProg.SetBounds(rightX, progY, rightW, Ui.S(104));
            prog.SetBounds(Ui.S(18), Ui.S(44), cardProg.Width - Ui.S(36), Ui.S(14));
            lblStatus.SetBounds(Ui.S(18), Ui.S(66), cardProg.Width - Ui.S(36), Ui.S(24));

            int logY = progY + Ui.S(104) + Ui.S(14);
            int logH = Math.Max(Ui.S(110), ClientSize.Height - logY - footH - Ui.S(8));
            cardLog.SetBounds(rightX, logY, rightW, logH);
            btnClear.SetBounds(cardLog.Width - Ui.S(78), Ui.S(9), Ui.S(60), Ui.S(28));
            log.SetBounds(Ui.S(12), Ui.S(44), cardLog.Width - Ui.S(24), cardLog.Height - Ui.S(56));

            int adminTextW = Ui.TextSize(isAdmin ? "管理员权限：已获取" : "管理员权限：未获取（部分项可能失败）", Ui.Small).Width;
            btnAdmin.SetBounds(pad + Ui.S(38) + adminTextW + Ui.S(18), ClientSize.Height - footH + Ui.S(7), Ui.S(150), Ui.S(28));        }

        // ---------------- 绘制 ----------------
        void TitleBarPaint(object s, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush b = new SolidBrush(Color.White)) g.FillRectangle(b, titleBar.ClientRectangle);
            using (Pen p = new Pen(Ui.Line)) g.DrawLine(p, 0, titleBar.Height - 1, titleBar.Width, titleBar.Height - 1);

            // 品牌标记
            Rectangle mark = new Rectangle(Ui.S(20), Ui.S(15), Ui.S(28), Ui.S(28));
            using (LinearGradientBrush lb = new LinearGradientBrush(mark, Color.FromArgb(0x3B, 0x82, 0xF6), Color.FromArgb(0x1D, 0x4E, 0xD8), 45f))
            using (GraphicsPath gp = Ui.Round(mark, Ui.S(8)))
                g.FillPath(lb, gp);
            Size ms = Ui.TextSize("HL", Ui.Bold);
            Ui.Text(g, "HL", Ui.Bold, Color.White, new Point(mark.X + (mark.Width - ms.Width) / 2, mark.Y + (mark.Height - ms.Height) / 2 - Ui.S(1)));

            Ui.Text(g, "HostLens Collector", Ui.Title, Ui.TextDark, new Point(Ui.S(58), Ui.S(11)));
            Ui.Text(g, "本地离线证据采集 · v2.4", Ui.Small, Ui.TextLight, new Point(Ui.S(59), Ui.S(34)));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            using (SolidBrush b = new SolidBrush(Ui.Bg)) g.FillRectangle(b, ClientRectangle);

            // 顶部细渐变线
            Rectangle top = new Rectangle(0, 0, Width, Ui.S(2));
            using (LinearGradientBrush lb = new LinearGradientBrush(new Rectangle(0, 0, Math.Max(2, Width), Ui.S(2)),
                Ui.Accent, Color.FromArgb(0x60, 0xA5, 0xFA), LinearGradientMode.Horizontal))
                g.FillRectangle(lb, top);

            // 底栏
            int footH = Ui.S(42);
            Rectangle foot = new Rectangle(0, Height - footH, Width, footH);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(0xFA, 0xFB, 0xFD))) g.FillRectangle(b, foot);
            using (Pen p = new Pen(Ui.Line)) g.DrawLine(p, 0, foot.Y, Width, foot.Y);

            string right = "成果目录：" + ShortDir(txtDir == null ? "" : txtDir.Box.Text);
            Size rs = Ui.TextSize(right, Ui.Small);
            Ui.Text(g, right, Ui.Small, Ui.TextLight, new Point(Width - Ui.S(24) - rs.Width, foot.Y + Ui.S(13)));

            // 管理员状态：圆点 + 文字
            Color dot = isAdmin ? Ui.Green : Ui.Amber;
            using (SolidBrush b = new SolidBrush(dot))
                g.FillEllipse(b, Ui.S(24), foot.Y + Ui.S(16), Ui.S(7), Ui.S(7));
            Ui.Text(g, isAdmin ? "管理员权限：已获取" : "管理员权限：未获取（部分项可能失败）", Ui.Small, dot,
                new Point(Ui.S(38), foot.Y + Ui.S(12)));
        }

        string ShortDir(string s)
        {
            if (s.Length <= 60) return s;
            return s.Substring(0, 20) + " … " + s.Substring(s.Length - 34);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_NCHITTEST && WindowState == FormWindowState.Normal)
            {
                base.WndProc(ref m);
                Point p = PointToClient(new Point((short)((long)m.LParam & 0xFFFF), (short)(((long)m.LParam >> 16) & 0xFFFF)));
                int edge = Ui.S(6);
                bool l = p.X <= edge, r = p.X >= ClientSize.Width - edge;
                bool t = p.Y <= edge, b = p.Y >= ClientSize.Height - edge;
                if (l && t) { m.Result = (IntPtr)13; return; }
                if (r && t) { m.Result = (IntPtr)14; return; }
                if (l && b) { m.Result = (IntPtr)16; return; }
                if (r && b) { m.Result = (IntPtr)17; return; }
                if (l) { m.Result = (IntPtr)10; return; }
                if (r) { m.Result = (IntPtr)11; return; }
                if (t) { m.Result = (IntPtr)12; return; }
                if (b) { m.Result = (IntPtr)15; return; }
                return;
            }
            base.WndProc(ref m);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x20000;   // CS_DROPSHADOW
                return cp;
            }
        }

        void Drag()
        {
            ReleaseCapture();
            SendMessage(Handle, 0xA1, 0x2, 0);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.A) { list.SelectAll(true); RefreshCount(); }
            if (e.KeyCode == Keys.Escape && running != null) StopCollect();
            base.OnKeyDown(e);
        }

        // ---------------- 目录 ----------------
        void BrowseDir()
        {
            using (FolderBrowserDialog fb = new FolderBrowserDialog())
            {
                fb.Description = "选择证据输出目录";
                fb.ShowNewFolderButton = true;
                if (fb.ShowDialog(this) == DialogResult.OK) txtDir.Box.Text = fb.SelectedPath;
            }
        }

        void OpenDir()
        {
            string d = txtDir.Box.Text.Trim();
            if (d == "") { MessageBox.Show(this, "还没有设置输出目录。", Text); return; }

            string err;
            if (!PathUtil.TryPrepareDir(d, out err))
            {
                MessageBox.Show(this,
                    "权限不足，无法访问该目录。\r\n\r\n路径：" + d + "\r\n原因：" + err +
                    "\r\n\r\n请以管理员身份重新运行本程序后再试。",
                    "权限不足", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try { Process.Start("explorer.exe", "\"" + d + "\""); }
            catch (Exception ex) { MessageBox.Show(this, "无法打开目录：" + ex.Message, Text); }
        }

        void RelaunchAdmin()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(Application.ExecutablePath);
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                Process.Start(psi);
                Application.Exit();
            }
            catch { }
        }

        // ---------------- 采集 ----------------
        void StartCollect()
        {
            string dir = txtDir.Box.Text.Trim();
            if (dir == "") { MessageBox.Show(this, "请先选择输出目录。", Text); return; }
            List<Item> sel = new List<Item>();
            foreach (Group g in groups) foreach (Item it in g.Items) if (it.Selected) sel.Add(it);
            if (sel.Count == 0) { MessageBox.Show(this, "请至少勾选一个采集项。", Text); return; }

            string prepErr;
            if (!PathUtil.TryPrepareDir(dir, out prepErr))
            {
                MessageBox.Show(this,
                    "权限不足，无法创建输出目录。\r\n\r\n" +
                    "路径：" + dir + "\r\n" +
                    "原因：" + prepErr + "\r\n\r\n" +
                    "系统拒绝了对该路径的写入，常见于：\r\n" +
                    "· 当前账户没有这个位置的写权限\r\n" +
                    "· Windows 安全中心的「受控文件夹访问」拦截了写入\r\n" +
                    "  （下载、文档、桌面 都在保护范围内）\r\n" +
                    "· 磁盘只读，或被组策略限制\r\n\r\n" +
                    "请以管理员身份重新运行本程序后再采集：\r\n" +
                    "　右键程序 →「以管理员身份运行」，\r\n" +
                    "　或点界面左下角的「以管理员身份重启」。\r\n\r\n" +
                    "如果要换位置，可点「浏览」另选一个目录。",
                    "权限不足", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            running = sel; cancel = false; okCount = 0; failCount = 0; warnCount = 0;
            startedAt = DateTime.Now;
            btnStart.Enabled = false; btnStop.Enabled = true;
            btnAll.Enabled = false; btnNone.Enabled = false; list.Enabled = false;
            prog.Value = 0;
            SetStatus("正在准备…");

            log.Add("", Color.FromArgb(0x8B, 0x94, 0x9E));
            log.Add("开始采集（" + sel.Count + " 项）→ " + dir, Color.FromArgb(0x58, 0xA6, 0xFF));

            worker = new Thread(delegate() { RunAll(sel, dir); });
            worker.IsBackground = true;
            worker.Start();
            uiTimer.Start();
        }

        void StopCollect()
        {
            if (running == null) return;
            cancel = true;
            SetStatus("正在停止…");
            Runner.Kill();
        }

        // 每秒刷新状态，长时间项也能看出"还活着"
        void OnTick()
        {
            if (running == null) return;
            int secs = (int)(DateTime.Now - itemStart).TotalSeconds;
            if (secs < 3) return;
            lblStatus.Text = "正在采集 " + curIdx + " / " + curTotal + " · " + curName + "（已 " + secs + " 秒）";
        }

        void RunAll(List<Item> items, string dir)
        {
            int total = items.Count;
            List<ItemResult> results = new List<ItemResult>();

            for (int i = 0; i < total; i++)
            {
                if (cancel) break;
                Item it = items[i];
                int idx = i + 1;
                curIdx = idx; curTotal = total; curName = it.Name; itemStart = DateTime.Now;
                SetStatus("正在采集 " + idx + " / " + total + " · " + it.Name);
                SetProgress((double)i / total);
                Log("▸ [" + idx + "/" + total + "] " + it.Name + "   " + it.Preview, Color.FromArgb(0x8B, 0x94, 0x9E));

                ItemResult res = new ItemResult();
                res.Index = idx; res.Name = it.Name; res.Cmd = it.Cmd; res.Ok = true; res.Note = "";

                // 单文件复制：直接用 File.Copy，不经过 cmd，避免任何交互式提示
                if (it.Kind == ItemKind.FileCopy)
                {
                    string src = Environment.ExpandEnvironmentVariables(it.Src);
                    long bytes; string err;
                    bool copied = Runner.CopyFile(src, Path.Combine(dir, Runner.SafeFileName(it.Name) + ".txt"), out bytes, out err);
                    if (copied)
                    {
                        okCount++;
                        res.Note = "已复制 " + bytes + " 字节";
                        Log("  ✓ 已复制 · " + bytes + " 字节", Color.FromArgb(0x3F, 0xB9, 0x50));
                    }
                    else
                    {
                        failCount++;
                        res.Ok = false;
                        res.Note = err + "（" + src + "）";
                        Log("  ! " + res.Note, Color.FromArgb(0xD2, 0x99, 0x22));
                        try { Runner.AppendText(Path.Combine(dir, Runner.SafeFileName(it.Name) + ".txt"), "未取到源文件：" + src + "\r\n"); }
                        catch { }
                    }
                    results.Add(res);
                    SetProgress((double)(i + 1) / total);
                    continue;
                }

                // 事件日志全量导出：遍历所有通道，逐个 epl 成 evtx
                if (it.Kind == ItemKind.EventLogExport)
                {
                    int eok = 0, efail = 0;
                    string summary = EventLogExport.ExportAll(dir,
                        delegate { return cancel; },
                        delegate(string ch, int ci, int cn)
                        {
                            curName = "日志导出";
                            SetStatus("正在导出日志 " + ci + " / " + cn + " · " + ch);
                        },
                        out eok, out efail);

                    try { Runner.AppendText(Path.Combine(dir, Runner.SafeFileName(it.Name) + ".txt"), summary); }
                    catch { }

                    if (cancel)
                    {
                        failCount++;
                        res.Ok = false;
                        res.Note = "用户中止（已导出 " + eok + " 个通道）";
                        Log("  ! " + res.Note, Color.FromArgb(0xD2, 0x99, 0x22));
                    }
                    else if (efail > 0)
                    {
                        okCount++; warnCount++; res.Warn = true;
                        res.Note = "共 " + (eok + efail) + " 个通道，成功 " + eok + "，失败 " + efail;
                        Log("  ! " + res.Note + "（详见 事件日志全量导出.txt）", Color.FromArgb(0xD2, 0x99, 0x22));
                    }
                    else
                    {
                        okCount++;
                        res.Note = "已全量导出 " + eok + " 个通道";
                        Log("  ✓ " + res.Note, Color.FromArgb(0x3F, 0xB9, 0x50));
                    }
                    results.Add(res);
                    SetProgress((double)(i + 1) / total);
                    continue;
                }

                string cmd = it.Cmd.Replace("{DIR}", dir);
                string outp; int code;
                bool finished = Runner.RunCmd(cmd, out outp, out code, it.TimeoutMs);

                if (it.Kind == ItemKind.Csv)
                {
                    string csv = Path.Combine(dir, Runner.SafeFileName(it.Name));
                    if (File.Exists(csv)) { Runner.ConvertToUtf8(csv); res.Note = "完成（CSV " + new FileInfo(csv).Length + " 字节）"; }
                    else res.Note = "未生成 CSV 文件";
                }
                else
                {
                    try { Runner.AppendText(Path.Combine(dir, Runner.SafeFileName(it.Name) + ".txt"), outp); }
                    catch (Exception ex)
                    {
                        failCount++;
                        res.Ok = false;
                        res.Note = "写文件失败：" + ex.Message;
                        Log("  ! " + res.Note, Ui.Red);
                        results.Add(res);
                        continue;
                    }
                }

                bool hasContent = it.Kind == ItemKind.Csv
                    ? File.Exists(Path.Combine(dir, Runner.SafeFileName(it.Name)))
                    : outp.Trim().Length > 0;

                if (!finished)
                {
                    failCount++;
                    res.Ok = false;
                    res.Note = "超时（" + (it.TimeoutMs / 1000) + " 秒未返回，已强制结束）";
                    Log("  ✕ " + res.Note, Color.FromArgb(0xF8, 0x51, 0x49));
                }
                else if (code == 0)
                {
                    okCount++;
                    res.Note = it.Kind == ItemKind.Csv ? res.Note : (hasContent ? ("完成（" + outp.Length + " 字符）") : "完成（无输出）");
                    Log("  ✓ " + res.Note, Color.FromArgb(0x3F, 0xB9, 0x50));
                }
                else if (hasContent)
                {
                    // 有内容但命令报错：数据拿到了，只是命令返回非零，单独归类
                    okCount++;
                    warnCount++;
                    res.Warn = true;
                    string fl = FirstLine(outp);
                    res.Note = "返回码 " + code + "（内容已保存）" + (fl != "" ? "：" + fl : "");
                    Log("  ! " + res.Note, Color.FromArgb(0xD2, 0x99, 0x22));
                }
                else
                {
                    failCount++;
                    res.Ok = false;
                    string f2 = FirstLine(outp);
                    res.Note = "返回码 " + code + (f2 != "" ? "：" + f2 : "（无输出）");
                    Log("  ! " + res.Note, Color.FromArgb(0xD2, 0x99, 0x22));
                }

                results.Add(res);
                SetProgress((double)(i + 1) / total);
            }

            double secs = (DateTime.Now - startedAt).TotalSeconds;
            bool wasCancel = cancel;

            // 落一份采集报告：哪些项没取到、为什么
            string reportPath = Path.Combine(dir, "采集报告.txt");
            try { File.WriteAllText(reportPath, Report.Build(results, dir, secs, wasCancel, isAdmin), new UTF8Encoding(false)); }
            catch { }

            List<ItemResult> bad = results.FindAll(delegate(ItemResult x) { return !x.Ok; });

            UiCall(delegate
            {
                running = null;
                uiTimer.Stop();
                btnStop.Enabled = false; btnAll.Enabled = true; btnNone.Enabled = true; list.Enabled = true;
                RefreshCount();
                prog.Value = wasCancel ? prog.Value : 1.0;
                cardProg.Hint = okCount + " 有内容 · " + failCount + " 未取到";
                SetStatus((wasCancel ? "已停止" : "采集完成") + " · 取到内容 " + okCount + " 项，未取到 " + failCount + " 项 · 用时 " + Math.Round(secs, 1) + " 秒");
                log.Add((wasCancel ? "已停止。" : "全部完成。") + " 取到内容 " + okCount + " 项（其中 " + warnCount + " 项命令返回非零但已保存），未取到 " + failCount + " 项，用时 " + Math.Round(secs, 1) + " 秒。",
                    wasCancel ? Ui.Amber : Color.FromArgb(0x3F, 0xB9, 0x50));

                if (bad.Count > 0)
                {
                    log.Add("以下 " + bad.Count + " 项没有取到内容：", Color.FromArgb(0xF8, 0x51, 0x49));
                    foreach (ItemResult b in bad)
                        log.Add("   · " + b.Name + " —— " + b.Note, Color.FromArgb(0xD2, 0x99, 0x22));
                }
                log.Add("采集报告：" + reportPath, Color.FromArgb(0x58, 0xA6, 0xFF));

                using (ResultForm rf = new ResultForm(results.Count, okCount, failCount, secs, dir, reportPath, bad, wasCancel, warnCount))
                    rf.ShowDialog(this);

                if (!wasCancel && chkOpen.Checked)
                {
                    try { Process.Start("explorer.exe", "\"" + dir + "\""); } catch { }
                }
            });
        }

        static string FirstLine(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            string[] lines = s.Replace("\r", "").Split('\n');
            foreach (string l in lines)
            {
                string t = l.Trim();
                if (t.Length == 0) continue;
                if (t.Length > 70) t = t.Substring(0, 70) + "…";
                return t;
            }
            return "";
        }

        // ---------------- UI 线程辅助 ----------------
        void UiCall(MethodInvoker a)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try { BeginInvoke(a); } catch { }
        }

        void SetStatus(string s) { UiCall(delegate { lblStatus.Text = s; }); }

        void SetProgress(double v) { UiCall(delegate { prog.Value = v; }); }

        void Log(string s, Color c) { UiCall(delegate { log.Add(s, c); }); }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (running != null)
            {
                if (MessageBox.Show(this, "采集正在进行，确定要退出吗？", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                {
                    e.Cancel = true;
                    return;
                }
                cancel = true;
                Runner.Kill();
            }
            base.OnFormClosing(e);
        }
    }

    static class Program
    {
        [STAThread]
        static void Main()
        {
            try
            {
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) Ui.K = Math.Max(1f, g.DpiX / 96f);
            }
            catch { Ui.K = 1f; }

            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.ThreadException += delegate(object s, System.Threading.ThreadExceptionEventArgs e) { Crash(e.Exception); };
                Application.Run(new MainForm());
            }
            catch (Exception ex) { Crash(ex); }
        }

        static void Crash(Exception ex)
        {
            string log = Path.Combine(Path.GetTempPath(), "HostLens_error.log");
            try { File.AppendAllText(log, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + ex + "\r\n\r\n"); }
            catch { }
            try
            {
                MessageBox.Show("程序发生错误：" + ex.Message + "\r\n\r\n详细信息已写入：\r\n" + log,
                    "HostLens Collector", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch { }
        }
    }
}
