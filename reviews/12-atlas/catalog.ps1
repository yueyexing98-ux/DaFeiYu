param([string]$Exe=(Join-Path $PSScriptRoot '..\..\artifacts\windows\DaFeiYu.exe'),
      [string]$Output=(Join-Path $PSScriptRoot '..\..\artifacts\atlas'))
$ErrorActionPreference='Stop'
[void][IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($Output))
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
$asm=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes((Resolve-Path -LiteralPath $Exe).ProviderPath))
$fish=$asm.GetType("Pulse.Fishery")
$ft=$asm.GetType("Pulse.Face")
$flags=[Reflection.BindingFlags]'Public,NonPublic,Static'
$names=$fish.GetField('Species',$flags).GetValue($null)
$rank=$fish.GetField('Rank',$flags).GetValue($null)
$grades=$fish.GetField('RankNames',$flags).GetValue($null)
$art=$ft.GetMethod('FishArt',$flags)
$colors=$ft.GetField('tones',$flags).GetValue($null)
$font=[Windows.Media.FontFamily]::new('YouYuan, Microsoft YaHei UI')
$normal=[Windows.Media.Typeface]::new($font,[Windows.FontStyles]::Normal,[Windows.FontWeights]::Normal,[Windows.FontStretches]::Normal)
$bold=[Windows.Media.Typeface]::new($font,[Windows.FontStyles]::Normal,[Windows.FontWeights]::Bold,[Windows.FontStretches]::Normal)
function Ink($code){$brush=[Windows.Media.SolidColorBrush]::new([Windows.Media.ColorConverter]::ConvertFromString('#'+$code));$brush.Freeze();$brush}
function Caption($label,$x,$y,$size,$color,$face=$normal,$align=0){
    $t=[Windows.Media.FormattedText]::new([string]$label,[Globalization.CultureInfo]::GetCultureInfo('zh-CN'),[Windows.FlowDirection]::LeftToRight,$face,[double]$size,[Windows.Media.Brushes]::White,[double]2)
    $t.SetFontSize([double]$size)
    $dc.DrawGeometry((Ink $color),$null,$t.BuildGeometry([Windows.Point]::new(($x-$align*$t.Width),($y-$t.Height/2))))
}
function Draw-Box($x,$y,$w,$h,$color,$r=0){$dc.DrawRoundedRectangle((Ink $color),$null,[Windows.Rect]::new($x,$y,$w,$h),$r,$r)}
foreach($cetacean in $false,$true){
    $cols=if($cetacean){4}else{6}
    $rows=if($cetacean){2}else{12}
    $w=1388;$h=if($cetacean){538}else{1950}
    $vb=[Windows.Media.DrawingVisual]::new()
    [Windows.Media.RenderOptions]::SetBitmapScalingMode($vb,[Windows.Media.BitmapScalingMode]::HighQuality)
    $dc=$vb.RenderOpen()
    Draw-Box 0 0 $w $h F7F0E2
    Draw-Box 32 26 7 52 478381 3
    Caption '大肥鱼的航海图鉴' 55 50 35 243649 $bold
    $header=if($cetacean){'鲸类    08'}else{'海上生灵    68'}
    Caption $header 1350 50 25 326264 $bold 1
    if(!$cetacean){
        for($i=0;$i -lt 5;$i++){
            $x=644+100*$i
            Draw-Box $x 37 83 27 @('E3E6E1','D5EBE0','CFE4EE','EFDDEB','F6DEB2')[$i] 10
            Caption $grades[$i] ($x+41.5) 50 17 $colors[$i] $bold .5
        }
    }
    for($i=0;$i -lt $names.Length;$i++){
        if($cetacean -and $i -lt 60){continue}
        $n=if($i -ge 60){$i-60}else{$i}
        $cols=if($i -ge 60){4}else{6}
        $dx=1326/$cols
        $dy=if($cetacean){211}else{if($i -ge 60){178}else{148}}
        $x=31+($n%$cols)*$dx
        $y=96+[Math]::Floor($n/$cols)*$dy
        if($i -ge 60 -and !$cetacean){$y+=1498}
        Draw-Box $x $y ($dx-7) ($dy-7) $(if($i -ge 60){'E3EEEC'}else{'FFFCF3'}) 14
        $image=$art.Invoke($null,@([int]$i))
        $iw=if($cetacean){274}else{if($i -ge 60){219}else{164}}
        $ih=$iw*.6
        $mid=$x+($dx-7)/2
        $dc.DrawImage($image,[Windows.Rect]::new(($mid-$iw*.5),($y+($dy-34-$ih)/2),$iw,$ih))
        Caption $names[$i] $mid ($y+$dy-28) $(if($cetacean){24}else{18}) $colors[$rank[$i]] $bold .5
        Caption ('{0:00}' -f ($i+1)) ($x+12) ($y+17) 13 869598 $normal
    }
    $dc.Close()
    $image=[Windows.Media.Imaging.RenderTargetBitmap]::new($w,$h,96,96,[Windows.Media.PixelFormats]::Pbgra32)
    $image.Render($vb)
    $encoder=[Windows.Media.Imaging.PngBitmapEncoder]::new()
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($image))
    $file=[IO.File]::Create((Join-Path $Output $(if($cetacean){'whales.png'}else{'atlas.png'})))
    try{$encoder.Save($file)}finally{$file.Dispose()}
}
