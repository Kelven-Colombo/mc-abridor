# Desenha o ícone do MC Launcher (grade de apps com a seta de abrir) e grava recursos\icone.ico
# Uso: powershell -ExecutionPolicy Bypass -File .\recursos\gerar-icone.ps1
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore, PresentationFramework, WindowsBase

function Cor($h) { [System.Windows.Media.ColorConverter]::ConvertFromString($h) }
function Pincel($h) { $b = New-Object System.Windows.Media.SolidColorBrush (Cor $h); $b.Freeze(); $b }

function Desenhar([int]$lado) {
    $v = New-Object System.Windows.Media.DrawingVisual
    $dc = $v.RenderOpen()
    $u = $lado / 256.0
    # Fundo: azul da marca, mais claro que o quadrado escuro do MC Hub
    $fundo = [System.Windows.Media.LinearGradientBrush]::new((Cor '#4A7FEA'), (Cor '#1F4296'), 90)
    $m = 8 * $u
    $dc.DrawRoundedRectangle($fundo, $null, ([System.Windows.Rect]::new($m, $m, $lado - 2 * $m, $lado - 2 * $m)), 56 * $u, 56 * $u)
    # Linha de luz no topo
    $luz = [System.Windows.Media.Pen]::new((Pincel '#40FFFFFF'), [Math]::Max(1, 3 * $u))
    $dc.DrawRoundedRectangle($null, $luz, ([System.Windows.Rect]::new($m + 1.5 * $u, $m + 1.5 * $u, $lado - 2 * $m - 3 * $u, $lado - 2 * $m - 3 * $u)), 54 * $u, 54 * $u)

    # Três blocos brancos (os apps) e o quarto é a seta ciano
    $branco = Pincel '#FFFFFF'
    $t = 70 * $u; $g = 20 * $u; $x0 = 128 * $u - $t - $g / 2; $y0 = $x0; $r = 20 * $u
    $dc.DrawRoundedRectangle($branco, $null, ([System.Windows.Rect]::new($x0, $y0, $t, $t)), $r, $r)
    $dc.DrawRoundedRectangle($branco, $null, ([System.Windows.Rect]::new($x0 + $t + $g, $y0, $t, $t)), $r, $r)
    $dc.DrawRoundedRectangle($branco, $null, ([System.Windows.Rect]::new($x0, $y0 + $t + $g, $t, $t)), $r, $r)

    $cx = $x0 + $t + $g + $t / 2; $cy = $y0 + $t + $g + $t / 2
    $dc.DrawEllipse((Pincel '#4CC9F0'), $null, ([System.Windows.Point]::new($cx, $cy)), $t / 2 + 4 * $u, $t / 2 + 4 * $u)
    $seta = [System.Windows.Media.Pen]::new((Pincel '#0D1836'), 11 * $u)
    $seta.StartLineCap = 'Round'; $seta.EndLineCap = 'Round'; $seta.LineJoin = 'Round'
    $a = 15 * $u
    $dc.DrawLine($seta, ([System.Windows.Point]::new($cx - $a, $cy + $a)), ([System.Windows.Point]::new($cx + $a, $cy - $a)))
    $ponta = New-Object System.Windows.Media.PathGeometry
    $f = New-Object System.Windows.Media.PathFigure
    $f.StartPoint = [System.Windows.Point]::new($cx - $a * 0.35, $cy - $a)
    $f.Segments.Add(([System.Windows.Media.LineSegment]::new(([System.Windows.Point]::new($cx + $a, $cy - $a)), $true)))
    $f.Segments.Add(([System.Windows.Media.LineSegment]::new(([System.Windows.Point]::new($cx + $a, $cy + $a * 0.35)), $true)))
    $ponta.Figures.Add($f)
    $dc.DrawGeometry($null, $seta, $ponta)
    $dc.Close()

    $bmp = [System.Windows.Media.Imaging.RenderTargetBitmap]::new($lado, $lado, 96, 96, [System.Windows.Media.PixelFormats]::Pbgra32)
    $bmp.Render($v)
    $enc = New-Object System.Windows.Media.Imaging.PngBitmapEncoder
    $enc.Frames.Add([System.Windows.Media.Imaging.BitmapFrame]::Create($bmp))
    $ms = New-Object System.IO.MemoryStream
    $enc.Save($ms)
    , $ms.ToArray()
}

$lados = 16, 20, 24, 32, 40, 48, 64, 128, 256
$pngs = foreach ($l in $lados) { , (Desenhar $l) }
$saida = Join-Path $PSScriptRoot 'icone.ico'
$fs = [System.IO.File]::Create($saida)
$w = [System.IO.BinaryWriter]::new($fs)
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$lados.Count)
$pos = 6 + 16 * $lados.Count
for ($i = 0; $i -lt $lados.Count; $i++) {
    $l = $lados[$i] % 256
    $w.Write([byte]$l); $w.Write([byte]$l); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$pngs[$i].Length); $w.Write([uint32]$pos)
    $pos += $pngs[$i].Length
}
foreach ($p in $pngs) { $w.Write($p) }
$w.Close()
[System.IO.File]::WriteAllBytes((Join-Path $PSScriptRoot 'icone-256.png'), $pngs[-1])
Write-Host "Pronto: $saida"
