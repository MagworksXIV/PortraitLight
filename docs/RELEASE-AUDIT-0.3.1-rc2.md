# Release preparation audit — 0.3.1-rc2

Prepared 2026-12-14. This is a release candidate, with public publication on hold.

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

1. **Publication hold:** upstream LICENSE/README identify GPLv3, but a footer in
   the pinned Brio.cs says AGPLv3. Both original notices and full license texts
   are retained. Ask upstream to clarify the scope of that footer before
   representing this candidate as fully cleared for public distribution.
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
7. **Dependency advisory:** MessagePack remains at upstream 3.1.7, with known
   advisory GHSA-qhrr-8q5h-9q3h. This packaging change does not fix it.
8. **Native dependency provenance:** Blake3.NET distributes native Rust
   binaries without their Cargo.lock. Declared blake3 1.8.2 and libc 0.2.178
   source crates and license texts are included, but the historical native
   transitive dependency versions are not certified. This remains part of the
   publication review rather than a claim that every transitive notice is
   conclusively accounted for.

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


