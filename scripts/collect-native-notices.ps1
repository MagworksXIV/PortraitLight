$ErrorActionPreference='Stop'
$taskRoot=Split-Path -Parent $PSScriptRoot
$root=Join-Path $taskRoot 'LICENSES/Blake3-native'
New-Item -ItemType Directory $root -Force | Out-Null
# Versions below are the requirements declared by the pinned Blake3.NET source,
# not a claim to have recovered the historical native binary's Cargo.lock.
foreach($crate in @(@('blake3','1.8.2'),@('libc','0.2.178'))){
    $name,$version=$crate
    $url="https://static.crates.io/crates/$name/$name-$version.crate"
    $out=Join-Path $taskRoot "third-party-source/$name-$version.crate"
    if(!(Test-Path -LiteralPath $out)){Invoke-WebRequest -Uri $url -OutFile $out}
    $extract=Join-Path $taskRoot ".build/native-notices/$name-$version"
    New-Item -ItemType Directory $extract -Force | Out-Null
    & tar -xf $out -C $extract
    if($LASTEXITCODE -ne 0){throw "Cannot extract $name"}
    $dest=Join-Path $root "$name-$version"
    New-Item -ItemType Directory $dest -Force | Out-Null
    Get-ChildItem -LiteralPath (Join-Path $extract "$name-$version") -File | Where-Object {$_.Name -match 'license|copying|notice|copyright|^Cargo.toml$'} | Copy-Item -Destination $dest
}
'The pinned Blake3.NET source declares blake3 1.8.2 and libc 0.2.178, with the rayon feature. Their source crates and license texts are included. The NuGet package does not provide the Cargo.lock used for its prebuilt native runtimes. Do not treat these requirement versions as verified binary dependency versions; historical native transitive provenance remains a release audit limitation.' | Set-Content (Join-Path $root 'PROVENANCE.txt')
