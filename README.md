# HostLens Collector · Windows 应急响应取证采集器

> **上机第一件事：双击、点「开始采集」、收完带走。**
> 一个 exe，一键把一台 Windows 主机的应急证据收全，输出直接能看、能分析、能交付。

HostLens Collector 是面向 **Windows 应急响应** 的现场采集工具：告警触发后，需要第一时间把主机的进程、账号、持久化、执行痕迹和事件日志固定下来。它把这些动作收进一个窗口——**不用记命令、不用装环境、不用配参数，双击即用**。

- **形态**：单文件 exe，C# WinForms，只依赖系统自带 .NET Framework 4.x
- **动作**：一键采集 **16 类 87 项**（默认勾选 86 项）
- **产出**：一个结构化目录，`采集报告.txt` 写明每项成败
- **去向**：直接交给 [HostLens Analyzer](../analyzer/README.md)，或直接打开文本看
- **底线**：只读、纯本地、不联网、不上传

<p align="center"><img src="img/main.png" width="880" alt="HostLens Collector 主界面"></p>

<sub>16 类 87 项一屏可见，已选 / 总数、每项对应命令、输出目录都可控；未获取管理员权限会直接标红。</sub>

**目录**：[核心优势](#一核心优势) · [适用场景](#二适用场景) · [采集内容](#三一键收集的内容87-项16-类) · [快速开始](#四快速开始三步上手) · [输出说明](#五输出说明) · [与分析端配合](#六和-hostlens-analyzer-配合) · [已知限制](#七已知限制) · [从源码编译](#九从源码编译)

---

## 一、核心优势

### 1. 一个 exe，双击即用

- **不用安装**：拿到 `HostLensCollector.exe` 就能跑，不需要 Python、不需要装运行时、不需要管理员去部署组件；
- **不用联网**：全程本机执行，不依赖任何外部服务，断网的隔离环境照样用；
- **不用学参数**：没有命令行参数要记，没有配置文件要改，打开就是清单 + 一个按钮。

### 2. 一键收集，默认就是完整套路

- 点一次「开始采集」：**16 类 87 项**全部按顺序执行，默认勾选 86 项（只有"全部通道导出"默认不勾）；
- 分类可整组全选/全不选，单项也可以关——现场想快速看几项，也可以只采重点；
- 每项都显示执行的命令、返回码、输出大小、耗时。

### 3. 采完直接能用

- **结构化输出**：`Tasks\`、`Registry\`、`log\` 分开，日志只存一份，不重复拷贝；
- **所有文本 UTF-8**，同名项按界面顺序追加，离线打开就是可读的；
- **`采集报告.txt`** 逐项记录成功/失败、返回码与原因，不会"假装成功"；
- **结果窗口**直接告诉你取到多少、没取到哪些、为什么；
- **无缝对接分析端**：整个输出目录拖进 [HostLens Analyzer](../analyzer/README.md) 就能出评分、发现和 HTML 报告。

<p align="center"><img src="img/result.png" width="620" alt="采集结果窗口"></p>

<sub>采完立即给出「取到内容 / 未取到 / 总计」，未取到的逐条列原因，可复制清单或查看报告。</sub>

### 4. 现场友好

- 启动即显示管理员权限状态，未提权提供「以管理员身份重启」；
- 非管理员会拿不到 SAM、部分日志、部分进程路径，结果里会如实标注，而不是静默跳过；
- 失败可解释：超时 / 拒绝访问 / 返回码 / 源文件不存在，都会写进结果；
- 命令返回非零但确实有输出的（如工作组域的 `net group /domain`），记为"取到内容"并注明"非零但已保存"。

### 5. 纯本地只读

- 所有采集项只执行读取类命令，不修改系统设置、不启停服务；
- 不联网、不上传，结果只写到指定目录；
- 会复制 SAM/SYSTEM/SECURITY 与事件日志，这类行为与"凭据转储"相似，**可能触发 EDR/杀软告警**——请在授权场景使用并提前加白；输出目录含敏感数据，用完妥善保管或销毁。

---

## 二、适用场景

- **主机告警后的第一时间取证**：终端/服务器出了告警，先固定现场再排查；
- **处置前留证**：查杀、隔离、重装之前先把证据收干净；
- **勒索/挖矿/后门排查**：执行痕迹、持久化、计划任务、事件日志一起看；
- **日常自查与等保检查**：把一台机器"是什么样"采下来留档；
- **线上问题协助分析**：远程不方便登录，让现场人员双击采集，把目录发回来。

---

## 三、一键收集的内容（87 项 16 类）

| 类别 | 采集内容 |
|---|---|
| 计算机基本信息 | `systeminfo`、`ipconfig /all`、`netstat -anob`、共享、`path` |
| 进程信息 | `wmic process`（命令行/路径/时间）、`tasklist /v /m /svc /apps` |
| 用户信息 | `net user`、`wmic useraccount`、各用户登录时间、管理员组、SAM 用户名表 |
| 启动项 | 启动目录、HKCU/HKLM Run / RunOnce / RunOnceEx |
| 防火墙 | `netsh advfirewall` 入站规则 |
| 计划任务 | `schtasks` 全量 CSV、TaskCache、`Tasks\` 整包、`Get-ScheduledTask` |
| 注册表配置单元 | `System32\config`（SAM / SYSTEM / SECURITY 等） |
| 服务 | `net start`、`sc queryex` 全量、服务 `ImagePath` |
| 域信息 | `whoami /all`、`net view/group/user /domain`、域管理员组、`nltest /domain_trusts` |
| 异常痕迹 | Temp、hosts、回收站、Recent、IE 输入、RunMRU、TypedPaths、PS 历史、MuiCache、登录过的服务器 |
| 持久化深查 | Winlogon / AppInit_DLLs / IFEO / AppCertDlls / LSA / 网络提供者、WMI 永久订阅、Defender 排除项、辅助功能后门 |
| 事件日志 | 12 个高价值通道（见下） |
| 全部通道（可选） | 1100+ 个通道全量导出到 `log\全部通道\`，默认不勾选 |
| 执行痕迹 | Prefetch、Amcache、BAM/DAM、UserAssist、WER |
| 网络补充 | DNS 缓存、ARP/路由、`net session`/`net use`、WinHTTP/IE 代理 |
| 系统基线 | 补丁列表、已安装软件、Defender 状态、远程桌面/UAC |

**默认 12 个事件日志通道**：

- 基础 5 个：System、Security、Application、Setup、Firewall；
- 扩展 7 个：PowerShell Operational、PowerShell Classic、TaskScheduler、WMI-Activity、RDP LocalSessionManager、Defender、Sysmon。

需要深度溯源时，再勾选"全部通道导出"（1100+ 通道，约 300MB、1–2 分钟）。日志只落在 `log\` 一处，不再和 `winevt\Logs` 重复拷贝。

---

## 四、快速开始（三步上手）

### 1. 运行要求

- Windows 7 SP1 / 10 / 11（32 / 64 位）
- .NET Framework 4.0+（Win10/11 已内置）
- **建议管理员身份运行**（右键 → 以管理员身份运行，或点界面上的「以管理员身份重启」）

### 2. 三步

1. **双击** `HostLensCollector.exe`
2. 选输出目录（默认 `Downloads\HostLens_取证_YYYYMMDD_HHMMSS`），点 **开始采集**
3. 采完看结果窗口 → 把整个输出目录交给分析端，或自己打开看

更细的现场操作与排错见 [使用说明.txt](使用说明.txt)。

---

## 五、输出说明

输出目录结构固定：

```text
HostLens_取证_YYYYMMDD_HHMMSS\
  系统基本信息.txt
  进程信息1.txt ~ 进程信息5.txt
  用户相关(netuser).txt
  administrators用户组.txt
  启动项（目录）.txt / 启动项（注册表）.txt
  防火墙信息.txt
  计划任务.csv / 计划任务.txt / 计划任务目录.txt
  采集报告.txt
  Tasks\                 ← %SystemRoot%\System32\Tasks 全量
  Registry\              ← SAM / SYSTEM / SECURITY 等配置单元
  log\                   ← 12 个高价值 EVTX（短文件名）
  log\全部通道\           ← 仅勾选"全部通道导出"时生成
```

- 所有 `.txt` 为 UTF-8；
- 同名项按界面顺序追加到同一个文件；
- `Tasks\`、`Registry\`、`log\` 分目录存放，互不重复；
- `采集报告.txt` 记录每个项目的成功/失败、返回码与原因；
- `log\` 内为标准 `.evtx`，可直接用事件查看器、EvtxECmd、HostLens Analyzer 打开。

HostLens Analyzer 同时兼容新版 `log\`（短文件名）与旧版 `Logs\`（长文件名）。

---

## 六、和 HostLens Analyzer 配合

| | HostLens Collector（本工具） | HostLens Analyzer |
|---|---|---|
| 角色 | 采集端 | 分析端 |
| 什么时候用 | 现场 / 授权主机，第一时间固定证据 | 采集后离线分析，或当前主机只读查看 |
| 产出 | 证据目录 | 评分、发现、时间线、HTML / CSV 报告 |
| 是否写磁盘 | 写输出目录 | 导入模式不写证据；当前主机模式不写磁盘 |
| 典型用户 | 一线值守 / 现场人员 | 分析人员 / 应急负责人 |

典型链路：

```
告警 → 上机双击 HostLensCollector.exe → 一键采集 87 项
     → 把输出目录交给 HostLens Analyzer → 评分 / 发现 / 时间线 / 报告
```

完整分析能力见 [HostLens Analyzer](../analyzer/README.md)。

---

## 七、已知限制

- **注册表配置单元可能复制失败**：`System32\config` 下的 SAM/SYSTEM/SECURITY 可能被系统占用，复制会报共享冲突；建议管理员运行，必要时用卷影副本/`reg save` 变通。
- **Amcache.hve 可能被占用**：文件被其他进程使用时无法复制，结果里会标注"未取到源文件"。
- **Sysmon 未安装**时，Sysmon 日志项会报错，这是预期行为。
- **全部通道导出体积大**：1100+ 通道约 300MB、1–2 分钟，默认不勾选。
- **非管理员**会缺少 SAM、部分日志、部分进程路径。
- **仅 Windows**；不做内存/磁盘镜像。

---

## 八、SmartScreen 提示

未签名 + 带"来自网络"标记时，Windows 可能弹出"Windows 已保护你的电脑"。

- 点「更多信息」→「仍要运行」；或
- 右键 exe → 属性 → 勾选"解除锁定"；或
- 本机用 `src\build.bat` 重新编译（本机生成的文件没有网络标记）。

长期方案是代码签名证书。不要为了去掉提示关闭 SmartScreen/Defender。

---

## 九、从源码编译

```bat
cd src
build.bat
```

生成 `..\HostLensCollector.exe`。只需要系统自带 `csc.exe`（.NET Framework 4.x），不需要 Visual Studio。

源码结构：

```text
src\
  Ui.cs             界面控件与设计系统
  Catalog.cs        87 个采集项与命令（改这里增删采集项）
  Runner.cs         命令执行 + GBK 解码 + 落盘
  EventLogExport.cs 全部通道事件日志导出
  ResultForm.cs     采集结果窗口
  Report.cs         采集报告
  MainForm.cs       主窗口与调度
  AssemblyInfo.cs   版本/产品信息
  app.manifest / app.ico
  build.bat
```

---

## 十、版本

- **v2.4.0**：16 类 87 项；12 个高价值日志 + 可选全通道；新增持久化深查、执行痕迹、网络补充、系统基线；输出结构统一。

---

## 一句话

> **接到 Windows 告警，先别急着敲命令——双击 HostLens Collector，一键收全，证据到手就能用。**
