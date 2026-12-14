param([string]$ReleaseName='0.3.1-rc2')
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression
$taskRoot=Split-Path -Parent $PSScriptRoot
if($ReleaseName -notmatch '^\d+\.\d+\.\d+-rc\d+$'){throw 'Publication hold: use an RC until upstream GPL/AGPL notices are clarified.'}
$release=Join-Path $taskRoot "dist/$ReleaseName"
if(Test-Path -LiteralPath $release) {throw 'Release already exists. Use a new ReleaseName.'}
$binary=Join-Path $release 'Brio-PortraitLight'
New-Item -ItemType Directory -Path $binary -Force | Out-Null
$output=Join-Path $taskRoot 'research/Brio/Brio/bin/Release'
$metadata=Get-Content (Join-Path $output 'Brio.json') -Raw | ConvertFrom-Json
if($metadata.Name -notlike "*$ReleaseName*"){throw 'Build output identity does not match release.'}
Get-ChildItem -LiteralPath $output -File | Where-Object {$_.Extension -in @('.dll','.pdb','.json','.xml')} | Copy-Item -Destination $binary
Copy-Item -LiteralPath (Join-Path $output 'runtimes') -Destination $binary -Recurse
$rootFiles=@('README.md','LICENSE','NOTICE.md','CREDITS.md','BRIO-CONTRIBUTORS.txt','THIRD-PARTY-NOTICES.md','DEPENDENCIES.json','SOURCE.md','RELEASE-NOTES.md','RELEASE-PROVENANCE.json','ASSET-PROVENANCE.json','BINARY-INVENTORY.json','PRIVACY.md')
foreach($name in $rootFiles){Copy-Item -LiteralPath (Join-Path $taskRoot $name) -Destination $binary}
Copy-Item -LiteralPath (Join-Path $taskRoot 'LICENSES') -Destination $binary -Recurse
$publicDocs=@('PHOTO-RECIPES-0.3.0.md','AUTO-COLOR-0.2.0.md','CAMERA-SELECTION-0.2.1.md','CLOSEUP-SAMPLING-0.2.3.md','COLOR-ENCODING-FIX-0.2.2.md','RUNTIME-TEST.md','RELEASE-AUDIT-0.3.1-rc2.md')
New-Item -ItemType Directory (Join-Path $binary 'docs') -Force | Out-Null
foreach($name in $publicDocs){Copy-Item -LiteralPath (Join-Path $taskRoot ('docs/'+$name)) -Destination (Join-Path $binary 'docs')}
Copy-Item -LiteralPath (Join-Path $taskRoot 'research/Brio/Acknowledgements.md') -Destination $binary
Copy-Item -LiteralPath (Join-Path $taskRoot 'research/Brio/Libs/Brio API/LICENSE') -Destination (Join-Path $binary 'Brio.API.LICENSE')
$payload=Get-ChildItem -LiteralPath $binary -File -Recurse | ForEach-Object {
    [ordered]@{path=[IO.Path]::GetRelativePath($binary,$_.FullName).Replace('\','/');sha256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash;bytes=$_.Length}
}
$payload | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $release 'payload-sha256.json') -Encoding utf8
[IO.Compression.ZipFile]::CreateFromDirectory($binary,(Join-Path $release "Brio-PortraitLight-$ReleaseName.zip"))
$sourceZip=Join-Path $release "PortraitLight-source-$ReleaseName.zip"
$archive=[IO.Compression.ZipFile]::Open($sourceZip,[IO.Compression.ZipArchiveMode]::Create)
try {
    $paths=@('src','tests','scripts','LICENSES','third-party-source','dependency-packages') | ForEach-Object {Join-Path $taskRoot $_}
    $files=@(& rg --files --hidden --no-ignore -g '!**/.git/**' -g '!**/bin/**' -g '!**/obj/**' @paths)
    $upstreamRoot=Join-Path $taskRoot 'research/Brio'
    $apiRoot=Join-Path $upstreamRoot 'Libs/Brio API'
    if(Test-Path -LiteralPath (Join-Path $upstreamRoot '.git')){
        $tracked=@(& git -C $upstreamRoot -c core.quotepath=false ls-files)
        if($LASTEXITCODE -ne 0){throw 'Brio source inventory failed.'}
        $apiTracked=@(& git -C $apiRoot -c core.quotepath=false ls-files)
        if($LASTEXITCODE -ne 0){throw 'Brio.API source inventory failed.'}
        $files+=@($tracked | ForEach-Object {Join-Path $upstreamRoot $_} | Where-Object {Test-Path -LiteralPath $_ -PathType Leaf})
        $files+=@($apiTracked | ForEach-Object {Join-Path $apiRoot $_})
    }else{
        $files+=@(Get-ChildItem -LiteralPath $upstreamRoot -File -Recurse | Where-Object {$_.FullName -notmatch '[\\/](bin|obj|\.git)[\\/]'} | Select-Object -ExpandProperty FullName)
    }
    $files+=@(Get-ChildItem -LiteralPath $upstreamRoot -Filter packages.lock.json -File -Recurse | Where-Object {$_.FullName -notmatch '[\\/](bin|obj)[\\/]'} | Select-Object -ExpandProperty FullName)
    $files+=@($rootFiles+@('Directory.Build.props','NuGet.config','.gitignore') | ForEach-Object {Join-Path $taskRoot $_})
    $files+=@($publicDocs | ForEach-Object {Join-Path $taskRoot ('docs/'+$_)})
    $files=@($files | Sort-Object -Unique)
    $sourceRows=@()
    foreach($file in $files) {
        $entry=[IO.Path]::GetRelativePath($taskRoot,$file).Replace('\','/')
        if($entry -match '(^|/)(\.git|\.build|bin|obj|dist|evidence)(/|$)|\.part$'){throw "Excluded source file: $entry"}
        $sourceRows += [ordered]@{path=$entry;sha256=(Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash;bytes=(Get-Item -LiteralPath $file).Length}
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,$file,$entry,[IO.Compression.CompressionLevel]::Optimal) | Out-Null
    }
    $sourceManifest=Join-Path $release 'source-sha256.json'
    $sourceRows | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $sourceManifest -Encoding utf8
    [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,$sourceManifest,'source-sha256.json') | Out-Null
} finally {$archive.Dispose()}
foreach($name in @('RELEASE-NOTES.md','SOURCE.md','NOTICE.md')){Copy-Item -LiteralPath (Join-Path $taskRoot $name) -Destination $release}
[ordered]@{version=$ReleaseName;publicPublicationReady=$false;publicationHold='Upstream GPLv3 root versus AGPLv3 source footer requires clarification.';buildVerified=$true;runtimeVerified=$false;sourceRebuildVerified=$false;archiveVerified=$false;payloadFiles=@($payload).Count;sourceFiles=$sourceRows.Count} | ConvertTo-Json | Set-Content (Join-Path $release 'RELEASE-STATUS.json') -Encoding utf8
Get-ChildItem -LiteralPath $release -File | Where-Object {$_.Name -ne 'SHA256SUMS.txt'} | Sort-Object Name | ForEach-Object {"$((Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant())  $($_.Name)"} | Set-Content (Join-Path $release 'SHA256SUMS.txt')
Write-Host "Prepared ${ReleaseName}: $(@($payload).Count) payload files; $($sourceRows.Count) source files."

