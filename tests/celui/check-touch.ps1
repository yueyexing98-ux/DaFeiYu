# Build the audit and inspect the animation renderer without touching any game data.
param([string]$Exe=(Join-Path $PSScriptRoot '..\..\artifacts\verify\Preview.exe'),
      [string]$Output=(Join-Path $PSScriptRoot '..\..\artifacts\verify\touch.csv'))
$ErrorActionPreference='Stop'
$fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$dir=[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName([IO.Path]::GetFullPath($Output))).FullName
$audit=Join-Path $dir 'CheckTouch.exe'
$source=Join-Path $PSScriptRoot 'CheckTouch.cs'
& "$fx\csc.exe" /nologo /optimize+ /codepage:65001 "/r:$fx\WPF\WindowsBase.dll" "/r:$fx\WPF\PresentationCore.dll" "/r:$fx\WPF\PresentationFramework.dll" /r:System.Xaml.dll "/out:$audit" $source
if($LASTEXITCODE){throw 'Build touch audit'}
& $audit (Resolve-Path -LiteralPath $Exe).Path ($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output))
if($LASTEXITCODE){throw 'Touch audit failed'}
