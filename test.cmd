@echo off
REM Проверка разбора данных без настоящих устройств.
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
"%CSC%" /nologo /codepage:65001 /out:Tests.exe tests\Tests.cs src\Core.cs src\Hidpp.cs src\Parsers.cs src\Headsets.cs src\Merge.cs || exit /b 1
Tests.exe
