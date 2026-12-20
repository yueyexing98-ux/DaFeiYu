param([switch]$CheckInstalledMiniMax)
$ErrorActionPreference='Stop'
$root=Join-Path ([IO.Path]::GetTempPath()) ("DaFeiYu-interop-"+[guid]::NewGuid().ToString("N"))
$previous=$env:DAFEIYU_USAGE_DIR
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    [void][IO.Directory]::CreateDirectory($root)
    $env:DAFEIYU_USAGE_DIR=Join-Path $root '.dafeiyu\usage'
    $fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $target=Join-Path $root 'MeterInterop.exe'
    $params=@('/nologo','/optimize+','/codepage:65001','/r:System.Web.Extensions.dll',"/out:$target")
    $params+=@(& (Join-Path $PSScriptRoot '..\scripts\windows-deps.ps1'))
    & "$fx\csc.exe" @params tests\MeterInterop.cs src\Usage.cs src\AgentUsage.cs src\UsageDiscovery.cs src\SourceLog.cs
    if($LASTEXITCODE){throw 'Compile failed'}
    @'
from integrations.dafeiyu import record
record("Ocean","private-response-17",300,25,cached_tokens=40)
try:
    record("Ocean","id",1,2,cached_tokens=2)
except ValueError:
    pass
else:
    raise AssertionError("bad cache count")
'@ | python -B -
    if($LASTEXITCODE){throw 'Python integration failed'}
    @'
import {record} from "./integrations/dafeiyu.mjs";
record("Ocean","private-response-17",300,25,{cachedTokens:40});
record("Pet Lab","private-response-18",7,5);
let threw = false;
try {record("Pet Lab","id",3,-24)} catch {threw = true}
if(!threw)throw Error("negative usage accepted");
'@ | node --input-type=module -
    if($LASTEXITCODE){throw 'Node integration failed'}
    if(Get-ChildItem -LiteralPath $env:DAFEIYU_USAGE_DIR -File | Select-String -SimpleMatch 'private-response-'){throw 'Stored raw ID'}
    & $target $root
    if($LASTEXITCODE){throw 'Bridge test failed'}
    if($CheckInstalledMiniMax){
        & $target --check-installed-minimax
        if($LASTEXITCODE){throw 'Optional MiniMax test failed'}
    }
} finally {
    $env:DAFEIYU_USAGE_DIR=$previous
    Pop-Location
}
