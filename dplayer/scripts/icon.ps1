Add-Type -AssemblyName System.Drawing
$b = New-Object System.Drawing.Bitmap 64,64
$g = [System.Drawing.Graphics]::FromImage($b)
$g.SmoothingMode = 'AntiAlias'
$g.Clear([System.Drawing.Color]::Transparent)
$blue = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(33,137,230))
$shape = New-Object System.Drawing.Drawing2D.GraphicsPath
$shape.AddArc(3,3,12,12,180,90)
$shape.AddArc(49,3,12,12,270,90)
$shape.AddArc(49,49,12,12,0,90)
$shape.AddArc(3,49,12,12,90,90)
$shape.CloseFigure()
$g.FillPath($blue,$shape)
$shape.Dispose()
$points = [System.Drawing.Point[]]@([System.Drawing.Point]::new(24,17),[System.Drawing.Point]::new(49,32),[System.Drawing.Point]::new(24,47))
$g.FillPolygon([System.Drawing.Brushes]::White,$points)
$ms=New-Object System.IO.MemoryStream
$b.Save($ms,[System.Drawing.Imaging.ImageFormat]::Png)
$png=$ms.ToArray()
$fs=[System.IO.File]::Create((Join-Path $PWD 'dplayer/src/DPlayer.ico'))
$w=New-Object System.IO.BinaryWriter $fs
$w.Write([uint16]0);$w.Write([uint16]1);$w.Write([uint16]1)
$w.Write([byte]64);$w.Write([byte]64);$w.Write([byte]0);$w.Write([byte]0)
$w.Write([uint16]1);$w.Write([uint16]32);$w.Write([uint32]$png.Length);$w.Write([uint32]22);$w.Write($png)
$w.Dispose();$ms.Dispose();$g.Dispose();$b.Dispose();$blue.Dispose()

# Use matching artwork in the installer.
$dir = Join-Path $PWD 'dplayer/out/branding'
New-Item -ItemType Directory -Force $dir | Out-Null
foreach ($spec in @(@{W=164;H=314;Name='wizard.bmp'},@{W=55;H=55;Name='wizard-small.bmp'})) {
  $canvas = New-Object System.Drawing.Bitmap ($spec.W),($spec.H)
  $draw = [System.Drawing.Graphics]::FromImage($canvas)
  $draw.SmoothingMode = 'AntiAlias'
  $draw.Clear([System.Drawing.Color]::FromArgb(27,35,48))
  $brush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(33,137,230))
  $s = [int]([Math]::Min($spec.W,$spec.H)*0.7)
  $x = [int](($spec.W-$s)/2); $y = [int](($spec.H-$s)/2)
  $draw.FillEllipse($brush,$x,$y,$s,$s)
  $pts = [System.Drawing.Point[]]@([System.Drawing.Point]::new([int]($x+$s*0.36),[int]($y+$s*0.25)),[System.Drawing.Point]::new([int]($x+$s*0.76),[int]($y+$s*0.5)),[System.Drawing.Point]::new([int]($x+$s*0.36),[int]($y+$s*0.75)))
  $draw.FillPolygon([System.Drawing.Brushes]::White,$pts)
  $canvas.Save((Join-Path $dir $spec.Name),[System.Drawing.Imaging.ImageFormat]::Bmp)
  $brush.Dispose();$draw.Dispose();$canvas.Dispose()
}
