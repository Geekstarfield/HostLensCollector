using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace HostLens
{
    // 目录准备与可写性判断（默认输出目录、自动切换可写目录）
    public static class PathUtil
    {
        [DllImport("shell32.dll")] static extern int SHGetKnownFolderPath(ref Guid rfid, uint flags, IntPtr token, out IntPtr path);

        // 默认输出根目录：优先"下载"（兼容 OneDrive 重定向）
        public static string DownloadsDir()
        {
            try
            {
                Guid g = new Guid("374DE290-123F-4565-9164-39C4925E467B");   // FOLDERID_Downloads
                IntPtr p;
                if (SHGetKnownFolderPath(ref g, 0, IntPtr.Zero, out p) == 0 && p != IntPtr.Zero)
                {
                    string s = Marshal.PtrToStringUni(p);
                    Marshal.FreeCoTaskMem(p);
                    if (!string.IsNullOrEmpty(s) && Directory.Exists(s)) return s;
                }
            }
            catch { }

            string user = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string dl = Path.Combine(user, "Downloads");
            if (Directory.Exists(dl)) return dl;

            string desk = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            if (!string.IsNullOrEmpty(desk) && Directory.Exists(desk)) return desk;

            return ExeDir();
        }

        static string ExeDir()
        {
            try { return Path.GetDirectoryName(Process.GetCurrentProcess().MainModule.FileName); }
            catch { return Environment.CurrentDirectory; }
        }

        // 真正建目录 + 写探针文件，确认可写
        public static bool TryPrepareDir(string path, out string error)
        {
            error = "";
            if (string.IsNullOrEmpty(path)) { error = "路径为空"; return false; }
            try
            {
                Directory.CreateDirectory(path);
                string probe = Path.Combine(path, ".pd_write_test_" + Guid.NewGuid().ToString("N").Substring(0, 8));
                using (FileStream fs = File.Create(probe)) { }
                File.Delete(probe);
                return true;
            }
            catch (UnauthorizedAccessException)
            {
                error = "权限不足（拒绝访问）";
                return false;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        // 依次尝试常见可写位置（保留备用，当前主流程不使用）
        public static string FindWritableAlt(string leafName, out string tried)
        {
            string[] roots = new string[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                ExeDir(),
                Path.GetTempPath()
            };
            StringBuilder sb = new StringBuilder();
            foreach (string root in roots)
            {
                if (string.IsNullOrEmpty(root)) continue;
                string cand = Path.Combine(root, leafName);
                string err;
                if (TryPrepareDir(cand, out err)) { tried = sb.ToString(); return cand; }
                sb.AppendLine("· " + cand + " —— " + err);
            }
            tried = sb.ToString();
            return null;
        }
    }

    // 命令执行与落盘（与原工具 runshell / fileoperations 等价）
    public static class Runner
    {
        public static Process Current;

        // 执行 cmd /c 命令，GBK 解码输出
        public static bool RunCmd(string cmd, out string output, out int code, int timeoutMs)
        {
            output = ""; code = -1;
            Process p = new Process();
            ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/c " + cmd);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.RedirectStandardInput = true;      // 关键：不允许子进程读键盘
            psi.WindowStyle = ProcessWindowStyle.Hidden;
            p.StartInfo = psi;

            try { p.Start(); }
            catch (Exception ex) { output = ex.Message; return false; }

            // 立刻关闭 stdin：任何交互式提问（xcopy 的 F/D、覆盖确认等）
            // 都会读到 EOF 而立即返回，不会让界面无限等待
            try { p.StandardInput.Close(); } catch { }

            Current = p;
            Encoding enc = Encoding.GetEncoding(936);
            StringBuilder so = new StringBuilder();
            StringBuilder se = new StringBuilder();
            Thread t1 = new Thread(delegate()
            {
                try { using (StreamReader r = new StreamReader(p.StandardOutput.BaseStream, enc)) so.Append(r.ReadToEnd()); }
                catch { }
            });
            Thread t2 = new Thread(delegate()
            {
                try { using (StreamReader r = new StreamReader(p.StandardError.BaseStream, enc)) se.Append(r.ReadToEnd()); }
                catch { }
            });
            t1.IsBackground = true; t2.IsBackground = true;
            t1.Start(); t2.Start();

            bool finished = p.WaitForExit(timeoutMs);
            if (!finished) Kill();
            t1.Join(4000); t2.Join(4000);
            if (finished) { try { code = p.ExitCode; } catch { code = -1; } }

            output = so.ToString();
            if (se.Length > 0)
            {
                if (output.Length > 0 && !output.EndsWith("\n")) output += "\r\n";
                output += se.ToString();
            }
            try { p.Dispose(); } catch { }
            Current = null;
            return finished;
        }

        public static void Kill()
        {
            try { if (Current != null && !Current.HasExited) Current.Kill(); }
            catch { }
        }

        // 直接复制单个文件（不经过 cmd / xcopy，天然没有交互提示）
        public static bool CopyFile(string src, string dst, out long bytes, out string error)
        {
            bytes = 0; error = "";
            try
            {
                if (!File.Exists(src)) { error = "源文件不存在"; return false; }
                File.Copy(src, dst, true);
                bytes = new FileInfo(dst).Length;
                return true;
            }
            catch (Exception ex) { error = ex.Message; return false; }
        }

        // 文件名净化：把 \ / : * ? " < > | 等非法字符换成下划线
        public static string SafeFileName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "unnamed";
            StringBuilder sb = new StringBuilder(name);
            foreach (char c in Path.GetInvalidFileNameChars()) sb.Replace(c, '_');
            string s = sb.ToString().Trim().TrimEnd('.');
            return s.Length == 0 ? "unnamed" : s;
        }

        public static void AppendText(string path, string text)
        {
            using (StreamWriter sw = new StreamWriter(path, true, new UTF8Encoding(false)))
            {
                if (text.Length > 0)
                {
                    sw.Write(text);
                    if (!text.EndsWith("\n")) sw.Write("\r\n");
                }
            }
        }

        public static void ConvertToUtf8(string path)
        {
            try
            {
                byte[] b = File.ReadAllBytes(path);
                string s = Encoding.GetEncoding(936).GetString(b);
                File.WriteAllText(path, s, new UTF8Encoding(false));
            }
            catch { }
        }
    }
}
