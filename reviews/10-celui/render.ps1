param([ValidateSet('fittings','tokens','ships')][string]$Plate='fittings',[int]$Proof=100)
$ErrorActionPreference='Stop'
$blender=Join-Path $env:ProgramFiles 'Blender Foundation\Blender 5.1\blender.exe'
$dest=Join-Path $PSScriptRoot 'proof'
if($Proof -eq 100){$dest=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\src\ui\cel'))}
$log=Join-Path $PSScriptRoot "$Plate.log"
$proc=Start-Process -FilePath $blender -ArgumentList @('-b','--factory-startup','-t','5','--python-exit-code','4','-P','workshop.py','--',('"'+$dest+'"'),$Proof,$Plate) -WindowStyle Hidden -WorkingDirectory $PSScriptRoot -RedirectStandardOutput $log -RedirectStandardError "$log.err" -PassThru -Wait
Get-Content $log -Tail 9
if($proc.ExitCode){Get-Content "$log.err" -Tail 50;throw 'Blender failed'}
Get-Item -LiteralPath "$dest\$Plate.png" | Select-Object FullName,Length
