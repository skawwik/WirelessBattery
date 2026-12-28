@echo off
REM Сборка через компилятор .NET Framework (есть в каждой Windows).
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
"%CSC%" /nologo /codepage:65001 /optimize /target:winexe /out:WirelessBattery.exe /win32icon:app.ico /win32manifest:app.manifest /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll src\*.cs || goto :fail
echo Done: WirelessBattery.exe
if not defined CI pause
exit /b 0
:fail
if not defined CI pause
exit /b 1
