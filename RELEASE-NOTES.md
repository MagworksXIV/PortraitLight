# Portrait Light 0.4.0-rc1

Unofficial modified Brio build, based on work by Minmoose, Asgard and Brio contributors.
Release candidate, prepared 2026-12-14. **Tested briefly in game:** it loads, and
places and removes lights without errors.

## Changes since 0.3.1-rc2

- Portrait Light now has its own installer identity (`PortraitLight`) instead of using Brio's, so Dalamud
  can install and update it from a custom repository.
- It refuses to start while official Brio is loaded, and warns if Brio is enabled later.
- Settings, projects, autosaves and temporary files are separate from Brio's. **Import older presets** copies
  lighting presets from earlier Portrait Light builds without changing them.
- Support links and copied support information point to the Portrait Light GitHub page.
- Only the Windows x64 native library is included; files for other systems were never used by the game.
- License notices now cover the code inside that native library.

Lighting calculations are unchanged from 0.3.0.

## Install

Disable official Brio and earlier Portrait Light builds, then follow the README. To go back, disable
Portrait Light and enable Brio.

## Known problems

- Automatic targeting can report `No head bone available` while a character's skeleton is unavailable.
  Retry after the character finishes loading, or use Manual target.
- Autosave cleanup can fail with "access denied" when save folders are read-only.
- MessagePack 3.1.7 has advisory GHSA-qhrr-8q5h-9q3h. The affected data type is not used here.
- Color sampling, recipes, group exposure, character shadows, preset import and the Brio conflict check have not
  been confirmed in game.

## Source

Matching source and build scripts are in `PortraitLight-source-0.4.0-rc1.zip`, beside the plugin download.
See NOTICE.md, LICENSE and THIRD-PARTY-NOTICES.md for license terms.
