# Run from PowerShell with the .NET 10 SDK, Python 3.10+ and rcodesign.
# Keep the checked Windows binary separate from the user's running widget.
param(
    [string]$Staging = (Join-Path ([IO.Path]::GetTempPath()) ("DaFeiYu-" + [guid]::NewGuid().ToString("N"))),
    [string]$Windows = (Join-Path $PSScriptRoot "..\artifacts\windows\DaFeiYu.exe"),
    [string]$OutDir = "release",
    [string]$SignTool = "rcodesign"
)
$ErrorActionPreference = "Stop"
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    $build = [IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($Staging)).FullName
    $app = (Resolve-Path -LiteralPath $Windows).Path
    [void](& (Join-Path $PSScriptRoot 'windows-deps.ps1'))
    # A RID-specific publish adds runtime and linker entries to its lock.
    # Start from the checked dependency versions and leave the source lock intact.
    & dotnet restore desktop/DaFeiYu.csproj --locked-mode --nologo
    if ($LASTEXITCODE) { throw "Desktop dependency lock mismatch" }
    foreach ($rid in @("linux-x64", "linux-arm64", "osx-arm64", "osx-x64")) {
        $lock = Join-Path $build "$rid.lock.json"
        Copy-Item -LiteralPath 'desktop/packages.lock.json' -Destination $lock -Force
        $flags = @("-c", "Release", "-r", $rid, "--self-contained", "true", "-p:DebugType=None",
                   "-p:DebugSymbols=false", "-p:PublishTrimmed=false", "-p:NuGetLockFilePath=$lock", "--nologo")
        $output = Join-Path $build "publish/$rid"
        if ($rid.StartsWith("osx-")) {
            $output = Join-Path $build "single/$rid"
            $flags += @("-p:PublishSingleFile=true", "-p:IncludeNativeLibrariesForSelfExtract=false")
        }
        & dotnet publish desktop/DaFeiYu.csproj @flags -o $output
        if ($LASTEXITCODE) { throw "Failed to publish $rid" }
    }
    & python scripts/pack-desktop.py --windows $app --build $build --sign-tool $SignTool --out $OutDir
    if ($LASTEXITCODE) { throw "Packaging or release verification failed" }
    Write-Output "Release packages in $((Resolve-Path -LiteralPath $OutDir).Path)"
} finally { Pop-Location }
