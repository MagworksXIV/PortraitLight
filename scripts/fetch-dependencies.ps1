# The GitHub repository leaves out dependency-packages/ to stay small; each release's source archive includes it.
# This downloads the same packages from nuget.org and checks every file against scripts/dependency-packages.sha256,
# so the build uses exactly the bytes the release was built with.
$ErrorActionPreference='Stop'
$taskRoot=Split-Path -Parent $PSScriptRoot
$folder=Join-Path $taskRoot 'dependency-packages'
New-Item -ItemType Directory $folder -Force | Out-Null
foreach($line in Get-Content -LiteralPath (Join-Path $PSScriptRoot 'dependency-packages.sha256')){
    if(!$line.Trim()){continue}
    $hash,$file=$line -split '\s+',2
    $target=Join-Path $folder $file
    if((Test-Path -LiteralPath $target) -and (Get-FileHash -LiteralPath $target).Hash -eq $hash){continue}
    $parts=$file.Substring(0,$file.Length-6).Split('.')
    $first=[Array]::FindIndex($parts,[Predicate[string]]{param($p) $p -match '^\d+$'})
    if($first -lt 1){throw "Cannot read package name: $file"}
    $id=$parts[0..($first-1)] -join '.'; $version=$parts[$first..($parts.Length-1)] -join '.'
    $partial="$target.part"
    Invoke-WebRequest -Uri "https://api.nuget.org/v3-flatcontainer/$id/$version/$id.$version.nupkg" -OutFile $partial
    if((Get-FileHash -LiteralPath $partial).Hash -ne $hash){Remove-Item -LiteralPath $partial; throw "Downloaded package does not match the release: $file"}
    Move-Item -LiteralPath $partial $target -Force
    Write-Host "Fetched $file"
}
