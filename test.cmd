@echo off
REM Проверка разбора данных без настоящих устройств.
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
"%CSC%" /nologo /codepage:65001 /out:Tests.exe tests\Tests.cs /reference:System.Web.Extensions.dll src\Core.cs src\Engine.cs src\Merge.cs || exit /b 1
if exist engine\batteryhub-engine.exe (Tests.exe engine\batteryhub-engine.exe) else (Tests.exe)
