# Release preparation audit — 0.4.0-rc1

Prepared 2026-12-14. This is a release candidate. Publication waits for an in-game test and the owner's approval.

## Included

- Root GPLv3 license, original Brio acknowledgements, MIT Brio.API license,
  unmodified upstream contributor list, fork credits, source-access notice,
  dated modification notices, and in-plugin license/credits/source information.
- Original notices for 24 resolved dependency package/version records, plus
  the MIT-declared build SDK. Original NuGet metadata and author names retained.
- Full original license texts where supplied or available at the source
  revision. API packages that declare MIT but supply no license file retain
  their metadata plus an explicitly labeled standard MIT template.
- Exact unmodified dependency nupkgs, version lock files, build scripts, complete
  modified Brio source and materialized Brio.API source. Dependency source
  snapshots include the GPL-covered LuminaSupplemental.Excel source.
- Preserved copied-in notices for Anamnesis, Zero Electric, OtterGui/Dynamis,
  ImGuizmo/ImSequencer and NoHideout's timeline helpers.
- Brio's existing assets and data remain in source with original paths. No
  extracted game archives, user scenes, screenshots, cache data or old machine
  diagnostic evidence are introduced by this candidate.

## Findings and limits

1. **GPLv3 and AGPLv3 notices:** upstream LICENSE/README identify GPLv3 while a footer in Brio.cs says
   AGPLv3. Rechecked upstream on 2026-12-14: both remain. Section 13 of each license permits combining the
   two, and this distribution supplies what both require (see NOTICE.md). Which license the authors intended
   for that file remains unanswered; nobody has been contacted.
2. **API license text provenance:** Glamourer.Api and Penumbra.Api declare MIT in
   their exact NuGet metadata but provide no separate root license file at the
   recorded API commit. Original metadata plus the standard text are included;
   no copyright holder/year was invented. Their parent applications' different
   licenses were not substituted for the API package declarations.
3. **CSVFile source provenance:** its nuspec supplies no source revision, but
   the packaged PDB SourceLink identifies commit
   a59bcb115c3815c8d906ce880c0ed0e3ec1170bd. That exact source is included.
4. **Platform libraries:** exact Microsoft package provenance and full notices
   are included; the .NET platform monorepo is not duplicated. SDK/runtime and
   Dalamud host references are external prerequisites, not plugin payloads.
5. **Upstream assets:** these are retained as provided in the GPL-identified
   upstream repository. File-level provenance is recorded, but this is not a
   separate rights clearance for Square Enix imagery or every inherited asset.
6. **Known runtime issues:** the unavailable-head-bone failure, historical
   autosave cleanup errors and visual calibration remain documented. Source
   build/archive checks cannot prove game-native compatibility or appearance.
7. **Dependency advisory:** MessagePack remains at upstream 3.1.7, with advisory GHSA-qhrr-8q5h-9q3h. It
   needs data read as `object`. InstallerCheck inspects every MessagePack type in the built assembly and
   finds no such member. The library is not updated and the advisory still applies to it.
8. **Native dependency provenance:** only the win-x64 BLAKE3 library is shipped. Its crates and compiler
   were identified from the binary and license texts are included for all of them. Five crate versions are
   confirmed and six are inferred; the original Cargo.lock is still unavailable.
9. **Installer identity:** assembly, manifest, dependency file and InternalName are `PortraitLight`.
   Offline checks cover layout, resource lookup, native loading and preset import. Hooks, the conflict
   check, installation and updating through Dalamud need an in-game test.

## Reusable release process

Run collect-licenses.ps1 only when refreshing dependency metadata/downloads.
Build from the included local NuGet feed, package to a new RC directory, verify
every binary/source archive entry against its manifest, extract source into a
fresh directory, and rebuild/test from that directory with an empty package
cache. Record results in RELEASE-STATUS.json outside the immutable archives.
Recompute SHA256SUMS.txt after adding validation reports. Keep earlier releases
and live game configuration untouched.

Sources checked: https://github.com/Etheirys/Brio,
https://raw.githubusercontent.com/Etheirys/Brio/main/LICENSE,
the pinned source and NuGet package notices recorded in DEPENDENCIES.json.


