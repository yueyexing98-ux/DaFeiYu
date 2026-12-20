param([string]$Sheets="0 1 2 3 4 5")
$ErrorActionPreference='Stop'
$program=Join-Path $env:ProgramFiles 'Blender Foundation\Blender 5.1\blender.exe'
$out=if($Sheets -eq 'test'){$PSScriptRoot}else{[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\src\fish\shoal'))}
$log=Join-Path $PSScriptRoot 'render.log'
$flags=@('-b','--factory-startup','-t','6','--python-exit-code','4','-P','sculpt.py','--',('"'+$out+'"'),$Sheets)
$p=Start-Process -FilePath $program -ArgumentList $flags -WorkingDirectory $PSScriptRoot -WindowStyle Hidden -PassThru -Wait -RedirectStandardOutput $log -RedirectStandardError "$log.err"
Get-Content $log -Tail 13
if($p.ExitCode){Get-Content "$log.err" -Tail 32;throw "Render failed"}
Get-ChildItem $out -Filter 'sheet-*.png' | Select-Object Name,Length
