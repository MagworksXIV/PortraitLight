$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression
$root=Split-Path $PSScriptRoot
$deps=Get-Content (Join-Path $root 'DEPENDENCIES.json') -Raw | ConvertFrom-Json
$assets=Get-Content (Join-Path $root 'research/Brio/Brio/obj/project.assets.json') -Raw | ConvertFrom-Json -AsHashtable
$target=$assets.targets[(@($assets.targets.Keys) | Where-Object {$_ -like '*/win-x64'} | Select-Object -First 1)]
if(!$target){throw 'No win-x64 dependency graph. Run the build with -Restore.'}
$inventory=@()
foreach($dependency in $deps | Where-Object scope -eq 'runtime'){
    $node=$target["$($dependency.id)/$($dependency.version)"]
    if(!$node){throw "Missing dependency graph entry: $($dependency.id)"}
    $paths=@()
    if($node.ContainsKey('runtime')){$paths+=@($node.runtime.Keys)}
    if($node.ContainsKey('native')){$paths+=@($node.native.Keys)}
    $zip=[IO.Compression.ZipFile]::OpenRead((Join-Path $root ('dependency-packages/'+$dependency.packageFile)))
    try{
        foreach($path in $paths){
            if(!$path){continue}
            if([IO.Path]::GetExtension($path) -notin @('.dll','.so','.dylib')){continue}
            $entry=$zip.GetEntry($path)
            $stream=$entry.Open()
            try{$hash=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream))}finally{$stream.Dispose()}
            $relative=[IO.Path]::GetFileName($path)
            $output=Join-Path $root ('research/Brio/Brio/bin/Release/'+$relative)
            if(!(Test-Path -LiteralPath $output) -or (Get-FileHash -LiteralPath $output).Hash -ne $hash){throw "Runtime asset differs from package: $relative"}
            $inventory+=[ordered]@{file=$relative;package=$dependency.id;version=$dependency.version;packageAsset=$path;sha256=$hash}
        }
    }finally{$zip.Dispose()}
}
$expected=@($inventory.file)+@('PortraitLight.dll','PortraitLight.Core.dll','Brio.API.dll')
$unknown=Get-ChildItem (Join-Path $root 'research/Brio/Brio/bin/Release') -File -Filter '*.dll' | Where-Object {$_.Name -notin $expected}
if($unknown){throw ('Unmapped DLLs: '+($unknown.Name -join ','))}
$inventory | ConvertTo-Json -Depth 5 | Set-Content (Join-Path $root 'BINARY-INVENTORY.json') -Encoding utf8
Write-Host "PASS $($inventory.Count) runtime assets match original NuGet packages; no unmapped DLLs."
