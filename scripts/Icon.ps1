Add-Type -AssemblyName System.Drawing
$bmp=[System.Drawing.Bitmap]::new(256,256)
$drawer=[System.Drawing.Graphics]::FromImage($bmp)
$drawer.SmoothingMode='AntiAlias'
$drawer.FillEllipse([Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(22,21,24)),4,4,248,248)
$brush=[Drawing.Drawing2D.LinearGradientBrush]::new([Drawing.Point]::new(40,12),[Drawing.Point]::new(200,244),[Drawing.Color]::PeachPuff,[Drawing.Color]::Coral)
$pen=[Drawing.Pen]::new($brush,17)
$pen.StartCap=$pen.EndCap='Round'
$i=0
foreach($height in 20,48,82,38,19){
 $drawer.DrawLine($pen,56+$i*36,128-$height,56+$i*36,128+$height)
 $i++
}
$data=[IO.MemoryStream]::new()
$bmp.Save($data,[Drawing.Imaging.ImageFormat]::Png)
$stream=[IO.BinaryWriter]::new([IO.File]::Create("$PWD\src\Resonance.ico"))
$stream.Write([byte[]](0,0,1,0,1,0,0,0,0,0,1,0,32,0))
$stream.Write([int]$data.Length)
$stream.Write([int]22)
$stream.Write($data.ToArray())
$stream.Dispose()
$data.Dispose()
$drawer.Dispose()
$bmp.Dispose()
