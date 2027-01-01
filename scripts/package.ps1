param([string]$ReleaseName='0.4.0-rc38')
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression
$taskRoot=Split-Path -Parent $PSScriptRoot
if($ReleaseName -notmatch '^\d+\.\d+\.\d+-rc\d+$'){throw 'Use a release-candidate name such as 0.4.0-rc38 until the owner approves publication.'}
$release=Join-Path $taskRoot "dist/$ReleaseName"
if(Test-Path -LiteralPath $release) {throw 'Release already exists. Use a new ReleaseName.'}
$internalName='PortraitLight'
$binary=Join-Path $release $internalName
New-Item -ItemType Directory -Path $binary -Force | Out-Null
$output=Join-Path $taskRoot 'research/Brio/Brio/bin/Release'
# Dalamud needs the assembly, manifest, InternalName and version to agree.
$metadata=Get-Content (Join-Path $output "$internalName.json") -Raw | ConvertFrom-Json
$assembly=[Reflection.AssemblyName]::GetAssemblyName((Join-Path $output "$internalName.dll"))
$product=(Get-Item (Join-Path $output "$internalName.dll")).VersionInfo.ProductVersion
if($metadata.InternalName -ne $internalName -or $assembly.Name -ne $internalName){throw 'Build output identity does not match the installer identity.'}
if($metadata.AssemblyVersion -ne $assembly.Version.ToString()){throw 'Manifest and assembly versions differ.'}
if($product -ne ($ReleaseName -replace '-rc(\d+)$','-rc.$1')){throw "Build output is $product, not $ReleaseName."}
foreach($stale in 'Brio.dll','Brio.json','runtimes'){if(Test-Path (Join-Path $output $stale)){throw "Stale build output: $stale. Delete research/Brio/Brio/bin and rebuild."}}
Get-ChildItem -LiteralPath $output -File | Where-Object {$_.Extension -in @('.dll','.pdb','.json','.xml')} | Copy-Item -Destination $binary
New-Item -ItemType Directory (Join-Path $binary 'images') -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $taskRoot 'images/icon.png') -Destination (Join-Path $binary 'images')
$rootFiles=@('README.md','LICENSE','NOTICE.md','CREDITS.md','BRIO-CONTRIBUTORS.txt','THIRD-PARTY-NOTICES.md','DEPENDENCIES.json','SOURCE.md','RELEASE-NOTES.md','RELEASE-PROVENANCE.json','ASSET-PROVENANCE.json','BINARY-INVENTORY.json','PRIVACY.md')
foreach($name in $rootFiles){Copy-Item -LiteralPath (Join-Path $taskRoot $name) -Destination $binary}
Copy-Item -LiteralPath (Join-Path $taskRoot 'LICENSES') -Destination $binary -Recurse
$publicDocs=@('PHOTO-RECIPES-0.3.0.md','AUTO-COLOR-0.2.0.md','CAMERA-SELECTION-0.2.1.md','CLOSEUP-SAMPLING-0.2.3.md','COLOR-ENCODING-FIX-0.2.2.md','HEAD-AXES-FIX-0.4.0-rc2.md','REMBRANDT-0.4.0-rc3.md','LIGHTING-STYLES-0.4.0-rc4.md','LIGHT-TEXTURES-0.4.0-rc6.md','CUSTOM-LIGHT-TEXTURES-0.4.0-rc8.md','GLASSWORK-UI-0.4.0-rc10.md','LIGHT-PATTERN-SIZE-0.4.0-rc11.md','GPOSE-EXIT-CRASH-0.4.0-rc11.md','COLUMNS-0.4.0-rc12.md','ACTION-VFX-0.4.0-rc13.md','ACTION-VFX-0.4.0-rc14.md','ACTION-VFX-0.4.0-rc15.md','LAMP-COLOR-0.4.0-rc16.md','LAMP-MOVE-0.4.0-rc17.md','FOCUS-0.4.0-rc18.md','DOUBLE-RIM-0.4.0-rc19.md','BACKDROPS-0.4.0-rc20.md','BACKDROPS-0.4.0-rc21.md','PICTURES-0.4.0-rc21.md','GPOSE-ENTRY-CRASH-0.4.0-rc22.md','SCENERY-PACKS.md','PICTURES-0.4.0-rc24.md','WATER-0.4.0-rc25.md','WATER-0.4.0-rc26.md','PANEL-0.4.0-rc27.md','STYLES-0.4.0-rc28.md','BACKDROPS-0.4.0-rc29.md','BRIGHTNESS-0.4.0-rc30.md','BACKDROPS-0.4.0-rc31.md','LENS-AND-DINOSAURS-0.4.0-rc32.md','OVERLAYS-AND-STICKERS-0.4.0-rc33.md','CAMERA-ANGLES-0.4.0-rc34.md','CAMERA-FIXES-0.4.0-rc35.md','CAMERA-LIGHT-PAIRS-0.4.0-rc36.md','SURROUNDINGS-0.4.0-rc37.md','FRONTIER-THEMES-0.4.0-rc38.md','FRONTIER-SCENERY-0.4.0-rc38.md','RUNTIME-TEST.md','RELEASE-AUDIT-0.4.0-rc1.md')
New-Item -ItemType Directory (Join-Path $binary 'docs') -Force | Out-Null
foreach($name in $publicDocs){Copy-Item -LiteralPath (Join-Path $taskRoot ('docs/'+$name)) -Destination (Join-Path $binary 'docs')}
Copy-Item -LiteralPath (Join-Path $taskRoot 'research/Brio/Acknowledgements.md') -Destination $binary
Copy-Item -LiteralPath (Join-Path $taskRoot 'research/Brio/Libs/Brio API/LICENSE') -Destination (Join-Path $binary 'Brio.API.LICENSE')
$payload=Get-ChildItem -LiteralPath $binary -File -Recurse | ForEach-Object {
    [ordered]@{path=[IO.Path]::GetRelativePath($binary,$_.FullName).Replace('\','/');sha256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash;bytes=$_.Length}
}
$payload | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $release 'payload-sha256.json') -Encoding utf8
[IO.Compression.ZipFile]::CreateFromDirectory($binary,(Join-Path $release "$internalName-$ReleaseName.zip"))
$sourceZip=Join-Path $release "PortraitLight-source-$ReleaseName.zip"
$archive=[IO.Compression.ZipFile]::Open($sourceZip,[IO.Compression.ZipArchiveMode]::Create)
try {
    $paths=@('src','tests','scripts','images','LICENSES','third-party-source','dependency-packages') | ForEach-Object {Join-Path $taskRoot $_}
    $files=@(Get-ChildItem -LiteralPath $paths -File -Recurse -Force | Where-Object {$_.FullName -notmatch '[\\/](bin|obj|\.git)[\\/]'} | Select-Object -ExpandProperty FullName)
    $upstreamRoot=Join-Path $taskRoot 'research/Brio'
    $apiRoot=Join-Path $upstreamRoot 'Libs/Brio API'
    if(Test-Path -LiteralPath (Join-Path $upstreamRoot '.git')){
        $tracked=@(& git -C $upstreamRoot -c core.quotepath=false ls-files --cached --others --exclude-standard)
        if($LASTEXITCODE -ne 0){throw 'Brio source inventory failed.'}
        $apiTracked=@(& git -C $apiRoot -c core.quotepath=false ls-files)
        if($LASTEXITCODE -ne 0){throw 'Brio.API source inventory failed.'}
        $files+=@($tracked | ForEach-Object {Join-Path $upstreamRoot $_} | Where-Object {$_ -notmatch '[\\/](bin|obj)[\\/]'} | Where-Object {Test-Path -LiteralPath $_ -PathType Leaf})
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
[ordered]@{version=$ReleaseName;publicPublicationReady=$false;publicationHold='Owner approval and an in-game test are pending.';buildVerified=$true;runtimeVerified=$false;sourceRebuildVerified=$false;archiveVerified=$false;payloadFiles=@($payload).Count;sourceFiles=$sourceRows.Count} | ConvertTo-Json | Set-Content (Join-Path $release 'RELEASE-STATUS.json') -Encoding utf8
Get-ChildItem -LiteralPath $release -File | Where-Object {$_.Name -ne 'SHA256SUMS.txt'} | Sort-Object Name | ForEach-Object {"$((Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant())  $($_.Name)"} | Join-String -Separator "`n" -OutputSuffix "`n" | Set-Content (Join-Path $release 'SHA256SUMS.txt') -NoNewline
Write-Host "Prepared ${ReleaseName}: $(@($payload).Count) payload files; $($sourceRows.Count) source files."

