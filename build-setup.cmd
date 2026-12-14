@echo off
setlocal
set "ROOT=%~dp0"
call "%ROOT%build.cmd" || exit /b 1
if not exist "%ROOT%dist\README.txt" copy /Y "%ROOT%installer\PORTABLE-README.txt" "%ROOT%dist\README.txt" >nul
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo ERROR: csc.exe not found. .NET Framework 4.x is required.
  exit /b 1
)
"%CSC%" /nologo /target:winexe /optimize+ /win32icon:"%ROOT%assets\jsb-pqm.ico" ^
  /out:"%ROOT%dist\jsb-pqm-setup.exe" ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  /resource:"%ROOT%dist\jsb-pqm.exe",app.exe ^
  /resource:"%ROOT%dist\jsb-pqm-cli.exe",cli.exe ^
  /resource:"%ROOT%dist\README.txt",readme.txt ^
  "%ROOT%installer\Setup.cs" "%ROOT%installer\SetupInfo.cs"
if errorlevel 1 (
  echo SETUP BUILD FAILED
  exit /b 1
)
echo Built %ROOT%dist\jsb-pqm-setup.exe
