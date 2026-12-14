# Release privacy — 0.3.1-rc2

Prepared 2026-12-14. Use this candidate instead of 0.3.1-rc1 for sharing.

The previous candidate embedded the local Windows profile identifier and build
paths in Brio.dll, Brio.API.dll, PortraitLight.Core.dll and associated debug
metadata. These project assemblies have been rebuilt with compiler paths mapped
to `/_/PortraitLight/`. Source-control lookups, SourceLink generation and source
embedding are disabled for this build. Useful neutral-path symbols are retained;
compiled assemblies are rebuilt rather than patched after compilation.

The release source and binaries exclude Git internals, personal configuration,
saved scenes/poses, screenshots, cache files, local private diagnostics and old
release archives. Validation logs are sanitized before inclusion. Archive
manifests and checksums are regenerated for the sanitized artifacts.

## Inspection scope

The included ReleasePrivacyScan tool checks file names, UTF-8 and both UTF-16
byte orders/alignments, embedded deflate-compressed portable PDBs, nested ZIPs,
NuGet packages, gzip files and TAR/crate sources. It searches for the current
builder's profile/machine identifiers, optional private terms supplied through
the process-only RELEASE_PRIVATE_TERMS environment variable, local profile/cloud
paths and common credential/private-key formats. Reports contain rule names and
artifact paths, not matched secret values. The scanner has explicit depth/size
budgets and reports incomplete inspections rather than declaring them clean.

Its self-check exercises nested NuGet/ZIP data, unaligned UTF-16, compressed PDB
data and token detection. This is a bounded artifact inspection, not proof that
every possible secret encoding or unknown personal identifier is absent.

## Public upstream material retained

Original copyright holders, public project authors, contributor names and
license-required contact/attribution notices remain included. Signed vendor
NuGet packages and pinned upstream source snapshots remain unmodified. Some of
those already-public files contain upstream build-machine paths, public author
contact addresses, generic path examples, benchmark/test fixtures or `.env`
build settings. They are reviewed separately from the release builder's private
data. No assertion is made that every public upstream person's name or path has
been erased. Review results are summarized in PRIVACY-REPORT.json.

The existing upstream GPL/AGPL clarification and native dependency provenance
publication holds remain in force; privacy sanitation does not resolve them.
