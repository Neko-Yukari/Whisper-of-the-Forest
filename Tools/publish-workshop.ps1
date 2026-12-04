# Publishes Whisper of the Forest to Steam Workshop via the native Steamworks ISteamUGC API
# (using the running desktop Steam client and RimWorld 1.7's shipped Steamworks.NET + steam_api64.dll).
# ASCII-only source so Windows PowerShell 5.1 and pwsh 7 parse it identically.
[CmdletBinding()]
param(
    [string]$ChangeNote = '',
    [ValidateSet('preserve', 'public', 'friends', 'private', 'unlisted')]
    [string]$Visibility = 'preserve',
    [switch]$DryRun,
    [switch]$SkipPack,
    [switch]$SkipTests,
    [switch]$Zip,
    [switch]$UpdateTitle,
    [switch]$UpdateDescription,
    [switch]$SkipPreview,
    [switch]$SkipTags,
    [string]$PackageDir = (Join-Path (Split-Path -Parent $PSScriptRoot) (Join-Path 'Dist' 'Whisper-of-the-Forest')),
    [string]$GameRoot = 'E:\SteamLibrary\steamapps\common\RimWorld'
)

$ErrorActionPreference = 'Stop'
$RepoRoot = Split-Path -Parent $PSScriptRoot
$ModdevRoot = Split-Path -Parent $RepoRoot
$Dotnet = Join-Path $ModdevRoot 'tools/dotnet/dotnet.exe'

if (-not (Test-Path -LiteralPath $Dotnet)) {
    throw "Repo-local .NET SDK not found: $Dotnet (the same SDK Tools/build.ps1 uses)"
}

if (-not $SkipPack) {
    $packScript = Join-Path $PSScriptRoot 'pack-release.ps1'
    $packArgs = @('-NoProfile', '-File', $packScript, '-OutDir', $PackageDir)
    if ($SkipTests) { $packArgs += '-SkipTests' }
    if ($Zip) { $packArgs += '-Zip' }
    & pwsh @packArgs
    if ($LASTEXITCODE -ne 0) {
        throw "pack-release.ps1 failed with exit code $LASTEXITCODE"
    }
}

$env:DOTNET_CLI_HOME = Join-Path $ModdevRoot 'tools/dotnet-home'
$env:DOTNET_NOLOGO = '1'
$env:DOTNET_MULTILEVEL_LOOKUP = '0'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'

$uploaderProj = Join-Path $PSScriptRoot 'WorkshopUploader/WorkshopUploader.csproj'
$repoPubIdPath = Join-Path $RepoRoot 'About/PublishedFileId.txt'

Write-Host '== Steamworks UGC publish =='
$runArgs = @(
    'run', '--project', $uploaderProj, '-c', 'Release',
    "-p:GameRoot=$GameRoot",
    '--',
    '--package', $PackageDir,
    '--game-root', $GameRoot,
    '--write-id-to', $repoPubIdPath,
    '--visibility', $Visibility
)
if (-not [string]::IsNullOrWhiteSpace($ChangeNote)) {
    $runArgs += @('--change-note', $ChangeNote)
}
if ($DryRun) { $runArgs += '--dry-run' }
if ($UpdateTitle) { $runArgs += '--update-title' }
if ($UpdateDescription) { $runArgs += '--update-description' }
if ($SkipPreview) { $runArgs += '--skip-preview' }
if ($SkipTags) { $runArgs += '--skip-tags' }

& $Dotnet @runArgs
exit $LASTEXITCODE
