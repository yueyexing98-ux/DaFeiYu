# Save the same alpha sprites the WPF renderer uses. No resize or background.
param([string]$Exe=(Join-Path $PSScriptRoot '..\..\artifacts\windows\DaFeiYu.exe'),
      [string]$Output=(Join-Path $PSScriptRoot '..\..\artifacts\atlas'))
$ErrorActionPreference='Stop'
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework,System.IO.Compression,System.IO.Compression.FileSystem
$exePath=(Resolve-Path -LiteralPath $Exe).Path
$asm=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes($exePath))
$flags=[Reflection.BindingFlags]'Static,Public,NonPublic'
$fish=$asm.GetType('Pulse.Fishery',$true)
$labels=$fish.GetField('Species',$flags).GetValue($null)
$art=$asm.GetType('Pulse.Face',$true).GetMethod('FishArt',$flags)
if($labels.Count -ne 68){throw 'Unexpected catalog size'}
$Output=[IO.Path]::GetFullPath($Output)
$archive=Join-Path $Output 'fish-68.zip'
$dir=Join-Path $Output 'illustrations'
[void][IO.Directory]::CreateDirectory($dir)
$stage=Join-Path $Output ('.art-'+[Guid]::NewGuid().ToString('N')+'.zip')
$zip=[IO.Compression.ZipFile]::Open($stage,[IO.Compression.ZipArchiveMode]::Create,[Text.Encoding]::UTF8)
try {
    for($id=0;$id -lt $labels.Count;$id++){
        $pic=$art.Invoke($null,@($id))
        if(!$pic.IsFrozen -or $pic.PixelWidth -ne 600 -or $pic.PixelHeight -ne 360){throw "Invalid image $id"}
        $name=('{0:00}-{1}.png' -f ($id+1),$labels[$id])
        $path=Join-Path $dir $name
        $codec=[Windows.Media.Imaging.PngBitmapEncoder]::new()
        $codec.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($pic))
        $file=[IO.File]::Create($path)
        try{$codec.Save($file)}finally{$file.Dispose()}
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$path,$name,[IO.Compression.CompressionLevel]::Optimal)
    }
} finally {$zip.Dispose()}
$pack=[IO.Compression.ZipFile]::OpenRead($stage)
function Get-ColorSignature([Windows.Media.Imaging.BitmapSource]$bitmap){
    $converted=[Windows.Media.Imaging.FormatConvertedBitmap]::new($bitmap,[Windows.Media.PixelFormats]::Bgra32,$null,0)
    $pixels=[byte[]]::new($bitmap.PixelHeight*$bitmap.PixelWidth*4)
    $converted.CopyPixels($pixels,$bitmap.PixelWidth*4,0)
    $sha=[Security.Cryptography.SHA256]::Create()
    try{return [Convert]::ToBase64String($sha.ComputeHash($pixels))}finally{$sha.Dispose()}
}
try{
    if($pack.Entries.Count -ne $labels.Count){throw 'Missing entry'}
    for($id=0;$id -lt $labels.Count;$id++){
        $name=('{0:00}-{1}.png' -f ($id+1),$labels[$id])
        $entry=$pack.GetEntry($name)
        $inputStream=$entry.Open()
        # WPF defers non-seekable ZIP streams and hands out a 1px placeholder.
        $buffer=[IO.MemoryStream]::new()
        try{
            $inputStream.CopyTo($buffer)
            $buffer.Position=0
            $img=[Windows.Media.Imaging.BitmapFrame]::Create($buffer,[Windows.Media.Imaging.BitmapCreateOptions]::PreservePixelFormat,[Windows.Media.Imaging.BitmapCacheOption]::OnLoad)
        }finally{$buffer.Dispose();$inputStream.Dispose()}
        if($img.PixelWidth -ne 600 -or $img.PixelHeight -ne 360){throw "Invalid ZIP image $id"}
        $src=$art.Invoke($null,@($id))
        if((Get-ColorSignature $img) -ne (Get-ColorSignature $src)){throw "Sprite pixels changed in export $id"}
    }
}finally{$pack.Dispose()}
if([IO.File]::Exists($archive)){[IO.File]::Replace($stage,$archive,($archive+'.bak'))}else{[IO.File]::Move($stage,$archive)}
"Verified 68 transparent 600 x 360 PNGs against the displayed pixels in $exePath"
Get-Item -LiteralPath $archive | Select-Object Name,Length
