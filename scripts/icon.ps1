Add-Type -AssemblyName PresentationCore,WindowsBase
$visual = [System.Windows.Media.DrawingVisual]::new()
$dc = $visual.RenderOpen()
Add-Type -Path (Join-Path $PSScriptRoot '..\src\RiceBowl.cs') -ReferencedAssemblies WindowsBase,PresentationCore
[Pulse.RiceBowl]::Draw($dc,16,16,31.75,0)
$dc.Close()
$ico = [System.IO.BinaryWriter]::new([System.IO.File]::Create((Join-Path $PSScriptRoot '..\src\pulse.ico')))
try {
    $sizes = @(16,24,32,48,64,128)
    $ico.Write([int16]0)
    $ico.Write([int16]1)
    $ico.Write([int16]$sizes.Length)
    $offset=6+16*$sizes.Length
    $images = [System.IO.MemoryStream]::new()
    foreach ($size in $sizes) {
        $bitmap = [System.Windows.Media.Imaging.RenderTargetBitmap]::new($size,$size,$size*3,$size*3,[System.Windows.Media.PixelFormats]::Pbgra32)
        $bitmap.Render($visual)
        $png = [System.Windows.Media.Imaging.PngBitmapEncoder]::new()
        $png.Frames.Add([System.Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
        $before = $images.Length
        $png.Save($images)
        $ico.Write([byte]$size)
        $ico.Write([byte]$size)
        $ico.Write([int16]0)
        $ico.Write([int16]1)
        $ico.Write([int16]32)
        $ico.Write([int]($images.Length-$before))
        $ico.Write([int]($offset+$before))
    }
    $ico.Write($images.ToArray())
} finally { $ico.Dispose() }


