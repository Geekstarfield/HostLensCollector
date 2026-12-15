using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Threading;
using System.Windows.Forms;

namespace HostLens
{
    // 仅用于开发期把界面离屏渲染成 PNG 预览，不参与正式打包
    static class Renderer
    {
        [STAThread]
        static void Main(string[] args)
        {
            float k = 1f;
            string mode = args.Length > 0 ? args[0] : "main";
            if (args.Length > 1) k = float.Parse(args[1]);
            Ui.K = k;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            Form f;
            if (mode == "result")
            {
                List<ItemResult> bad = new List<ItemResult>();
                bad.Add(Mk(1, "系统基本信息", "systeminfo", "返回码 1：错误: 拒绝访问"));
                bad.Add(Mk(5, "系统共享", "wmic share get name,path,status", "返回码 44135：Invalid class"));
                bad.Add(Mk(8, "进程信息2", "tasklist /v", "返回码 1：错误: 拒绝访问"));
                bad.Add(Mk(14, "用户相关(登录时间)", "for /f \"skip=1\" %i in ('wmic useraccount get name') do (net user %i)", "返回码 1：没有启动用户"));
                bad.Add(Mk(22, "启动项（注册表）", "reg query HKEY_LOCAL_MACHINE\\...\\RunOnceEx /s", "返回码 1：系统找不到指定的注册表项或值"));
                bad.Add(Mk(28, "计划任务目录", "xcopy \"%SystemRoot%\\System32\\Tasks\" ...", "返回码 4：访问遭到拒绝"));
                bad.Add(Mk(30, "系统日志", "xcopy \"%windir%\\System32\\config\" ...", "返回码 4：无法创建目录"));
                bad.Add(Mk(33, "域相关信息", "net view /domain", "返回码 2：发生系统错误 6118"));
                f = new ResultForm(51, 43, 8, 58.7, @"C:\Users\Administrator\Downloads\HostLens_取证_20261211_092313",
                    @"C:\Users\Administrator\Downloads\HostLens_取证_20261211_092313\采集报告.txt", bad, false, 5);
            }
            else
            {
                f = new MainForm();
            }

            f.Show();
            Application.DoEvents();
            Thread.Sleep(400);
            Application.DoEvents();

            Bitmap bmp = new Bitmap(f.Width, f.Height);
            using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.White); }
            f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
            string name = args.Length > 2 ? args[2] : (mode == "result" ? "preview_result.png" : "preview.png");
            bmp.Save(name, ImageFormat.Png);
            bmp.Dispose();
            f.Close();
            Environment.Exit(0);
        }

        static ItemResult Mk(int idx, string name, string cmd, string note)
        {
            ItemResult r = new ItemResult();
            r.Index = idx; r.Name = name; r.Cmd = cmd; r.Ok = false; r.Note = note;
            return r;
        }
    }
}
