# Windows PowerShell. Tests read the selected release, with a disposable
# window and an isolated ledger and JSONL directory for each scenario.
param([string]$Exe=(Join-Path $PSScriptRoot '..\..\artifacts\windows\DaFeiYu.exe'),
      [string]$OutDir=(Join-Path $PSScriptRoot '..\..\artifacts\ports'),[switch]$Timing,[switch]$NoticeOnly)
$ErrorActionPreference='Stop'
$release=(Resolve-Path -LiteralPath $Exe).Path
$fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler=Join-Path $fx 'csc.exe'
$report=[IO.Path]::GetFullPath($OutDir)
[void][IO.Directory]::CreateDirectory($report)
$flags=@('/nologo','/optimize+','/codepage:65001')
$wpf=@("/r:$fx\WPF\WindowsBase.dll","/r:$fx\WPF\PresentationCore.dll","/r:$fx\WPF\PresentationFramework.dll",'/r:System.Drawing.dll','/r:System.Xaml.dll','/r:System.Windows.Forms.dll')
$harness=Join-Path $report 'LiveWidget.exe'
$sizes=Join-Path $report 'CheckSizes.exe'
$isolated=Join-Path $report 'isolated'
$before=(Get-FileHash -LiteralPath $release).Hash
Push-Location (Join-Path $PSScriptRoot '..\..')
try {
    if(!$NoticeOnly){
        & $compiler @flags /r:System.Web.Extensions.dll "/out:$sizes" src\Usage.cs src\Fishery.cs src\Measurements.cs src\Rigging.cs src\Fleet.cs tests\ports\CheckSizes.cs
        if($LASTEXITCODE){throw 'Measurement test build failed'}
        & $sizes $report $isolated
        if($LASTEXITCODE){throw 'Measurement and migration tests failed'}
    }
    & $compiler @flags @wpf "/out:$harness" tests\ports\DesktopIsolation.cs tests\ports\LiveWidget.cs tests\ports\DeckActions.cs tests\ports\UsageMenu.cs tests\ports\SternCheck.cs tests\ports\StartupCheck.cs
    if($LASTEXITCODE){throw 'Window test build failed'}
    $checks=@('notice','tray','restart','dsh','dsh-hidden','usage','meters','newmodes','serving','cabins','modes','gallery','landings','objects','walking','edges','stern','rain')
    if($NoticeOnly){$checks=@('notice')}
    if($Timing){$checks+='timing'}
    foreach($mode in $checks){
        $lines=& $harness $release $mode $isolated
        if($LASTEXITCODE){throw "Widget test failed ($mode)"}
        $lines | Set-Content -LiteralPath (Join-Path $report "$mode.txt") -Encoding UTF8
        $lines
    }
    if((Get-FileHash -LiteralPath $release).Hash -ne $before){throw 'Executable changed during checks'}
    $before | Set-Content -LiteralPath (Join-Path $report 'release.sha256') -Encoding ASCII
    "Verified $before"
} finally { Pop-Location }
