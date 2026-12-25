$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$icon = Join-Path $PSScriptRoot 'app.ico'
if (!(Test-Path -LiteralPath $icon)) {
    Add-Type -AssemblyName System.Drawing
    $bmp = [Drawing.Bitmap]::new(64,64)
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.FillEllipse([Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(20,28,42)),0,0,63,63)
    $pen = [Drawing.Pen]::new([Drawing.Color]::FromArgb(96,239,207),4)
    $g.DrawEllipse($pen,13,13,38,38)
    $g.DrawLine($pen,32,5,32,21)
    $g.DrawLine($pen,32,43,32,59)
    $g.DrawLine($pen,5,32,21,32)
    $g.DrawLine($pen,43,32,59,32)
    $g.FillEllipse($pen.Brush,29,29,6,6)
    $stream = [IO.File]::Create($icon)
    [Drawing.Icon]::FromHandle($bmp.GetHicon()).Save($stream)
    $stream.Close()
    $g.Dispose()
    $bmp.Dispose()
}
$assets = @(Get-ChildItem -LiteralPath 'assets' -File | Where-Object { $_.Extension -in '.jpg','.png' } | ForEach-Object { '/resource:' + $_.FullName + ',' + $_.Name })
& $compiler /nologo /target:winexe /platform:x64 /optimize+ /win32icon:app.ico /out:sens-build.exe /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xml.dll /r:System.Core.dll Menu.cs Training.cs Game.cs Range.cs Tests.cs Settings.cs Models.cs Scenery.cs @assets
if ($LASTEXITCODE -ne 0) {throw 'Build failed'}

$out = Join-Path $PSScriptRoot 'sens.exe'
$built = Join-Path $PSScriptRoot 'sens-build.exe'
if (Test-Path -LiteralPath $out) {
    $checkDir = Join-Path $PSScriptRoot 'checks'
    New-Item -ItemType Directory -Force -Path $checkDir | Out-Null
    $backup = Join-Path $checkDir ('previous-' + [DateTime]::Now.Ticks + '.exe')
    [IO.File]::Replace($built,$out,$backup)
} else { Rename-Item -LiteralPath $built -NewName 'sens.exe' }

