# Portrait Light

Automatic, photography-style lighting for FFXIV GPose. **Portrait Light is an unofficial modified build of [Brio](https://github.com/Etheirys/Brio)**: it contains Brio's posing, camera, light and scene tools plus the lighting assistant. Brio is by Minmoose, Asgard and contributors, who do not support or endorse this build.

Current build: **0.4.0-rc27** (release candidate, Dalamud API 15). It corrects where lights are placed around the head; see [the fix notes](docs/HEAD-AXES-FIX-0.4.0-rc2.md). It also reworks [Rembrandt](docs/REMBRANDT-0.4.0-rc3.md) and [the other lighting styles](docs/LIGHTING-STYLES-0.4.0-rc4.md). It adds [light textures and resizable Brio windows](docs/LIGHT-TEXTURES-0.4.0-rc6.md), and [light textures made from your own pictures](docs/CUSTOM-LIGHT-TEXTURES-0.4.0-rc8.md). In this build Brio has [a new look and Portrait Light is a tab in its window](docs/GLASSWORK-UI-0.4.0-rc10.md). It can add [puddles, ripples and splashes that freeze in the air](docs/WATER-0.4.0-rc25.md). It can cut pictures to [portrait, phone, square and other shapes, with 24 borders](docs/PICTURES-0.4.0-rc24.md). It can show [backgrounds from scenery packs](docs/SCENERY-PACKS.md) that you drop into a folder. It fixes [a crash on entering GPose](docs/GPOSE-ENTRY-CRASH-0.4.0-rc22.md) after a plugin update in a running game, and [a crash after leaving GPose](docs/GPOSE-EXIT-CRASH-0.4.0-rc11.md) and lets you [resize a light texture without it being cut off](docs/LIGHT-PATTERN-SIZE-0.4.0-rc11.md). Brio's window [wraps into more columns](docs/COLUMNS-0.4.0-rc12.md) as you widen it. Its Object Catalog can [place the effects of spells and abilities](docs/ACTION-VFX-0.4.0-rc13.md), [a whole spell at once](docs/ACTION-VFX-0.4.0-rc14.md), and it has [a second fix for effects that stay invisible](docs/ACTION-VFX-0.4.0-rc15.md), because the Afflatus Rapture flower did not show in rc14. Portrait lights can be [moved by hand](docs/LAMP-MOVE-0.4.0-rc17.md) and [keep a color you pick](docs/LAMP-COLOR-0.4.0-rc16.md). [Focus on the character](docs/FOCUS-0.4.0-rc18.md) keeps their light off walls. [Double rim](docs/DOUBLE-RIM-0.4.0-rc19.md) lights both edges of the character in the colors of the scene. [Backgrounds](docs/BACKDROPS-0.4.0-rc20.md) made of game furniture can be placed behind the character. Characters can have a colored outline, and pictures can be saved with a [border](docs/PICTURES-0.4.0-rc21.md). It passes 296,525 offline checks and an offline installer-layout check. Placing and repeating spell effects worked in game in rc13; placing a whole spell, the new fix for effects that did not show, outlines, picture borders, the newer backgrounds, the Double rim changes, the Focus switch, the fixes for moving and coloring lights and the two rc11 fixes have not been tested in game, and neither have the rc26 splash fix, the rc25 water, the rc24 picture shapes and borders, the rc23 scenery folder, the rc22 crash fix, the new placement and window resizing. Light textures made from pictures loaded in one short test of rc8. The previous candidate, 0.4.0-rc1, loaded and placed lights in one short test. Group lighting, Auto Color, preset import and the Brio conflict check have not been confirmed in game.

## Install with Dalamud

1. Open `/xlplugins` and **disable the official Brio plugin**, and any earlier Portrait Light development build.
2. Open `/xlsettings` → **Experimental** → **Custom Plugin Repositories** and add:

   ```text
   https://raw.githubusercontent.com/MagworksXIV/PortraitLight/main/repo.json
   ```

3. Tick **Enabled**, save, then search for **Portrait Light** in `/xlplugins` and install it.
4. Enter GPose and run `/portraitlight`.

Updates arrive through the same address.

### Portrait Light and official Brio

Both plugins change the same parts of the game and use the same `/brio` command, so only one can be enabled at a time. Portrait Light refuses to start while Brio is loaded, and warns you if Brio is enabled later. To go back, disable Portrait Light and enable Brio.

Portrait Light keeps its own settings, projects and autosaves; your Brio settings are not read or changed. Poses in `Documents/Brio` remain visible in the library. To bring over lighting presets saved by Portrait Light 0.3 or earlier, use **Import presets from 0.3 and earlier** under Presets in the Portrait Light tab. It copies them and leaves the originals alone.

Plugins that look for Brio by its installed name may not recognise this build. Plugins that use Brio's API names should still find it; this has not been tested in game.

## Using it

Portrait Light is a tab in the Brio window. Open it with `/portraitlight`, or with the light bulb on a character in the Scene tab. Choose a **Character**, choose a **Style** and click **Auto Light**; the button reads **Recalculate** once the lights exist. A sole scene character is selected automatically. With several characters, choose one explicitly or use **Use the character selected in Scene**. Turn on **Light a group** and check members to light 1–8 characters together. The extension creates one shared rig of 2–3 named lights; the pencil beside each one opens it in the Scene tab. Sliders recalculate an existing rig. Live follow is opt-in and replaces manual transforms when enabled. World placement remains fixed until recalculation.

Enable **Auto Color from character + background** to choose a coordinated light palette from the current game frame. **Color intention** chooses **Separate from background** or **Match sampled scene**. Click **Auto Light** to sample and apply; **Sample scene colors** refreshes the palette after changing your scene. Adjust **Auto Color strength** to control the blend. Sampling uses the selected character/group's projected body segments; native game UI and other actors can affect the estimate. Colors stay fixed during live follow. Match sampled scene follows the background hue; it does not recognize physical emitters.

## New photography recipes and group lighting

Choose **NeonCyberpunk** or **BlackAndAmber**, click **Load recommended recipe defaults**, then **Auto Light**. The defaults button loads a reproducible fixed-color setup with Auto Color off. Test that first before optionally recoloring it with Auto Color. Both recipes use short Cubic falloff inspired by the Gposingway setups. Existing styles retain Quadratic falloff. **Character shadows (experimental)** requests Brio's existing character-shadow flag; its actual rendered effect needs confirmation. Per-light diagnostics now show actual RGB, intensity, falloff and the shadow bit.

For a group, enable **Group lighting** and check up to eight named actors. One rig expands around the checked group, and Auto Color samples the union of their body masks. It does not guarantee equal exposure or isolate lights to those characters; nearby actors may receive spill. Group/camera identities are session data and are not saved in portable style presets. See [recipe sources, implementation limits and focused test sequence](docs/PHOTO-RECIPES-0.3.0.md).

## Close-up Auto Color sampling

Version 0.2.3 samples along the visible body instead of excluding one large skeleton rectangle. This addresses zero-background failures with rolled cameras, close-ups and offscreen limbs. Enable **Show sampling guides (last sample)** after sampling to inspect the projected body regions. Failures report separate character/background sample counts. See [close-up sampling details](docs/CLOSEUP-SAMPLING-0.2.3.md).

## Corrected light colors

Version 0.2.2 fixes the conversion between palette RGB and Brio engine RGB. Intended white now reads 255/255/255 in Brio instead of approximately 104/104/104. **Applied RGB** and **Requested RGB** readouts make the result checkable per light. Corrected lights can be brighter; adjust Brightness while viewing the scene. See [RGB correction details](docs/COLOR-ENCODING-FIX-0.2.2.md).

## Character, camera and placement selectors

Choose the named character under **Light target** and the named camera under **Reference camera**. Camera selection switches Brio to that view. **Placement mode** chooses camera-relative, character-relative or fixed world axes. After switching cameras, click Auto Light once the new view is visible. One active reference camera is used for the current solo/group rig. For character-relative groups, the selected target supplies orientation if it is a checked member; otherwise the first checked actor in scene order supplies it.

## Features and limits

- Twelve styles: ThreePoint, Rembrandt, Loop, Butterfly, Clamshell, Split, Rim, HighKey, LowKey, Cinematic, NeonCyberpunk and BlackAndAmber. Each has a description and generated top-view diagram. Older serialized style IDs remain unchanged.
- Portrait, half-body and full-body coverage; camera, subject and world placement; mirroring; brightness/fill/rim/distance/elevation/warmth/tint; individual light visibility; live follow; undo and JSON presets.
- Automatic targeting reads Brio's `j_kao` bone and current model transform. Skeleton bounds provide approximate coverage and spacing. Long accessories, unusual poses or custom skeleton proportions can affect that estimate. Manual target and size are available.
- Point lights are used so the integration does not assume an unverified spotlight forward axis. Light direction and shadow patterns are produced through placement; rendered results need visual calibration. No softbox or physical shadow softness is simulated.
- Subject placement uses the head bone's local +Z/+Y orientation. Axis correctness for each skeleton family is pending in-game confirmation. Camera placement uses the inverse active scene view matrix.
- Fill values multiply the engine intensity setting; they are not measured photographic exposure ratios. High-key/low-key depend on existing ambient/background illumination. No pixel-based exposure analysis is implemented.
- Broad/short variations, automatic environment brightness adjustment, temporary muting of other lights and automatic face exposure balancing remain deferred. The scene's ambient light is preserved.
- Undo stores owned-light states including falloff type and shadow flags, together with the settings from before each change (30 steps). Automatic follow pauses when a target/group member is removed. Brio handles native light destruction on GPose exit; this extension drops session ownership then. Scene-file reloaded lights are not adopted automatically.
- Further manual edits can be made in Brio. Recalculation/live follow intentionally replaces those transforms. Live follow is throttled to approximately 7 updates/sec.

Use **Before / hide lighting** to compare against existing lighting, **Undo** to go back one change to the lights and their settings, and **Restore / remove rig** to remove this session's Portrait Light lamps. Existing lights are preserved. Presets are JSON files in the plugin's configuration folder under `presets`.

## Known problems

- **"No head bone available"**: automatic targeting fails while a character's skeleton is unavailable. Wait for the character to finish loading and try again, or use **Manual target**. The cause has not been found.
- **Autosave cleanup errors** ("access denied") were seen with older builds when save folders were marked read-only. The cleanup code is unchanged.
- **MessagePack 3.1.7** has a published advisory, [GHSA-qhrr-8q5h-9q3h](https://github.com/advisories/GHSA-qhrr-8q5h-9q3h). It affects programs that read untrusted data as untyped objects. This plugin has no such data type, which the installer check confirms, so the problem is not expected to be reachable. The library itself is not updated.

Report problems on the [Portrait Light issues page](https://github.com/MagworksXIV/PortraitLight/issues), not to the Brio developers. Dalamud logs can contain Windows folder names and character names; check them before posting.

## Source and building

This repository is the complete source, including the modified copy of Brio in `research/Brio`. Each release also has a matching source ZIP. Build with a .NET 10 SDK and a Dalamud API 15 installation:

```powershell
./scripts/build.ps1 -Dotnet 'C:/path/to/dotnet.exe' -DalamudPath 'C:/path/to/Dalamud' -Restore
```

See [SOURCE.md](SOURCE.md) for packaging and verification, [NOTICE.md](NOTICE.md) for licensing, [CREDITS.md](CREDITS.md) for credits and [PRIVACY.md](PRIVACY.md) for how releases are checked.
