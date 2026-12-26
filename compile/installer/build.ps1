$ErrorActionPreference = 'Stop'
$installerDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$compileDir = Split-Path -Parent $installerDir
$payload = Join-Path $compileDir 'dist\DictNewWords.exe'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$output = Join-Path $installerDir 'DNWInstaler1.1.exe'
$icon = Join-Path (Split-Path -Parent $compileDir) 'icon.ico'

if (-not (Test-Path -LiteralPath $payload -PathType Leaf)) {
    throw "Сначала соберите приложение: $payload"
}
if (-not (Test-Path -LiteralPath $compiler -PathType Leaf)) {
    throw 'Не найден компилятор .NET Framework 4.'
}
if (-not (Test-Path -LiteralPath $icon -PathType Leaf)) { throw "Не найдена иконка: $icon" }

& $compiler /nologo /target:winexe /platform:anycpu /optimize+ /out:$output "/win32icon:$icon" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll "/resource:${payload},DictNewWordsPayload" (Join-Path $installerDir 'Installer.cs')
if ($LASTEXITCODE -ne 0) { throw 'Не удалось собрать установщик.' }
Write-Host "Готово: $output"

