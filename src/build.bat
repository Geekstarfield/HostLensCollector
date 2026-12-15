@echo off
chcp 65001 >nul
cd /d "%~dp0"

set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo [x] 未找到 csc.exe，请确认已安装 .NET Framework 4.x
  pause
  exit /b 1
)

echo 正在编译…
"%CSC%" /nologo /target:winexe ^
  /out:"..\HostLensCollector.exe" ^
  /win32manifest:app.manifest ^
  /win32icon:app.ico ^
  /optimize+ ^
  /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  Ui.cs Catalog.cs Runner.cs EventLogExport.cs ResultForm.cs Report.cs MainForm.cs AssemblyInfo.cs

if errorlevel 1 (
  echo [x] 编译失败
) else (
  echo [v] 编译完成：..\HostLensCollector.exe
)
pause
