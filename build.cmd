@echo off
setlocal
rem JSB-PQM build: in-box .NET Framework compiler, no SDK or NuGet required.
set "ROOT=%~dp0"
if not exist "%ROOT%dist" mkdir "%ROOT%dist"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo ERROR: csc.exe not found. .NET Framework 4.x is required.
  exit /b 1
)
"%CSC%" /nologo /target:winexe /optimize+ /win32manifest:"%ROOT%src\jsb-pqm.manifest" /win32icon:"%ROOT%assets\jsb-pqm.ico" ^
  /out:"%ROOT%dist\jsb-pqm.exe" ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll ^
  "%ROOT%src\AssemblyInfo.cs" "%ROOT%src\Model.cs" "%ROOT%src\Engine.cs" "%ROOT%src\Ops.cs" "%ROOT%src\Theme.cs" ^
  "%ROOT%src\DiskMapPanel.cs" "%ROOT%src\Dialogs.cs" "%ROOT%src\MainForm.cs" "%ROOT%src\Program.cs"
if errorlevel 1 (
  echo BUILD FAILED
  exit /b 1
)
"%CSC%" /nologo /target:exe /optimize+ /win32icon:"%ROOT%assets\jsb-pqm.ico" ^
  /out:"%ROOT%dist\jsb-pqm-cli.exe" ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll ^
  "%ROOT%src\AssemblyInfo.cs" "%ROOT%src\Model.cs" "%ROOT%src\Engine.cs" "%ROOT%src\Ops.cs" "%ROOT%src\Theme.cs" ^
  "%ROOT%src\DiskMapPanel.cs" "%ROOT%src\Dialogs.cs" "%ROOT%src\MainForm.cs" "%ROOT%src\Program.cs"
if errorlevel 1 (
  echo CLI BUILD FAILED
  exit /b 1
)
echo Built %ROOT%dist\jsb-pqm.exe and %ROOT%dist\jsb-pqm-cli.exe

