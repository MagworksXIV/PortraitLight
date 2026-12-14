# Portrait Light 0.3.1-rc2

Unofficial modified Brio build. Prepared 2026-12-14 for release review.

This candidate adds complete dependency attribution, preserved license texts,
credits, matching-source packaging, pinned dependency packages, archive checks,
and an in-plugin license/credits notice. This candidate additionally rebuilds debug metadata with neutral source paths; see PRIVACY.md. Lighting algorithms are unchanged from
0.3.0. No live plugin files or saved scenes are changed by preparing this build.

## Install and rollback

1. Extract the binary ZIP into a new **local** folder (not a cloud-drive mount).
2. Disable/unload official Brio and any earlier Portrait Light development build.
   This fork retains Brio's plugin identity; do not run both together.
3. Add this folder's Brio.dll as a Dalamud development plugin and enable it.
4. Enter GPose and run `/portraitlight`. Follow README.md for lighting controls.
5. To roll back, unload this candidate and select the previous local build, or
   re-enable official Brio. Keep earlier releases and configuration backups.

## Known issues and validation limits

- Automatic targeting can report `No head bone available` while the selected
  skeleton is unavailable. Retry after redraw completes, test group members
  individually, or use Manual target. This candidate does not fix that issue.
- Old installed folders and autosave retention may produce access-denied cleanup
  errors. Do not delete configuration, scenes or poses to troubleshoot lighting.
- MessagePack 3.1.7 retains upstream advisory GHSA-qhrr-8q5h-9q3h (NU1902).
- Color sampling, photography recipes, group exposure and character-shadow
  appearance still need a controlled in-game test on the intended game version.
- Brio's root GPLv3 declaration conflicts with an AGPLv3 footer in Brio.cs.
  Both are preserved. Clarify upstream intent before public publication.

## Release-page source notice

When the publication hold is resolved, place the binary and matching source
downloads together. Suggested release text:

> Portrait Light is an unofficial modified Brio build, based on work by
> Minmoose, Asgard, and Brio contributors. Matching source and build scripts are
> supplied in PortraitLight-source-0.3.1-rc2.zip alongside the binary. See the
> bundled NOTICE.md, LICENSE and third-party notices for licensing terms.

See RELEASE-STATUS.json for the actual build, source-rebuild and archive checks.


