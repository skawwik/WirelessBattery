# Сборка WirelessCharge.exe из исходников (C# 5, .NET Framework 4.x, WPF + WinForms).
# Требуется только встроенный в Windows .NET Framework 4.x (csc.exe). Ничего доустанавливать не нужно.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$src  = Join-Path $root 'src'
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force -Path $dist | Out-Null

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$wpf = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\WPF'
if (-not (Test-Path $csc)) {
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
    $wpf = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\WPF'
}
if (-not (Test-Path $csc)) { throw 'Не найден csc.exe из .NET Framework 4.x' }

# Все исходники сохраняем в UTF-8 с BOM, чтобы русский текст одинаково читался компилятором.
$utf8Bom = New-Object System.Text.UTF8Encoding($true)
Get-ChildItem (Join-Path $src '*.cs') | ForEach-Object {
    $text = [IO.File]::ReadAllText($_.FullName, [Text.Encoding]::UTF8)
    [IO.File]::WriteAllText($_.FullName, $text, $utf8Bom)
}

$files = Get-ChildItem (Join-Path $src '*.cs') | ForEach-Object { $_.FullName }
$out   = Join-Path $dist 'WirelessCharge.exe'

& $csc /nologo /target:winexe /platform:anycpu /langversion:5 /codepage:65001 /optimize+ `
    "/win32icon:$(Join-Path $root 'assets\app.ico')" `
    "/win32manifest:$(Join-Path $src 'app.manifest')" `
    "/out:$out" `
    /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
    /r:PresentationCore.dll /r:PresentationFramework.dll /r:WindowsBase.dll /r:System.Xaml.dll `
    "/lib:$wpf" $files
if ($LASTEXITCODE -ne 0) { throw "Ошибка компиляции (код $LASTEXITCODE)" }

Copy-Item $out (Join-Path $root 'WirelessCharge.exe') -Force
Write-Host "Готово: $out"
Write-Host "Копия:  $(Join-Path $root 'WirelessCharge.exe')"
