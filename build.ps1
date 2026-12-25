$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$icon = Join-Path $PSScriptRoot 'app.ico'
$assets = @(Get-ChildItem -LiteralPath 'assets' -File | Where-Object { $_.Name -ne 'lotus.png' -and $_.Extension -in '.jpg','.png','.mesh','.pcm' } | ForEach-Object { '/resource:' + $_.FullName + ',' + $_.Name })
& $compiler /nologo /target:winexe /platform:x64 /optimize+ /win32icon:app.ico /out:aimpill-build.exe /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xml.dll /r:System.Core.dll Menu.cs Training.cs Game.cs Range.cs Tests.cs Sight.cs Effects.cs Version.cs Drills.cs Settings.cs Models.cs Scenery.cs @assets
if ($LASTEXITCODE -ne 0) {throw 'Build failed'}

$out = Join-Path $PSScriptRoot 'aimpill.exe'
$built = Join-Path $PSScriptRoot 'aimpill-build.exe'
if (Test-Path -LiteralPath $out) {
    $checkDir = Join-Path $PSScriptRoot 'checks'
    New-Item -ItemType Directory -Force -Path $checkDir | Out-Null
    $backup = Join-Path $checkDir ('previous-' + [DateTime]::Now.Ticks + '.exe')
    [IO.File]::Replace($built,$out,$backup)
} else { Rename-Item -LiteralPath $built -NewName 'aimpill.exe' }
