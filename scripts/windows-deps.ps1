# Keep third-party binaries out of the source tree. Restore the exact graph
# from NuGet and embed only the runtime files used by the WPF host.
$ErrorActionPreference='Stop'
$project=Join-Path $PSScriptRoot '..\src\agent-libs\MeterPackages.csproj'
& dotnet build $project -c Release --nologo -p:RestoreLockedMode=true | Out-Host
if($LASTEXITCODE){throw 'Cannot restore the locked Windows dependencies. Install the .NET 10 SDK and check access to NuGet.'}
$lib=Join-Path (Split-Path $project -Parent) 'bin\Release\net48'
foreach($name in @(
    'Microsoft.Bcl.AsyncInterfaces','System.Buffers','System.IO.Pipelines','System.Memory',
    'System.Numerics.Vectors','System.Runtime.CompilerServices.Unsafe','System.Text.Encodings.Web',
    'System.Text.Json','System.Threading.Tasks.Extensions','ZstdSharp','NVorbis'
)){
    $file=Get-Item -LiteralPath (Join-Path $lib ($name+'.dll'))
    if($name -in 'System.Text.Json','System.Memory','ZstdSharp','NVorbis'){"/r:$($file.FullName)"}
    "/resource:$($file.FullName),meter.$($file.Name)"
}
