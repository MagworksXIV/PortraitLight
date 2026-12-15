param(
    [Parameter(Mandatory=$true)][string]$Dotnet,
    [Parameter(Mandatory=$true)][string]$DalamudPath,
    [switch]$Restore,
    [switch]$UpdateLockFiles
)
$ErrorActionPreference='Stop'
$taskRoot=Split-Path -Parent $PSScriptRoot
$env:DOTNET_CLI_HOME=Join-Path $taskRoot '.build/cli'
$env:NUGET_PACKAGES=Join-Path $taskRoot '.build/packages'
$env:DALAMUD_HOME=$DalamudPath
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE='false'
if (!(Test-Path -LiteralPath (Join-Path $DalamudPath 'Dalamud.dll'))) {throw 'Dalamud.dll is missing.'}
$project=Join-Path $taskRoot 'research/Brio/Brio/Brio.csproj'
if($Restore -and !(Test-Path -LiteralPath (Join-Path $taskRoot 'dependency-packages'))) {
    Write-Host 'dependency-packages/ is missing (the GitHub repository leaves it out); fetching the release packages from nuget.org.'
    & (Join-Path $PSScriptRoot 'fetch-dependencies.ps1')
}
if($Restore) {
    $lockMode=if($UpdateLockFiles){'--use-lock-file'}else{'--locked-mode'}
    & $Dotnet restore $project --configfile (Join-Path $taskRoot 'NuGet.config') $lockMode --disable-parallel -m:1
    if($LASTEXITCODE -ne 0) {throw 'Dependency restore failed.'}
}
& $Dotnet build $project -c Release --no-restore --disable-build-servers -m:1
if($LASTEXITCODE -ne 0) {throw 'Build failed.'}
if($Restore) {
    & $Dotnet restore (Join-Path $taskRoot 'tests/PortraitLight.Checks') --configfile (Join-Path $taskRoot 'NuGet.config') $lockMode --disable-parallel -m:1
    if($LASTEXITCODE -ne 0) {throw 'Check dependency restore failed.'}
}
& $Dotnet run --project (Join-Path $taskRoot 'tests/PortraitLight.Checks') -c Release --no-restore
if($LASTEXITCODE -ne 0) {throw 'Placement checks failed.'}
