param([string]$AssetsPath)
$ErrorActionPreference='Stop'
$taskRoot=Split-Path -Parent $PSScriptRoot
if(!$AssetsPath){$AssetsPath=Join-Path $taskRoot 'research/Brio/Brio/obj/project.assets.json'}
$assets=Get-Content -LiteralPath $AssetsPath -Raw | ConvertFrom-Json -AsHashtable
$libraries=$assets.libraries.Clone()
$apiAssets=Join-Path $taskRoot 'research/Brio/Libs/Brio API/Brio.API/obj/project.assets.json'
if(Test-Path -LiteralPath $apiAssets){
    $apiGraph=Get-Content -LiteralPath $apiAssets -Raw | ConvertFrom-Json -AsHashtable
    foreach($pair in $apiGraph.libraries.GetEnumerator()){$libraries[$pair.Key]=$pair.Value}
}
$licenseRoot=Join-Path $taskRoot 'LICENSES'
$sourceRoot=Join-Path $taskRoot 'third-party-source'
$packageRoot=Join-Path $taskRoot 'dependency-packages'
foreach($dir in @($licenseRoot,$sourceRoot,$packageRoot)){New-Item -ItemType Directory -Path $dir -Force | Out-Null}
$headers=@{'User-Agent'='PortraitLight-release-license-audit';'Accept'='application/vnd.github+json'}
function Download([string]$url,[string]$path){
    if(Test-Path -LiteralPath $path){return}
    Invoke-WebRequest -Uri $url -Headers $headers -OutFile ($path+'.part')
    Move-Item -LiteralPath ($path+'.part') -Destination $path
}
# For packages without a source commit in their nuspec, use the release tag.
# CSVFile revision recovered from the SourceLink record in its bundled
# lib/net8.0/CSVFile.pdb (not guessed from a branch or tag).
$refs=@{'csvfile'='a59bcb115c3815c8d906ce880c0ed0e3ec1170bd';'embedio'='ee62ab79fb7ce2f6ad5b7a12eea20076e0d48102';'k4os.compression.lz4'='f5a25b7d72e2e41550fe20662597169ff11c3b60';'k4os.compression.lz4.legacy'='f5a25b7d72e2e41550fe20662597169ff11c3b60';'unosquare.swan.lite'='4b33e5f943a4513124243c0fcf8e9b9f7503b858'}
$apiCache=Join-Path $taskRoot '.build/license-api'
New-Item -ItemType Directory -Path $apiCache -Force | Out-Null
$rows=@()
$target=$assets.targets.Values | Select-Object -First 1
foreach($entry in ($libraries.GetEnumerator() | Sort-Object Key)){
    if($entry.Value.type -ne 'package'){continue}
    $id,$version=$entry.Key.Split('/')
    $folder=Join-Path $taskRoot ('.build/packages/'+$entry.Value.path)
    $nuspec=Get-ChildItem -LiteralPath $folder -Filter '*.nuspec' | Select-Object -First 1
    [xml]$xml=Get-Content -LiteralPath $nuspec.FullName
    $meta=$xml.package.metadata
    $dest=Join-Path $licenseRoot ($id+'/'+$version)
    New-Item -ItemType Directory -Path $dest -Force | Out-Null
    Copy-Item -LiteralPath $nuspec.FullName -Destination $dest
    $notices=@(Get-ChildItem -LiteralPath $folder -File -Recurse | Where-Object {$_.Name -match 'license|notice|copying|copyright'})
    foreach($file in $notices){
        $relative=[IO.Path]::GetRelativePath((Resolve-Path $folder).Path,$file.FullName)
        $out=Join-Path $dest $relative
        New-Item -ItemType Directory -Path (Split-Path $out) -Force | Out-Null
        Copy-Item -LiteralPath $file.FullName -Destination $out
    }
    $nupkg=Get-ChildItem -LiteralPath $folder -Filter '*.nupkg' | Select-Object -First 1
    if(!$nupkg){throw "Missing exact dependency package: $id/$version"}
    Copy-Item -LiteralPath $nupkg.FullName -Destination $packageRoot
    $repo=[string]$meta.repository.url
    # Glamourer.Api's nuspec points to the parent project, while its commit
    # belongs to the independently licensed API repository.
    if($id -eq 'Glamourer.Api'){$repo='https://github.com/Ottermandias/Glamourer.Api'}
    if(!$repo -and $id -eq 'Unosquare.Swan.Lite'){$repo='https://github.com/unosquare/swan'}
    $commit=[string]$meta.repository.commit
    $ref=$commit
    if(!$ref){$ref=$refs[$id.ToLowerInvariant()]}
    $remoteLicense=$null
    $sourceUrl=$null
    $archiveFile=$null
    $node=$target[$entry.Key]
    $runtime=$node -and ($node.ContainsKey('runtime') -or $node.ContainsKey('runtimeTargets'))
    # Glasswork moved from GitHub to GitLab after this version; the commit in its nuspec is the same there.
    # Its four packages are built from one source tree, so they share one archive of its src folder; the rest is samples, tools and images.
    if($id -like 'Glasswork*'){
        $repo='https://gitlab.com/grindless/ffxiv-glasswork'
        foreach($name in @('LICENSE','THIRD-PARTY-NOTICES.md')){
            $url="$repo/-/raw/$ref/$name"
            Download $url (Join-Path $dest ('upstream-'+$name))
            if(!$remoteLicense){$remoteLicense=$url}
        }
        $sourceUrl="$repo/-/tree/$ref"
        $archiveFile="Glasswork-$version-source.zip"
        Download "$repo/-/archive/$ref/ffxiv-glasswork-$ref.zip?path=src" (Join-Path $sourceRoot $archiveFile)
    }
    elseif($ref -and $repo -match 'github.com/([^/]+/[^/]+)'){
        $slug=$Matches[1].TrimEnd('/').Replace('.git','')
        if(!$ref){throw "Missing source revision for $id"}
        Write-Host "Resolving $id source: $slug at $ref"
        $treeFile=Join-Path $apiCache ($slug.Replace('/','-')+'-'+$ref+'.json')
        if(!(Test-Path -LiteralPath $treeFile)){
            Invoke-WebRequest -Uri "https://api.github.com/repos/$slug/git/trees/${ref}?recursive=1" -Headers $headers -OutFile $treeFile
        }
        $tree=Get-Content -LiteralPath $treeFile -Raw | ConvertFrom-Json
        $licenseFiles=@($tree.tree | Where-Object {$_.type -eq 'blob' -and $_.path -match '(^|/)(licen[sc]e[^/]*|copying[^/]*|notice[^/]*)$' -and $_.path -notmatch '(^|/)(test|tests|vendor|node_modules)/'} | Sort-Object @{Expression={($_.path.Split('/')).Count}},path)
        # Root and immediate license-directory notices preserve author-specific text.
        $rootNotices=@($licenseFiles | Where-Object {$_.path -notmatch '/' -or $_.path -match '^(LICENSES|licenses|license)/'})
        if(!$rootNotices){$rootNotices=@($licenseFiles | Select-Object -First 1)}
        foreach($file in $rootNotices){
            $url="https://raw.githubusercontent.com/$slug/$ref/$($file.path)"
            $name='upstream-'+$file.path.Replace('/','-')
            Download $url (Join-Path $dest $name)
            if(!$remoteLicense){$remoteLicense=$url}
        }
        $sourceUrl="https://github.com/$slug/tree/$ref"
        # Preserve the complete exact GPL dependency source, and the smaller
        # non-platform runtime sources. Platform/tool sources remain pinned URLs.
        if($runtime -and $slug -notin @('dotnet/dotnet','dotnet/msbuild')){
            $archiveFile="$id-$version-source.zip"
            Download "https://codeload.github.com/$slug/zip/$ref" (Join-Path $sourceRoot $archiveFile)
        }
    }
    $actualLicenses=@(Get-ChildItem -LiteralPath $dest -Recurse -File | Where-Object {$_.Extension -ne '.nuspec'})
    if(!$actualLicenses -and [string]$meta.license.InnerText -eq 'MIT'){
        # Some API packages declare MIT without shipping a copyright/license
        # file. Preserve that declaration, authors and the unaltered SPDX text;
        # do not manufacture a copyright holder or year.
        Download 'https://raw.githubusercontent.com/spdx/license-list-data/v3.25.0/text/MIT.txt' (Join-Path $dest 'MIT-standard-text.txt')
        'This package declares MIT in its nuspec. No separate upstream license file was supplied at this revision. Author attribution is preserved in the nuspec and DEPENDENCIES.json. MIT-standard-text.txt is the unmodified SPDX template, not a new copyright assertion.' | Set-Content (Join-Path $dest 'LICENSE-PROVENANCE.txt')
        $actualLicenses=@(Get-ChildItem -LiteralPath $dest -Recurse -File | Where-Object {$_.Extension -ne '.nuspec'})
    }
    if(!$actualLicenses){throw "No license text collected for $id/$version"}
    $rows += [ordered]@{id=$id;version=$version;scope=$(if($runtime){'runtime'}else{'build-only'});authors=[string]$meta.authors;declaredLicense=[string]$meta.license.InnerText;licenseUrl=$remoteLicense;repository=$repo;revision=$ref;sourceUrl=$sourceUrl;sourceArchive=$archiveFile;packageFile=$nupkg.Name;packageSha256=(Get-FileHash $nupkg.FullName -Algorithm SHA256).Hash;notices=@($actualLicenses | ForEach-Object {[IO.Path]::GetRelativePath($taskRoot,$_.FullName).Replace('\','/')})}
    Write-Host "Collected $id/$version ($($rows[-1].scope))"
}
# SDK itself is supplied separately from the project dependency graph.
$sdkFolder=Join-Path $taskRoot '.build/packages/dalamud.net.sdk/15.0.0'
Get-ChildItem -LiteralPath $sdkFolder -Filter '*.nupkg' | Copy-Item -Destination $packageRoot
$sdkDest=Join-Path $licenseRoot 'Dalamud.NET.SDK/15.0.0'
New-Item -ItemType Directory -Path $sdkDest -Force | Out-Null
Get-ChildItem -LiteralPath $sdkFolder -Filter '*.nuspec' | Copy-Item -Destination $sdkDest
Download 'https://raw.githubusercontent.com/spdx/license-list-data/v3.25.0/text/MIT.txt' (Join-Path $sdkDest 'MIT-standard-text.txt')
'MIT declared by the preserved SDK nuspec. Authors: XIVLauncher and Dalamud contributors. Source revision: https://github.com/goatcorp/Dalamud.NET.Sdk/tree/18377d560976f9b200094b19441710486537433d . No license file supplied in the package; the SPDX MIT template is included without inventing a copyright notice.' | Set-Content (Join-Path $sdkDest 'LICENSE-PROVENANCE.txt')
$rows | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $taskRoot 'DEPENDENCIES.json') -Encoding utf8
Write-Host "Collected $($rows.Count) dependency records plus SDK."
