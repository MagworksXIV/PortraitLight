# Portrait Light 0.3.1-rc2 — unofficial modified Brio build

Open `/portraitlight`, choose a character from **Light target**, choose a style and click **Auto Light / Recalculate**. A sole scene character is selected automatically. With several characters, choose one explicitly or use **Use Brio selection**. Enable **Group lighting** and check members to light 1–8 characters together. The extension creates one shared rig of 2–3 named lights editable through Brio. Sliders recalculate an existing rig. Live follow is opt-in and replaces manual transforms when enabled. World placement remains fixed until recalculation.

Enable **Auto Color from character + background** to choose a coordinated light palette from the current game frame. **Color intention** chooses **Separate from background** or **Match sampled scene**. Click **Auto Light** to sample and apply; **Sample scene colors** refreshes the palette after changing your scene. Adjust **Auto Color strength** to control the blend. Sampling uses the selected character/group's projected body segments; native game UI and other actors can affect the estimate. Colors stay fixed during live follow. Match sampled scene follows the background hue; it does not recognize physical emitters.

**Status:** custom Brio build compiled; **2,996 offline assertions passed**, including the previous sampler/RGB checks and new recipe/color/group cases. No in-game check was performed for 0.3.0. Actual sampling projection, recipe appearance, group exposure and character-shadow behavior are **not runtime verified**. This is a source-integrated Brio preview that requires the included custom Brio build.

## Release candidate notices

Prepared 2026-12-14. See NOTICE.md, CREDITS.md, THIRD-PARTY-NOTICES.md, SOURCE.md and RELEASE-NOTES.md. Matching source and exact dependency packages are included. Public publication is on hold pending clarification of upstream GPL/AGPL notices. This candidate adds packaging and notices; the known head-bone targeting failure remains unresolved. See RELEASE-STATUS.json for validation.

## New photography recipes and group lighting

Choose **NeonCyberpunk** or **BlackAndAmber**, click **Load recommended recipe defaults**, then **Auto Light**. The defaults button loads a reproducible fixed-color setup with Auto Color off. Test that first before optionally recoloring it with Auto Color. Both recipes use short Cubic falloff inspired by the Gposingway setups. Existing styles retain Quadratic falloff. **Character shadows (experimental)** requests Brio's existing character-shadow flag; its actual rendered effect needs confirmation. Per-light diagnostics now show actual RGB, intensity, falloff and the shadow bit.

For a group, enable **Group lighting** and check up to eight named actors. One rig expands around the checked group, and Auto Color samples the union of their body masks. It does not guarantee equal exposure or isolate lights to those characters; nearby actors may receive spill. Group/camera identities are session data and are not saved in portable style presets. See [recipe sources, implementation limits and focused test sequence](docs/PHOTO-RECIPES-0.3.0.md).

## Close-up Auto Color sampling

Version 0.2.3 samples along the visible body instead of excluding one large skeleton rectangle. This addresses zero-background failures with rolled cameras, close-ups and offscreen limbs. Enable **Show sampling guides (last sample)** after sampling to inspect the projected body regions. Failures report separate character/background sample counts. See [close-up sampling details](docs/CLOSEUP-SAMPLING-0.2.3.md).

## Corrected light colors

Version 0.2.2 fixes the conversion between palette RGB and Brio engine RGB. Intended white now reads 255/255/255 in Brio instead of approximately 104/104/104. **Applied RGB** and **Requested RGB** readouts make the result checkable per light. Corrected lights can be brighter; adjust Brightness while viewing the scene. See [RGB correction details](docs/COLOR-ENCODING-FIX-0.2.2.md).

## Character, camera and placement selectors

Choose the named character under **Light target** and the named camera under **Reference camera**. Camera selection switches Brio to that view. **Placement mode** chooses camera-relative, character-relative or fixed world axes. After switching cameras, click Auto Light once the new view is visible. One active reference camera is used for the current solo/group rig. For character-relative groups, the selected target supplies orientation if it is a checked member; otherwise the first checked actor in scene order supplies it.

## Preview installation and rollback

1. Extract `Brio-PortraitLight-0.3.1-rc2.zip` into a new separate folder. Disable/unload the previous development build before switching its developer-plugin path to this build. Keep the original installed Brio and previous preview available for rollback.
2. Disable the normal Brio plugin before loading this build: both use the same Brio plugin identity and must not run simultaneously.
3. In Dalamud's developer plugin settings, add the extracted `Brio.dll` as a local development plugin and enable it. This uses Dalamud API 15 and .NET 10. A game update or mismatched Dalamud build can invalidate upstream Brio's native integration.
4. Enter GPose, run `/portraitlight`, and choose the intended character from **Light target**. With a single character it should already be selected. Missing selection now displays guidance near Auto Light and disables that action, rather than logging an operation failure.
5. Choose a style and framing, then **Auto Light / Recalculate**. Compare the actual shadows and adjust brightness, fill, distance and elevation.
6. To restore, disable this development plugin and re-enable the normal Brio. The preview has not been installed into your live plugin folders automatically.

Use **Before / hide lighting** to compare against existing lighting, **Undo** for the preceding owned rig, and **Restore / remove rig** to remove this session's Portrait Light lamps. Existing lights are preserved. Saved presets live in Brio's plugin configuration directory under `PortraitLight/presets`.

## Features and limits

- Twelve styles: ThreePoint, Rembrandt, Loop, Butterfly, Clamshell, Split, Rim, HighKey, LowKey, Cinematic, NeonCyberpunk and BlackAndAmber. Each has a description and generated top-view diagram. Older serialized style IDs remain unchanged.
- Portrait, half-body and full-body coverage; camera, subject and world placement; mirroring; brightness/fill/rim/distance/elevation/warmth/tint; individual light visibility; live follow; undo and JSON presets.
- Automatic targeting reads Brio's `j_kao` bone and current model transform. Skeleton bounds provide approximate coverage and spacing. Long accessories, unusual poses or custom skeleton proportions can affect that estimate. Manual target and size are available.
- Point lights are used so the integration does not assume an unverified spotlight forward axis. Light direction and shadow patterns are produced through placement; rendered results need visual calibration. No softbox or physical shadow softness is simulated.
- Subject placement uses the head bone's local +Z/+Y orientation. Axis correctness for each skeleton family is pending in-game confirmation. Camera placement uses the inverse active scene view matrix.
- Fill values multiply the engine intensity setting; they are not measured photographic exposure ratios. High-key/low-key depend on existing ambient/background illumination. No pixel-based exposure analysis is implemented.
- Broad/short variations, automatic environment brightness adjustment, temporary muting of other lights and automatic face exposure balancing remain deferred. The scene's ambient light is preserved.
- Undo stores owned-light states including falloff type and shadow flags, not slider settings. Automatic follow pauses when a target/group member is removed. Brio handles native light destruction on GPose exit; this extension drops session ownership then. Scene-file reloaded lights are not adopted automatically.
- Further manual edits can be made in Brio. Recalculation/live follow intentionally replaces those transforms. Live follow is throttled to approximately 7 updates/sec.

## Source and reproducible build

The source archive contains the full modified Brio source and API submodule, extension source, independent calculation library, checks, and this documentation. The cloned upstream checkout is also in `research/Brio` in this workspace. New code and modified Brio distribution are GPL-3.0; see `LICENSE` and bundled upstream notices.

Build with a .NET 10 SDK and a matching Dalamud API 15 distribution:

```powershell
./scripts/build.ps1 -Dotnet 'C:/path/to/dotnet.exe' -DalamudPath 'C:/path/to/Dalamud' -Restore
```

Compiled files are under `research/Brio/Brio/bin/Release`. Build evidence is in `evidence/`. Exact upstream revisions, integration decisions and validation scope are in `docs/FEASIBILITY.md` and `docs/RUNTIME-TEST.md`.

Upstream restore reports NU1902 for MessagePack 3.1.7 ([advisory](https://github.com/advisories/GHSA-qhrr-8q5h-9q3h)). The preview retains upstream dependency versions; this build warning is not resolved by the lighting work.






