# Draw the original app mark at common Windows icon sizes.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$frames=@()
foreach($size in 16,24,32,48,64,128,256){
    $bitmap=[System.Drawing.Bitmap]::new($size,$size)
    $g=[System.Drawing.Graphics]::FromImage($bitmap)
    $g.SmoothingMode='AntiAlias'
    $g.ScaleTransform($size/64.0,$size/64.0)
    function Draw-IconOval($hex,$x,$y,$w,$h){
        $brush=[System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml($hex))
        $g.FillEllipse($brush,[single]$x,[single]$y,[single]$w,[single]$h)
        $brush.Dispose()
    }
    foreach($x in 0,44){Draw-IconOval '#754721' $x 24 20 22;Draw-IconOval '#e5ad55' ($x+3) 27 14 15}
    Draw-IconOval '#754721' 9 8 46 49
    Draw-IconOval '#b57026' 12 10 40 43
    Draw-IconOval '#b57026' 28 3 9 12
    Draw-IconOval '#754721' 17 34 30 27
    foreach($x in 15,30){Draw-IconOval '#ffe29b' $x 20 19 23}
    Draw-IconOval '#ffe29b' 19 33 26 24
    foreach($x in 21,36){Draw-IconOval '#2a2523' $x 26 7 11;Draw-IconOval '#ffffff' ($x+2) 27 3 3}
    Draw-IconOval '#754721' 29 40 6 4
    $pen=[System.Drawing.Pen]::new([System.Drawing.ColorTranslator]::FromHtml('#754721'),2)
    $g.DrawArc($pen,25,42,14,9,10,160)
    $stream=[System.IO.MemoryStream]::new()
    $bitmap.Save($stream,[System.Drawing.Imaging.ImageFormat]::Png)
    $frames+=@([pscustomobject]@{Size=$size;Bytes=$stream.ToArray()})
    $stream.Dispose();$g.Dispose();$bitmap.Dispose();$pen.Dispose()
}
$writer=[System.IO.BinaryWriter]::new([System.IO.File]::Create((Join-Path $PSScriptRoot 'Helper.ico')))
$writer.Write([uint16]0);$writer.Write([uint16]1);$writer.Write([uint16]$frames.Count)
$offset=6+16*$frames.Count
foreach($frame in $frames){
    $writer.Write([byte]($frame.Size%256));$writer.Write([byte]($frame.Size%256))
    $writer.Write([uint16]0);$writer.Write([uint16]1);$writer.Write([uint16]32)
    $writer.Write([int]$frame.Bytes.Length);$writer.Write([int]$offset);$offset+=$frame.Bytes.Length
}
foreach($frame in $frames){$writer.Write([byte[]]$frame.Bytes)}
$writer.Close()
