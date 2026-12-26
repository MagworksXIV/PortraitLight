# Corresponding source and rebuilding

Release candidate: **0.4.0-rc19**, prepared 2026-12-26.

The source archive includes the complete modified Brio checkout (without Git
history), the materialized Brio.API submodule, src/, tests/, scripts/, project
files, lock files, notices, exact NuGet packages, and dependency source archives.
Upstream revisions and file hashes are recorded in RELEASE-PROVENANCE.json and
source-sha256.json. Files from personal caches, scenes, screenshots and old
diagnostic logs are excluded.

## Build

Use Windows x64, PowerShell 7, the .NET 10 SDK (tested with 10.0.401), and an
installed Dalamud API 15 distribution containing Dalamud.dll and its reference
assemblies. Dalamud and the .NET SDK/runtime are externally supplied host tools;
they are not included in this plugin. A full game installation is not bundled.

Extract the source archive into an ordinary local directory, then run:

```powershell
./scripts/build.ps1 -Dotnet 'C:/path/to/dotnet.exe' -DalamudPath 'C:/path/to/Dalamud' -Restore
```

NuGet.config uses the dependency-packages/ feed included in the source archive. The GitHub
repository leaves out dependency-packages/ and third-party-source/ to stay small; there, `-Restore`
downloads the same packages from nuget.org and checks each against
scripts/dependency-packages.sha256 before using it. Restore uses pinned
lock files. No Git checkout or submodule initialization is needed. Output is
research/Brio/Brio/bin/Release; the script also runs the console regression checks.

Package with `./scripts/package.ps1`. Existing releases are never overwritten.
`./scripts/verify-release.ps1 -ReleaseName 0.4.0-rc19` checks both archives, every
payload/source hash, notice coverage and excluded private/build files.

## Dependency sources

DEPENDENCIES.json records original NuGet metadata, authors, licenses, exact
package hashes and source provenance. third-party-source/ (in the source archive) includes the pinned
LuminaSupplemental.Excel GPL source (including generated inputs needed to build
that library) and available source snapshots for the non-platform runtime
libraries. dependency-packages/ contains the exact unmodified NuGet inputs used
by this release, including build tools. This source rebuild restores those
libraries rather than recompiling every third-party library.

Microsoft platform library sources are identified by their package repository
commits in DEPENDENCIES.json; source locations and accompanying third-party
notices are retained. CSVFile's exact source revision was recovered from its packaged PDB SourceLink
record and its source snapshot is included.
The dependency audit records this limit. Build-only tools are identified
separately from runtime libraries.

## Installer identity and feed

The plugin assembly, manifest, dependency file and `InternalName` are all `PortraitLight`. The C# root
namespace remains `Brio` because embedded resources are looked up by that name. Change the version in
`Brio.csproj`, `PortraitLight.json` and `src/PortraitLight.Core/PluginIdentity.cs` together; packaging
stops if the first two disagree.

After packaging, check that the ZIP loads in the layout Dalamud expects:

```powershell
dotnet run --project tests/InstallerCheck -- dist/0.4.0-rc19/PortraitLight-0.4.0-rc19.zip PortraitLight 0.4.0.19 'C:/path/to/Dalamud'
```

`./scripts/make-feed.ps1 -ReleaseName 0.4.0-rc19` writes `repo.json` from the manifest inside that ZIP.
`-CheckOnly` confirms that an existing `repo.json` still matches.

## Distribution

Keep the matching binary and source assets together, preserve their names and SHA256SUMS.txt, and link
the source immediately next to the binary on the release page. See NOTICE.md for licensing. The package
is a release candidate, not a claim of legal clearance or in-game validation.
