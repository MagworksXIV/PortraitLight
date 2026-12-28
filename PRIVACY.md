# Release privacy — 0.4.0-rc26

Prepared 2026-12-17. Builds before 0.3.1-rc2 contained the builder's Windows profile name in project
assemblies and must not be shared.

## How releases are kept clean

- Project assemblies are compiled with source paths mapped to `/_/PortraitLight/`. Source-control lookups,
  SourceLink and source embedding are disabled. Assemblies are rebuilt, never patched.
- Git internals, personal configuration, saved scenes and poses, screenshots, caches, private diagnostics
  and old archives are excluded. Build logs have local paths replaced before inclusion.
- Two independent scanners inspect the release: `scripts/ReleasePrivacyScan`, and a separately written
  audit tool that parses archives, PE debug records, portable PDB document tables, SourceLink, image
  metadata and every Git object. Findings are reported by rule and file; matched private values are never
  written to reports.

The scans look for the builder's account, computer and registered names, email addresses, security
identifiers, absolute paths on any drive, private network addresses, credentials and private keys, in UTF-8
and UTF-16, including compressed and nested content. This is a bounded inspection. It cannot prove that no
unknown identifier or unusual encoding exists.

## Public upstream material that remains

Copyright holders, authors, contributors and license contacts stay in place because the licenses require
them. Unmodified third-party packages and source snapshots also keep their authors' build paths, example
addresses and test credentials. Brio's original Affinity artwork files contain the artist's own file paths.
All of this was already published by those projects and none of it belongs to the builder of this release.

## What the plugin does

Portrait Light samples the current game frame in memory to choose colors. It does not save or send that
image. It adds no telemetry or network access to Brio. Dalamud logs and copied support information can
contain folder names and character names, so review them before posting them publicly.

**Save picture** (from 0.4.0-rc21) saves a picture only when you click it, to `Pictures/PortraitLight` on your
computer. **Add this border to a saved screenshot** reads only the picture you choose and writes a copy there.
Nothing is uploaded and no details about you or the game are written into the file.

Custom light textures (from 0.4.0-rc8) read only the picture you choose, on your computer. The converted
texture and the picture's file name, without its folder, are kept in Portrait Light's settings folder
(`pluginConfigs/PortraitLight/Data/LightTextures`). Penumbra is told the path of that converted file so the
game can load it; nothing is uploaded. Saved scenes and presets store only the made-up game path
(`bgcommon/portraitlight/light_<hash>.tex`), never the picture or its folder.
