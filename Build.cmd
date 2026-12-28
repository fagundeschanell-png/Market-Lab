@echo off
setlocal
pushd "%~dp0"
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
 echo .NET Framework 4 compiler not found.
 popd
 exit /b 1
)
"%CSC%" /nologo /target:winexe /optimize+ /debug- /reference:System.Windows.Forms.dll /win32icon:MarketLab.ico /out:"Market Lab.exe" Launcher.cs
set "RESULT=%errorlevel%"
popd
exit /b %RESULT%