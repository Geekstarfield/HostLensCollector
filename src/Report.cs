using System;
using System.Collections.Generic;
using System.Text;

namespace HostLens
{
    // 采集报告：哪些项没取到、为什么
    public static class Report
    {
        public static string Build(List<ItemResult> results, string dir, double secs, bool cancelled, bool isAdmin)
        {
            int ok = 0, fail = 0, warn = 0;
            foreach (ItemResult r in results)
            {
                if (r.Ok) ok++; else fail++;
                if (r.Warn) warn++;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("HostLens Collector · 采集报告");
            sb.AppendLine("==================================================");
            sb.AppendLine("生成时间：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("输出目录：" + dir);
            sb.AppendLine("运行权限：" + (isAdmin ? "管理员" : "普通用户（部分项目可能因权限失败）"));
            sb.AppendLine("结束状态：" + (cancelled ? "用户中止" : "正常完成"));
            sb.AppendLine("项目数量：" + results.Count + "    取到内容：" + ok + "（其中返回非零：" + warn + "）    未取到：" + fail);
            sb.AppendLine("总耗时：" + Math.Round(secs, 1) + " 秒");
            sb.AppendLine();

            List<ItemResult> bad = results.FindAll(delegate(ItemResult x) { return !x.Ok; });
            sb.AppendLine("【未采集 / 异常项目】共 " + bad.Count + " 项");
            sb.AppendLine("--------------------------------------------------");
            if (bad.Count == 0) sb.AppendLine("（无）");
            else
            {
                for (int i = 0; i < bad.Count; i++)
                {
                    sb.AppendLine((i + 1) + ". " + bad[i].Name);
                    sb.AppendLine("   命令：" + (bad[i].Cmd == null ? "" : bad[i].Cmd));
                    sb.AppendLine("   原因：" + bad[i].Note);
                }
            }
            sb.AppendLine();
            sb.AppendLine("【命令返回非零、但已保存输出的项目】共 " + warn + " 项");
            sb.AppendLine("--------------------------------------------------");
            List<ItemResult> warns = results.FindAll(delegate(ItemResult x) { return x.Ok && x.Warn; });
            if (warns.Count == 0) sb.AppendLine("（无）");
            else
            {
                foreach (ItemResult w in warns)
                    sb.AppendLine(w.Index.ToString().PadLeft(2) + ". " + w.Name + "  ——  " + w.Note);
            }

            sb.AppendLine();
            sb.AppendLine("【全部项目明细】");
            sb.AppendLine("--------------------------------------------------");
            foreach (ItemResult r in results)
                sb.AppendLine((r.Ok ? "  [OK] " : "  [!!] ") + r.Index.ToString().PadLeft(2) + "  " + r.Name + "  ——  " + r.Note);
            return sb.ToString();
        }
    }
}
