param(
    [ValidateSet('launch','yacht','liner','harbor','all')][string]$Scene='all',
    [switch]$LightOnly,
    [string]$Blender=(Join-Path $env:ProgramFiles 'Blender Foundation\Blender 5.1\blender.exe'),
    [string]$OutDir=(Join-Path $PSScriptRoot '..\..\src\home\ports'),
    [string]$WorkDir=(Join-Path $PSScriptRoot '..\..\artifacts\cabins')
)
$ErrorActionPreference='Stop'
$dest=[IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($OutDir)).FullName
$work=[IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($WorkDir)).FullName
function Invoke-CabinStage([string]$Id,[string[]]$Options){
    $log=Join-Path $work "$Id.log"
    $flags=@('-b','--factory-startup','-t','6','--python-exit-code','4')+$Options
    $proc=Start-Process -FilePath $Blender -ArgumentList $flags -WindowStyle Hidden -WorkingDirectory $PSScriptRoot -RedirectStandardOutput $log -RedirectStandardError "$log.err" -PassThru -Wait
    if($proc.ExitCode){Get-Content $log -Tail 20;Get-Content "$log.err" -Tail 20;throw "Blender $Id failed"}
    Get-Content $log -Tail 5
}
$stages=if($Scene -eq 'all'){'launch','yacht','liner','harbor'}else{$Scene}
foreach($name in $stages){
    if($name -eq 'harbor'){
        if(!$LightOnly){Invoke-CabinStage $name @('-P','harbor.py','--',('"'+$dest+'"'),'100')}
        continue
    }
    $source=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot "..\08-perspective\$name\$name.py")).Path
    $folder=Join-Path $work $name
    Invoke-CabinStage "$name-mesh" @('-P',('"'+$source+'"'),'--',('"'+$folder+'"'),'100','model-only')
    $file=Join-Path $folder "$name.blend"
    $opts=@(('"'+$file+'"'),'-P','windows.py','--',('"'+$dest+'"'),$name)
    if($LightOnly){$opts+='light'}
    Invoke-CabinStage "$name-window" $opts
}
