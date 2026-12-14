param([string]$ReleaseName='0.3.1-rc2',[string]$ReleaseDirectory)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression
if(!$ReleaseDirectory){$ReleaseDirectory=Join-Path (Split-Path $PSScriptRoot) "dist/$ReleaseName"}
function VerifyArchive([string]$zipName,[string]$manifestName,[bool]$source){
    $zip=[IO.Compression.ZipFile]::OpenRead((Join-Path $ReleaseDirectory $zipName))
    try{
        $rows=@(Get-Content (Join-Path $ReleaseDirectory $manifestName) -Raw | ConvertFrom-Json)
        $names=@($zip.Entries | Select-Object -ExpandProperty FullName)
        if(@($names | Sort-Object -Unique).Count -ne $names.Count){throw 'Duplicate archive names.'}
        if($zip.Entries.Count -ne $rows.Count + $(if($source){1}else{0})){throw "Unmanifested archive entries: $zipName"}
        foreach($r in $rows){
            $entry=$zip.GetEntry($r.path)
            if(!$entry -or $entry.Length -ne $r.bytes){throw "Missing/length mismatch: $($r.path)"}
            $stream=$entry.Open()
            try{$hash=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream))}finally{$stream.Dispose()}
            if($hash -ne $r.sha256){throw "Hash mismatch: $($r.path)"}
        }
        foreach($name in @('LICENSE','NOTICE.md','CREDITS.md','THIRD-PARTY-NOTICES.md','DEPENDENCIES.json','SOURCE.md','RELEASE-PROVENANCE.json','LICENSES/AGPL-3.0.txt')){if(!$zip.GetEntry($name)){throw "Missing notice: $name"}}
        if($source){
            foreach($name in @('src/BrioExtension/PortraitLightService.cs','research/Brio/Brio/Brio.cs','research/Brio/Libs/Brio API/LICENSE','research/Brio/Libs/Brio API/Brio.API/Brio.API.csproj','scripts/build.ps1','scripts/package.ps1','scripts/collect-licenses.ps1','NuGet.config','third-party-source/LuminaSupplemental.Excel-5.0.0-source.zip')){if(!$zip.GetEntry($name)){throw "Missing source: $name"}}
            foreach($name in $names){if($name -match '(^|/)(\.git|\.build|bin|obj|dist|evidence)(/|$)|\.rgba$|codex-clipboard-|scene-sampling-fixture|\.part$'){throw "Private/generated file: $name"}}
            $reader=[IO.StreamReader]::new($zip.GetEntry('source-sha256.json').Open())
            try{$inner=$reader.ReadToEnd() | ConvertFrom-Json | ConvertTo-Json -Depth 5 -Compress}finally{$reader.Dispose()}
            if($inner -ne ($rows | ConvertTo-Json -Depth 5 -Compress)){throw 'Embedded source manifest differs.'}
        }
        Write-Host "PASS $zipName — $($rows.Count) verified files"
    }finally{$zip.Dispose()}
}
VerifyArchive "Brio-PortraitLight-$ReleaseName.zip" 'payload-sha256.json' $false
VerifyArchive "PortraitLight-source-$ReleaseName.zip" 'source-sha256.json' $true
$deps=Get-Content (Join-Path $ReleaseDirectory 'Brio-PortraitLight/DEPENDENCIES.json') -Raw | ConvertFrom-Json
foreach($d in $deps){
    foreach($notice in $d.notices){if(!(Test-Path -LiteralPath (Join-Path $ReleaseDirectory ('Brio-PortraitLight/'+$notice)))){throw "Missing package notice: $notice"}}
}
foreach($line in Get-Content (Join-Path $ReleaseDirectory 'SHA256SUMS.txt')){
    $hash,$name=$line -split '  ',2
    if((Get-FileHash -LiteralPath (Join-Path $ReleaseDirectory $name) -Algorithm SHA256).Hash -ne $hash){throw "Asset checksum mismatch: $name"}
}
Write-Host "PASS release checksums and $($deps.Count) dependency notice inventories"

