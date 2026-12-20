# SPDX-License-Identifier: GPL-3.0-only
# Portrait Light release tooling, 2026-12-14.
# Writes repo.json for Dalamud from a verified release ZIP, so the feed cannot disagree with the build.
param([string]$ReleaseName='0.4.0-rc16',[string]$ReleaseDirectory,[string]$Output,[string]$Repository='MagworksXIV/PortraitLight',[switch]$CheckOnly)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression
$taskRoot=Split-Path -Parent $PSScriptRoot
if(!$ReleaseDirectory){$ReleaseDirectory=Join-Path $taskRoot "dist/$ReleaseName"}
if(!$Output){$Output=Join-Path $taskRoot 'repo.json'}
$internalName='PortraitLight'
$asset="$internalName-$ReleaseName.zip"
$zipPath=Join-Path $ReleaseDirectory $asset
$temporary=Join-Path ([IO.Path]::GetTempPath()) ("$internalName-feed-"+[Guid]::NewGuid().ToString('N')+'.dll')
$zip=[IO.Compression.ZipFile]::OpenRead($zipPath)
try{
    foreach($name in "$internalName.dll","$internalName.json"){if(!$zip.GetEntry($name)){throw "Missing at the ZIP root: $name"}}
    $reader=[IO.StreamReader]::new($zip.GetEntry("$internalName.json").Open())
    try{$manifest=$reader.ReadToEnd() | ConvertFrom-Json}finally{$reader.Dispose()}
    [IO.Compression.ZipFileExtensions]::ExtractToFile($zip.GetEntry("$internalName.dll"),$temporary)
    $assembly=[Reflection.AssemblyName]::GetAssemblyName($temporary)
}finally{$zip.Dispose();if(Test-Path -LiteralPath $temporary){Remove-Item -LiteralPath $temporary}}
if($manifest.InternalName -ne $internalName -or $assembly.Name -ne $internalName){throw 'InternalName, manifest and assembly names differ.'}
if($manifest.AssemblyVersion -ne $assembly.Version.ToString()){throw 'Manifest and assembly versions differ.'}
$download="https://github.com/$Repository/releases/download/v$ReleaseName/$asset"
$feed=[ordered]@{}
foreach($name in 'Author','Name','InternalName','AssemblyVersion','Punchline','Description','ApplicableVersion','RepoUrl','Tags','DalamudApiLevel','LoadRequiredState','LoadSync','CanUnloadAsync','LoadPriority','IconUrl','Changelog','AcceptsFeedback'){
    if($null -eq $manifest.$name){throw "Manifest field missing: $name"}
    $feed[$name]=$manifest.$name
}
$feed.IsHide=$false
$feed.IsTestingExclusive=$false
$feed.DownloadLinkInstall=$download
$feed.DownloadLinkUpdate=$download
if($feed.RepoUrl -ne "https://github.com/$Repository"){throw 'Manifest RepoUrl does not match the repository.'}
$text=(ConvertTo-Json -InputObject @($feed) -Depth 5).Replace("`r`n","`n")+"`n"
if($text -match '[?&](token|access_token)=|gh[pousr]_|github_pat_'){throw 'A feed must never contain credentials.'}
if($CheckOnly){
    if([IO.File]::ReadAllText($Output).Replace("`r`n","`n") -ne $text){throw 'repo.json does not match the release ZIP.'}
    Write-Host "PASS repo.json matches $asset"
}else{
    [IO.File]::WriteAllText($Output,$text)
    Write-Host "Wrote repo.json for $internalName $($manifest.AssemblyVersion), API $($manifest.DalamudApiLevel)"
}
