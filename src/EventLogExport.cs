using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace HostLens
{
    // 事件日志全量导出：遍历系统里所有日志通道，逐个导出为 .evtx（不限条数）
    public static class EventLogExport
    {
        public static string ExportAll(string dir, Func<bool> cancelled,
                                       Action<string, int, int> progress,
                                       out int ok, out int fail)
        {
            ok = 0; fail = 0;
            StringBuilder sb = new StringBuilder();
            string outDir = Path.Combine(dir, "log", "全部通道");
            try { Directory.CreateDirectory(outDir); }
            catch (Exception ex)
            {
                sb.AppendLine("无法创建导出目录：" + ex.Message);
                return sb.ToString();
            }

            // 1) 列出所有通道
            string listOut; int listCode;
            Runner.RunCmd("wevtutil el", out listOut, out listCode, 120000);

            List<string> channels = new List<string>();
            foreach (string line in listOut.Replace("\r", "").Split('\n'))
            {
                string t = line.Trim();
                if (t.Length > 0) channels.Add(t);
            }

            sb.AppendLine("事件日志全量导出");
            sb.AppendLine("导出时间：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("通道数量：" + channels.Count);
            sb.AppendLine("输出目录：" + outDir);
            sb.AppendLine(new string('-', 46));

            // 2) 逐个导出（/ow:true 允许覆盖）
            int idx = 0;
            foreach (string ch in channels)
            {
                if (cancelled != null && cancelled()) { sb.AppendLine("（用户中止，已导出 " + idx + " 个通道）"); break; }
                idx++;
                if (progress != null) progress(ch, idx, channels.Count);

                string safe = Runner.SafeFileName(ch);
                if (safe.Length > 120) safe = safe.Substring(0, 120);
                string file = Path.Combine(outDir, safe + ".evtx");
                string cmd = "wevtutil epl \"" + ch + "\" \"" + file + "\" /ow:true";

                string o2; int c2;
                bool fin = Runner.RunCmd(cmd, out o2, out c2, 300000);
                long len = 0;
                try { if (File.Exists(file)) len = new FileInfo(file).Length; } catch { }

                if (fin && c2 == 0 && len > 0)
                {
                    ok++;
                    sb.AppendLine("[OK]   " + ch + "   " + len + " 字节");
                }
                else
                {
                    fail++;
                    string why = !fin ? "超时" : ("返回码 " + c2 + " " + FirstLine(o2));
                    sb.AppendLine("[FAIL] " + ch + "   " + why.Trim());
                }
            }

            sb.AppendLine(new string('-', 46));
            sb.AppendLine("成功导出 " + ok + " 个通道，失败 " + fail + " 个");
            return sb.ToString();
        }

        static string FirstLine(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            foreach (string l in s.Replace("\r", "").Split('\n'))
            {
                string t = l.Trim();
                if (t.Length > 0)
                {
                    if (t.Length > 80) t = t.Substring(0, 80) + "…";
                    return t;
                }
            }
            return "";
        }
    }
}
