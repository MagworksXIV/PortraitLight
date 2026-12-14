# Portrait Light modifications, 2026-12-14. Collects notices for the statically linked Rust code in
# blake3_dotnet.dll (win-x64), the only native library this plugin ships.
$ErrorActionPreference='Stop'
$taskRoot=Split-Path -Parent $PSScriptRoot
$root=Join-Path $taskRoot 'LICENSES/Blake3-native'
$cache=Join-Path $taskRoot '.build/native-notices'
$binary=Join-Path $taskRoot 'research/Brio/Brio/bin/Release/blake3_dotnet.dll'
New-Item -ItemType Directory $root,$cache -Force | Out-Null

# Confirmed: the binary contains a panic location inside this exact crate version.
$confirmed=[ordered]@{'blake3'='1.8.2';'rayon-core'='1.13.0';'crossbeam-deque'='0.8.6';'crossbeam-epoch'='0.9.18';'rustc-demangle'='0.1.26'}
# Inferred: required by the crates above (or by Blake3.NET) but leaves no version string. Each is the only
# current compatible release during the build window, 2025-12-24 to 2026-03-12.
$inferred=[ordered]@{'arrayref'='0.3.9';'arrayvec'='0.7.6';'cfg-if'='1.0.4';'constant_time_eq'='0.3.1';'crossbeam-utils'='0.8.21';'libc'='0.2.178'}
$rustCommit='ded5c06cf21d2b93bffd5d884aa6e96934ee4234'

$text=[Text.Encoding]::Latin1.GetString([IO.File]::ReadAllBytes($binary))
foreach($name in $confirmed.Keys){if(!$text.Contains("$name-$($confirmed[$name])")){throw "Native binary no longer names $name $($confirmed[$name]). Review the crate list."}}
if(!$text.Contains($rustCommit)){throw 'Native binary was built with a different Rust compiler. Review the crate list.'}
$named=@([regex]::Matches($text,'[\\/]([A-Za-z0-9_-]+)-(\d+\.\d+\.\d+)[\\/]') | ForEach-Object {$_.Groups[1].Value} | Sort-Object -Unique)
$unknown=@($named | Where-Object {$_ -notin $confirmed.Keys})
if($unknown){throw "Native binary names unlisted crates: $($unknown -join ', ')"}

$rows=@()
foreach($set in @(@('confirmed',$confirmed),@('inferred',$inferred))){
    foreach($name in $set[1].Keys){
        $version=$set[1][$name]
        $crate=Join-Path $taskRoot "third-party-source/$name-$version.crate"
        if(!(Test-Path -LiteralPath $crate)){
            $crate=Join-Path $cache "$name-$version.crate"
            if(!(Test-Path -LiteralPath $crate)){Invoke-WebRequest -Uri "https://static.crates.io/crates/$name/$name-$version.crate" -OutFile $crate}
        }
        $extract=Join-Path $cache "$name-$version"
        New-Item -ItemType Directory $extract -Force | Out-Null
        & tar -xf $crate -C $extract
        if($LASTEXITCODE -ne 0){throw "Cannot extract $name"}
        $dest=Join-Path $root "$name-$version"
        New-Item -ItemType Directory $dest -Force | Out-Null
        $notices=@(Get-ChildItem -LiteralPath (Join-Path $extract "$name-$version") -File | Where-Object {$_.Name -match 'license|copying|notice|copyright'})
        if(!$notices){throw "No license text in $name-$version"}
        $notices+@(Get-Item -LiteralPath (Join-Path $extract "$name-$version/Cargo.toml")) | Copy-Item -Destination $dest
        $license=[regex]::Match((Get-Content -LiteralPath (Join-Path $dest 'Cargo.toml') -Raw),'(?m)^license\s*=\s*"([^"]+)"').Groups[1].Value
        $rows+=[ordered]@{crate=$name;version=$version;evidence=$set[0];license=$license;crateSha256=(Get-FileHash -LiteralPath $crate -Algorithm SHA256).Hash}
    }
}
$rust=Join-Path $root 'rust-1.92.0'
New-Item -ItemType Directory $rust -Force | Out-Null
foreach($name in 'COPYRIGHT','LICENSE-MIT','LICENSE-APACHE'){
    $out=Join-Path $rust $name
    if(!(Test-Path -LiteralPath $out)){Invoke-WebRequest -Uri "https://raw.githubusercontent.com/rust-lang/rust/$rustCommit/$name" -OutFile $out}
}
[ordered]@{binary='blake3_dotnet.dll';runtime='win-x64';sha256=(Get-FileHash -LiteralPath $binary -Algorithm SHA256).Hash;package='Blake3 2.2.1';rustc='1.92.0';rustcCommit=$rustCommit;buildWindow='2025-12-24 to 2026-03-12';crates=$rows} |
    ConvertTo-Json -Depth 5 | Set-Content (Join-Path $root 'NATIVE-COMPONENTS.json') -Encoding utf8
@'
Native component record for blake3_dotnet.dll (win-x64), from the Blake3 2.2.1 NuGet package.

The package does not include the Cargo.lock used for its native build. The component list here was
recovered from the shipped file instead:

- Confirmed: the binary contains source locations naming blake3 1.8.2, rayon-core 1.13.0,
  crossbeam-deque 0.8.6, crossbeam-epoch 0.9.18 and rustc-demangle 0.1.26, and the Rust compiler
  commit ded5c06cf21d2b93bffd5d884aa6e96934ee4234 (Rust 1.92.0).
- Inferred: arrayref, arrayvec, cfg-if, constant_time_eq, crossbeam-utils and libc are required by
  those crates or by Blake3.NET but leave no version text. The listed versions were the only current
  compatible releases between the last native source change (2025-12-24) and the package build
  (2026-03-12).

Every listed crate and the Rust standard library use permissive licenses. Their license texts are in
this folder and NATIVE-COMPONENTS.json records the versions and hashes. The inferred versions are not
proof of the original Cargo.lock. Native files for other systems are not shipped.
'@ | Set-Content (Join-Path $root 'PROVENANCE.txt') -Encoding utf8
Write-Host "PASS $($rows.Count) crates and the Rust standard library have license texts."
