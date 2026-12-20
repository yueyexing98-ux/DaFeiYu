param([switch]$Verify,[string]$Output=(Join-Path $PSScriptRoot '..\artifacts\windows\DaFeiYu.exe'),
      [string]$TestDir=(Join-Path $PSScriptRoot '..\artifacts\verify'))
$ErrorActionPreference='Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    $fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $compiler=Join-Path $fx 'csc.exe'
    $flags=@('/nologo','/optimize+','/codepage:65001','/r:System.Web.Extensions.dll')
    $refs=@("/r:$fx\WPF\WindowsBase.dll","/r:$fx\WPF\PresentationCore.dll","/r:$fx\WPF\PresentationFramework.dll",'/r:System.Xaml.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll')
    $refs+='/win32icon:src\pulse.ico'
    $refs+='/resource:src\pulse.ico,pulse.ico'
    $refs+=@(& (Join-Path $PSScriptRoot 'windows-deps.ps1'))
    $refs+='/resource:src\whale\LICENSE,whale-license'
    $refs+='/resource:src\whale\ASSET_LICENSE.md,whale-attribution'
    $refs+='/resource:src\fish\SOURCES.md,fish-sources'
    $refs+='/resource:src\audio\NVorbis-LICENSE.txt,NVorbis-license'
    $refs+='/resource:src\audio\CREDITS.md,audio-credits'
    $refs+='/resource:src\audio\harbor.ogg,harbor.ogg'
    foreach($clip in Get-ChildItem -LiteralPath 'src\audio\foley' -Filter '*.wav' -File){
        $refs+="/resource:$($clip.FullName),foley.$($clip.Name)"
    }
    $refs+='/resource:src\home\ports\harbor.png,harbor'
    # The layers use the same Blender camera, and ship within the executable.
    foreach($name in 'launch','yacht','liner'){
        $file="src\home\ports\$name.png"
        $mask="src\home\ports\$name-sun.png"
        if(!(Test-Path -LiteralPath $mask -PathType Leaf)){throw "Missing sun pass $mask"}
        $refs+="/resource:$mask,sun-$name"
        if(!(Test-Path -LiteralPath $file -PathType Leaf)){throw "Missing cabin plate $file"}
        $refs+="/resource:$file,room-$name"
    }
    foreach($name in 'fittings','tokens','ships'){
        $file="src\ui\cel\$name.png"
        if(!(Test-Path -LiteralPath $file -PathType Leaf)){throw "Missing UI plate $file"}
        $refs+="/resource:$file,ui-$name"
    }
    foreach($i in 0..5) {
        $sheet="src\fish\shoal\sheet-$i.png"
        if(!(Test-Path -LiteralPath $sheet -PathType Leaf)){throw "Missing fish plate $i"}
        $refs+="/resource:$sheet,shoal-$i"
    }
    $sources=@(Get-ChildItem -LiteralPath src -File -Filter '*.cs' | Sort-Object Name | ForEach-Object FullName)
    $Output=[IO.Path]::GetFullPath($Output)
    [void][IO.Directory]::CreateDirectory((Split-Path $Output -Parent))
    & $compiler @flags @refs /target:winexe /main:Pulse.Launcher "/out:$Output" @sources
    if($LASTEXITCODE){throw 'Widget build failed'}
    if($Verify){
        $checkRoot=[IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($TestDir)).FullName
        $check=Join-Path $checkRoot 'Check.exe'
        $preview=Join-Path $checkRoot 'Preview.exe'
        & $compiler @flags "/out:$check" src\Usage.cs src\Fishery.cs src\Measurements.cs src\Rigging.cs src\Fleet.cs tests\Check.cs
        if($LASTEXITCODE){throw 'Test build failed'}
        & $check
        if($LASTEXITCODE){throw 'Usage checks failed'}
        $checks=@('Preview','SourceCheck','CabinCheck','RoomCheck','PassageCheck','FishingTiming',
                  'PartCheck','FleetCheck','MotionCheck','JointCheck','UiCheck','Showreel','AudioProof') |
            ForEach-Object { "tests\$_.cs" }
        & $compiler @flags @refs /target:winexe /define:VERIFY /main:Pulse.Program "/out:$preview" @sources @checks
        if($LASTEXITCODE){throw 'Test renderer build failed'}
        foreach($mode in @('--preview','--motion-check','--audio-check')){
            $test=Start-Process -FilePath $preview -ArgumentList $mode -WorkingDirectory $checkRoot -WindowStyle Hidden -Wait -PassThru
            if($test.ExitCode){Get-Content (Join-Path $checkRoot 'tests\error.log');throw "Render failed $mode"}
            Write-Output "PASS $mode"
        }
    }
} finally {Pop-Location}

