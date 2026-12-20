# Verify the animation renderer in an isolated actor without launching the widget.
[CmdletBinding()]
param([string]$Exe,[string]$Output)
$ErrorActionPreference='Stop'
if(!$Exe){$Exe=Join-Path $PSScriptRoot '..\artifacts\verify\Preview.exe'}
if(!$Output){$Output=Join-Path $PSScriptRoot '..\artifacts\verify\arms-check.csv'}
$binary=(Resolve-Path -LiteralPath $Exe).ProviderPath
$csv=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
if([IO.Path]::GetExtension($csv) -ne '.csv'){throw 'Use a CSV output file.'}
[void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($csv))
$bin=[IO.Path]::GetDirectoryName($csv)
$check=Join-Path $bin 'CheckSleeves.exe'
$fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
& "$fx\csc.exe" /nologo /optimize+ /codepage:65001 "/r:$fx\WPF\WindowsBase.dll" "/r:$fx\WPF\PresentationCore.dll" "/r:$fx\WPF\PresentationFramework.dll" /r:System.Xaml.dll "/out:$check" (Join-Path $PSScriptRoot 'CheckSleeves.cs')
if($LASTEXITCODE){throw 'Could not build the WPF arm test.'}
& $check $binary $csv
if($LASTEXITCODE){throw "Arm test failed. See $csv"}
"Passed $((Import-Csv -LiteralPath $csv | Measure-Object -Property frames -Sum).Sum) pose samples."
