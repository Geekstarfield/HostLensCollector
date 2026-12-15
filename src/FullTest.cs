using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace HostLens
{
    // 全量回归：逐项执行 51 个采集项，单项超时 20 秒，报告谁卡住
    static class FullTest
    {
        static void Main()
        {
            try { Console.OutputEncoding = new UTF8Encoding(false); } catch { }
            string dir = Path.Combine(Path.GetTempPath(), "pdfull_" + DateTime.Now.ToString("HHmmss"));
            Directory.CreateDirectory(dir);
            Console.WriteLine("OUT=" + dir);

            List<Group> gs = Catalog.Build();
            int total = 0, hung = 0;
            List<ItemResult> results = new List<ItemResult>();
            Stopwatch all = Stopwatch.StartNew();

            foreach (Group g in gs)
            {
                foreach (Item it in g.Items)
                {
                    if (!it.Selected) continue;
                    total++;
                    ItemResult r = new ItemResult();
                    r.Index = total; r.Name = it.Name; r.Cmd = it.Cmd; r.Ok = true; r.Note = "";
                    Stopwatch sw = Stopwatch.StartNew();
                    bool ok = true, warn = false; string note = "";
                    try
                    {
                        if (it.Kind == ItemKind.FileCopy)
                        {
                            string src = Environment.ExpandEnvironmentVariables(it.Src);
                            long bytes; string err;
                            ok = Runner.CopyFile(src, Path.Combine(dir, Runner.SafeFileName(it.Name) + ".txt"), out bytes, out err);
                            note = ok ? (bytes + "B") : err;
                        }
                        else if (it.Kind == ItemKind.EventLogExport)
                        {
                            int eok, efail;
                            string sum = EventLogExport.ExportAll(dir, delegate { return false; }, null, out eok, out efail);
                            Runner.AppendText(Path.Combine(dir, Runner.SafeFileName(it.Name) + ".txt"), sum);
                            ok = efail == 0 && eok > 0;
                            warn = efail > 0 && eok > 0;
                            note = "evtx ok=" + eok + " fail=" + efail;
                        }
                        else
                        {
                            string cmd = it.Cmd.Replace("{DIR}", dir);
                            string outp; int code;
                            bool finished = Runner.RunCmd(cmd, out outp, out code, it.TimeoutMs);
                            bool has = outp.Trim().Length > 0;
                            ok = finished && (code == 0 || has);
                            warn = finished && code != 0 && has;
                            note = !finished ? "TIMEOUT" : ("exit=" + code + " " + outp.Length + "c");
                            if (finished)
                            {
                                if (it.Kind == ItemKind.Csv) Runner.ConvertToUtf8(Path.Combine(dir, Runner.SafeFileName(it.Name)));
                                else Runner.AppendText(Path.Combine(dir, Runner.SafeFileName(it.Name) + ".txt"), outp);
                            }
                        }
                    }
                    catch (Exception ex) { ok = false; note = "EX " + ex.Message; }
                    sw.Stop();
                    if (!ok && note == "TIMEOUT") hung++;
                    r.Ok = ok; r.Warn = warn; r.Note = note + " (" + sw.ElapsedMilliseconds + "ms)";
                    results.Add(r);
                    Console.WriteLine((ok ? "  " : "! ") + total.ToString().PadLeft(2) + " " + it.Name.PadRight(24) + " " + sw.ElapsedMilliseconds.ToString().PadLeft(6) + "ms  " + note);
                }
            }
            all.Stop();
            string rp = Path.Combine(dir, "采集报告.txt");
            File.WriteAllText(rp, Report.Build(results, dir, all.Elapsed.TotalSeconds, false, false), new UTF8Encoding(false));
            Console.WriteLine("REPORT=" + rp);
            Console.WriteLine("TOTAL=" + total + " HUNG=" + hung + " 总耗时=" + all.Elapsed.TotalSeconds.ToString("0.0") + "s");
        }
    }
}
