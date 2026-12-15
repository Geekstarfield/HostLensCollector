using System.Collections.Generic;

namespace HostLens
{
    // 采集项清单：直接沿用原工具的 10 大分类与命令，
    // 仅去掉原版署名，输出目录用 {DIR} 占位符在运行时替换。
    public static class Catalog
    {
        public static List<Group> Build()
        {
            List<Group> gs = new List<Group>();

            Group g = new Group("计算机基本信息");
            g.Add("系统基本信息", "systeminfo");
            g.Add("网卡配置信息", "ipconfig /all");
            g.Add("端口信息检查", "netstat -anob");
            g.Add("共享位置", "net share");
            g.Add("系统共享", "wmic share get name,path,status");
            g.Add("环境变量", "path");
            gs.Add(g);

            g = new Group("进程信息");
            g.Add("进程信息1", "wmic process get processid,parentprocessid,caption,commandline,executablepath,usermodetime,kernelmodetime,workingsetsize /value");
            g.Add("进程信息2", "tasklist /v");
            g.Add("进程信息3(dll)", "tasklist /m");
            g.Add("进程信息4(服务)", "tasklist /svc");
            g.Add("进程信息5(Store)", "tasklist /apps");
            gs.Add(g);

            g = new Group("用户信息");
            g.Add("用户相关(netuser)", "net user");
            g.Add("用户相关(wmic)", "wmic useraccount");
            g.Add("用户相关(登录时间)", "for /f \"skip=1\" %i in ('wmic useraccount get name') do (net user %i)");
            g.Add("administrators用户组", "net localgroup administrators");
            g.Add("用户名（注册表）", @"reg query HKEY_LOCAL_MACHINE\SAM\SAM\Domains\Account\Users\Names /s");
            gs.Add(g);

            g = new Group("启动项");
            g.Add("启动项（目录）", @"dir ""C:\ProgramData\Microsoft\Windows\Start Menu\Programs\StartUp""");
            g.Add("启动项（注册表）", @"reg query HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run /s");
            g.Add("启动项（注册表）", @"reg query HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\RunOnce /s");
            g.Add("启动项（注册表）", @"reg query HKEY_LOCAL_MACHINE\Software\Microsoft\Windows\CurrentVersion\Run /s");
            g.Add("启动项（注册表）", @"reg query HKEY_LOCAL_MACHINE\Software\Microsoft\Windows\CurrentVersion\RunOnce /s");
            g.Add("启动项（注册表）", @"reg query HKEY_LOCAL_MACHINE\Software\Microsoft\Windows\CurrentVersion\RunOnceEx /s");
            gs.Add(g);

            g = new Group("防火墙");
            g.Add("防火墙信息", "netsh advfirewall firewall show rule name=all dir=in type=dynamic status=enabled");
            gs.Add(g);

            g = new Group("计划任务");
            g.Add("计划任务.csv", @"schtasks /query /v /fo csv > ""{DIR}\计划任务.csv""", ItemKind.Csv);
            g.Add("计划任务", "schtasks");
            g.Add("计划任务", @"reg query ""HKEY_LOCAL_MACHINE\Software\Microsoft\SchedulingAgent"" /s");
            g.Add("计划任务", @"reg query ""HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Schedule\TaskCache\Tree"" /s");
            g.Add("计划任务目录", @"mkdir ""{DIR}\Tasks"" 2>nul & xcopy ""%SystemRoot%\System32\Tasks"" ""{DIR}\Tasks"" /E /Y /F /I", ItemKind.Copy, 600000);
            g.Add("计划任务", "powershell.exe Get-ScheduledTask");
            gs.Add(g);

            g = new Group("注册表配置单元");
            g.Add("配置单元(SAM/SYSTEM/SECURITY)", @"mkdir ""{DIR}\Registry"" 2>nul & xcopy ""%windir%\System32\config"" ""{DIR}\Registry"" /E /Y /F /I", ItemKind.Copy, 600000);
            gs.Add(g);

            g = new Group("服务");
            g.Add("服务", "net start");
            gs.Add(g);

            g = new Group("域信息");
            g.Add("域相关信息", "whoami /all");
            g.Add("域相关信息", "net view /domain", ItemKind.Text, 60000);   // 非域环境约 30 秒才返回
            g.Add("域相关信息", "net group /domain");
            g.Add("域相关信息", "net user /domain");
            g.Add("域相关信息", "net localgroup administrators /domain");
            g.Add("域相关信息", "net group \"domain admins\" /domain");
            g.Add("域相关信息", "nltest /domain_trusts");
            gs.Add(g);

            g = new Group("异常行为痕迹");
            g.Add("临时文件目录temp1", @"dir C:\Windows\Temp");
            g.Add("临时文件目录temp2", @"dir %userprofile%\AppData\Local\Temp");
            g.Add("hosts", @"type C:\Windows\System32\drivers\etc\hosts");
            g.Add("回收站文件（创建时间）", @"dir c:\$RECYCLE.BIN\ /t:c /s");
            g.Add("回收站文件（修改时间）", @"dir c:\$RECYCLE.BIN\ /s");
            g.Add("最近访问记录（创建时间）", @"dir %userprofile%\AppData\Roaming\Microsoft\Windows\Recent /t:c");
            g.Add("最近访问记录（修改时间）", @"dir %userprofile%\AppData\Roaming\Microsoft\Windows\Recent");
            g.Add("IE浏览器记录", @"reg query ""HKEY_CURRENT_USER\Software\Microsoft\Internet Explorer\TypedURLs"" /s");
            g.Add("程序记录", @"reg query HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\RunMRU /s");
            g.Add("程序记录", @"reg query HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\TypedPaths /s");
            g.AddFileCopy("powershell历史命令", @"%appdata%\Microsoft\Windows\PowerShell\PSReadline\ConsoleHost_history.txt");
            g.Add("运行过的程序", @"reg query ""HKEY_CURRENT_USER\SOFTWARE\Classes\Local Settings\Software\Microsoft\Windows\Shell\MuiCache"" /s");
            g.Add("登录过的服务器", @"reg query ""HKEY_CURRENT_USER\SOFTWARE\Microsoft\Terminal Server Client\Servers"" /s");
            gs.Add(g);

            // ================= 以下为 v2.0 新增的深查项 =================

            // ---------- 持久化深查 ----------
            g = new Group("持久化深查");
            g.Add("服务列表(全量)", "sc queryex type= service state= all", ItemKind.Text, 120000);
            g.Add("服务映像路径", @"reg query ""HKLM\SYSTEM\CurrentControlSet\Services"" /s /v ImagePath", ItemKind.Text, 120000);
            g.Add("Winlogon与AppInit",
                @"reg query ""HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon"" /s & " +
                @"reg query ""HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Windows"" /v AppInit_DLLs & " +
                @"reg query ""HKLM\SOFTWARE\WOW6432Node\Microsoft\Windows NT\CurrentVersion\Windows"" /v AppInit_DLLs",
                ItemKind.Text, 120000);
            g.Add("IFEO与AppCertDlls",
                @"reg query ""HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options"" /s & " +
                @"reg query ""HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\AppCertDlls""",
                ItemKind.Text, 120000);
            g.Add("LSA与网络提供者",
                @"reg query ""HKLM\SYSTEM\CurrentControlSet\Control\Lsa"" /s & " +
                @"reg query ""HKLM\SYSTEM\CurrentControlSet\Control\NetworkProvider\Order""",
                ItemKind.Text, 120000);
            g.Add("WMI永久订阅",
                @"powershell -NoProfile -Command ""Get-WmiObject -Namespace root/subscription -Class __EventFilter | Format-List *; " +
                @"Get-WmiObject -Namespace root/subscription -Class CommandLineEventConsumer | Format-List *; " +
                @"Get-WmiObject -Namespace root/subscription -Class ActiveScriptEventConsumer | Format-List *""",
                ItemKind.Text, 180000);
            g.Add("Defender排除项",
                @"powershell -NoProfile -Command ""Get-MpPreference | Format-List ExclusionPath,ExclusionExtension,ExclusionProcess,ExclusionIpAddress""",
                ItemKind.Text, 120000);
            g.Add("辅助功能后门",
                @"dir ""C:\Windows\System32\sethc.exe"" & dir ""C:\Windows\System32\utilman.exe"" & " +
                @"dir ""C:\Windows\System32\osk.exe"" & dir ""C:\Windows\System32\Magnify.exe""",
                ItemKind.Text, 60000);
            gs.Add(g);

            // ---------- 事件日志（必选 5 个） ----------
            g = new Group("事件日志");
            g.Add("日志清单", "wevtutil el", ItemKind.Text, 120000);
            g.Add("系统日志(System)", @"mkdir ""{DIR}\log"" 2>nul & wevtutil epl ""System"" ""{DIR}\log\System.evtx"" /ow:true");
            g.Add("安全日志(Security)", @"mkdir ""{DIR}\log"" 2>nul & wevtutil epl ""Security"" ""{DIR}\log\Security.evtx"" /ow:true");
            g.Add("应用程序日志(Application)", @"mkdir ""{DIR}\log"" 2>nul & wevtutil epl ""Application"" ""{DIR}\log\Application.evtx"" /ow:true");
            g.Add("安装日志(Setup)", @"mkdir ""{DIR}\log"" 2>nul & wevtutil epl ""Setup"" ""{DIR}\log\Setup.evtx"" /ow:true");
            g.Add("防火墙日志(Firewall)", @"mkdir ""{DIR}\log"" 2>nul & wevtutil epl ""Microsoft-Windows-Windows Firewall With Advanced Security/Firewall"" ""{DIR}\log\Firewall.evtx"" /ow:true");
            g.Add("PowerShell 操作日志", @"mkdir ""{DIR}\log"" 2>nul & wevtutil epl ""Microsoft-Windows-PowerShell/Operational"" ""{DIR}\log\PowerShell-Operational.evtx"" /ow:true");
            g.Add("PowerShell 经典日志", @"mkdir ""{DIR}\log"" 2>nul & wevtutil epl ""Windows PowerShell"" ""{DIR}\log\PowerShell-Classic.evtx"" /ow:true");
            g.Add("计划任务服务日志", @"mkdir ""{DIR}\log"" 2>nul & wevtutil epl ""Microsoft-Windows-TaskScheduler/Operational"" ""{DIR}\log\TaskScheduler.evtx"" /ow:true");
            g.Add("WMI 活动日志", @"mkdir ""{DIR}\log"" 2>nul & wevtutil epl ""Microsoft-Windows-WMI-Activity/Operational"" ""{DIR}\log\WMI-Activity.evtx"" /ow:true");
            g.Add("远程桌面会话日志", @"mkdir ""{DIR}\log"" 2>nul & wevtutil epl ""Microsoft-Windows-TerminalServices-LocalSessionManager/Operational"" ""{DIR}\log\RDP-LocalSessionManager.evtx"" /ow:true");
            g.Add("Defender 日志", @"mkdir ""{DIR}\log"" 2>nul & wevtutil epl ""Microsoft-Windows-Windows Defender/Operational"" ""{DIR}\log\Defender.evtx"" /ow:true");
            g.Add("Sysmon 日志", @"mkdir ""{DIR}\log"" 2>nul & wevtutil epl ""Microsoft-Windows-Sysmon/Operational"" ""{DIR}\log\Sysmon.evtx"" /ow:true");
            g.Add("日志清空与配置",
                @"wevtutil gl Security & wevtutil gl System & powershell -NoProfile -Command ""Get-WinEvent " +
                @"-FilterHashtable @{LogName=@('Security','System');Id=1102,104} -MaxEvents 50 -ErrorAction SilentlyContinue | " +
                @"Format-List TimeCreated,Id,Message""",
                ItemKind.Text, 240000);
            gs.Add(g);

            // ---------- 日志(可选) ----------
            g = new Group("日志(可选)");
            g.AddOpt("全部通道导出(体积大)", @"wevtutil el | wevtutil epl <通道> → {DIR}\log\全部通道\*.evtx", ItemKind.EventLogExport, 3600000);
            gs.Add(g);

            // ---------- 执行痕迹 ----------
            g = new Group("执行痕迹");
            g.Add("Prefetch列表", @"dir C:\Windows\Prefetch\*.pf /o-d", ItemKind.Text, 120000);
            g.AddFileCopy("Amcache.hve", @"C:\Windows\AppCompat\Programs\Amcache.hve");
            g.Add("BAM活动记录", @"reg query ""HKLM\SYSTEM\CurrentControlSet\Services\bam\State\UserSettings"" /s", ItemKind.Text, 120000);
            g.Add("UserAssist", @"reg query ""HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\UserAssist"" /s", ItemKind.Text, 120000);
            g.Add("WER崩溃报告", @"dir ""C:\ProgramData\Microsoft\Windows\WER\ReportArchive"" /o-d", ItemKind.Text, 60000);
            gs.Add(g);

            // ---------- 网络补充 ----------
            g = new Group("网络补充");
            g.Add("DNS缓存", "ipconfig /displaydns", ItemKind.Text, 60000);
            g.Add("ARP与路由", "arp -a & route print", ItemKind.Text, 60000);
            g.Add("会话与连接", "net session & net use", ItemKind.Text, 60000);
            g.Add("代理配置",
                @"netsh winhttp show proxy & " +
                @"reg query ""HKCU\Software\Microsoft\Windows\CurrentVersion\Internet Settings"" /v ProxyServer & " +
                @"reg query ""HKCU\Software\Microsoft\Windows\CurrentVersion\Internet Settings"" /v AutoConfigURL",
                ItemKind.Text, 60000);
            gs.Add(g);

            // ---------- 系统基线 ----------
            g = new Group("系统基线");
            g.Add("补丁列表",
                @"powershell -NoProfile -Command ""Get-HotFix | Sort-Object InstalledOn -Descending | Format-Table -Auto""",
                ItemKind.Text, 120000);
            g.Add("已安装软件",
                @"reg query ""HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"" /s /v DisplayName & " +
                @"reg query ""HKLM\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"" /s /v DisplayName & " +
                @"reg query ""HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall"" /s /v DisplayName",
                ItemKind.Text, 120000);
            g.Add("Defender状态",
                @"powershell -NoProfile -Command ""Get-MpComputerStatus | Format-List AMServiceEnabled,RealTimeProtectionEnabled," +
                @"AntivirusSignatureLastUpdated,IsTamperProtected""",
                ItemKind.Text, 120000);
            g.Add("远程桌面与UAC",
                @"reg query ""HKLM\SYSTEM\CurrentControlSet\Control\Terminal Server"" /v fDenyTSConnections & " +
                @"reg query ""HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System"" /v EnableLUA & " +
                @"reg query ""HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System"" /v ConsentPromptBehaviorAdmin",
                ItemKind.Text, 60000);
            gs.Add(g);

            return gs;
        }

        public static int Count(List<Group> gs)
        {
            int n = 0;
            foreach (Group g in gs) n += g.Items.Count;
            return n;
        }
    }
}
