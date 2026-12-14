# Auto Color — preview 0.2.0

## Use

Open `/portraitlight`, choose your character, and enable **Auto Color from character + background**. Click **Auto Light / Recalculate** or **Sample scene colors**. The extension takes one game-frame sample, calculates a palette, then creates/updates the lighting rig. Adjust **Auto Color strength** to blend with the style's usual colors. The swatches show the estimated character/background colors and the proposed key/fill/rim colors. Sample again after changing the background, outfit or framing.

The palette is intentionally locked during live follow. Otherwise the colored lights would change the captured pixels and could drive a repeating color-feedback cycle. Turning Auto Color off restores ordinary style colors when the rig is recalculated. Old JSON presets remain loadable; missing Auto Color settings default to off. New presets store the enable setting and strength; sampled pixels/palettes are session data and are sampled again when needed.

## Capture and analysis

Verified against the installed Dalamud API 15 XML documentation and compiled interfaces: `ITextureProvider.CreateFromImGuiViewportAsync`, `ImGuiViewportTextureArgs.TakeBeforeImGuiRender` and `ITextureReadbackProvider.GetRawImageAsync`. The source changes inject the public readback service through Brio's existing service provider. No new native signatures or desktop-capture API are added.

The main game viewport is captured before ImGui rendering, so Brio/plugin panels are omitted. A converted 320x180 RGBA8 readback is processed locally in memory; no image files are saved or uploaded. Sampling has an eight-second cancellation timeout, is not performed every follow tick, and is cancelled on plugin unload. Results from a prior selected subject/mode are discarded.

The current character skeleton is projected through the same active camera view/projection used by Brio. Its padded screen bounding rectangle estimates character pixels. Background pixels are taken outside that rectangle and a safety margin. Manual target uses the projected target/body estimate. This is a rectangle-based color estimate, **not** silhouette segmentation or character-material extraction. Gaps between limbs, accessories, other characters and native game UI can contaminate the estimate. Hide native GPose panels when sampling if they dominate the frame.

Dark/near-clipped pixels are excluded. A chroma-weighted hue histogram estimates a representative accent, with neutral handling for gray scenes. The key remains close to white to preserve skin and garment color. The fill uses a restrained version of the background hue. The rim favors the opposite background hue and uses the character accent as a secondary harmony preference. For neutral backgrounds, the character accent guides the rim instead. This is a deterministic artistic heuristic; it does not measure photographic exposure or guarantee perceptual contrast for every material.

Capture includes the scene's current lighting/post-processing and any already-visible Portrait Light lamps. Sampling a heavily colored existing rig can influence the estimate. For an unlit-scene comparison, remove the owned rig before sampling again. Fully black, clipped or insufficient character/background samples are rejected with visible guidance; no invented palette replaces them. Framing must leave both character and surrounding background visible.

Rig geometry and intensity remain those of the chosen lighting style. A style with a disabled rim light still has that rim disabled; Auto Color selects colors without overriding the style's intensity choices. RGB values are engine artistic controls, not measured light spectra or color temperature. HDR/readback conversion and character projection accuracy still need in-game checks.

## Validation and runtime checklist

Offline checks cover padded RGBA rows, known character/background colors, neutral and chromatic scenes, background hue separation, restrained key color, geometry/intensity preservation, zero-strength blending, black/white frame rejection, invalid row pitch, offscreen regions and preference persistence, alongside the existing placement/subject-selection checks. Build output records the exact total. Runtime capture, UI behavior and appearance are unverified for this new version.

1. Unload the previous custom Brio, extract 0.2.0 to a separate folder, and point the developer plugin at the new `Brio.dll`. Keep normal Brio disabled. Verify the window title says 0.2.0.
2. Choose an actor against a blue background with a red outfit. Enable Auto Color, then Auto Light. Confirm sampling completes, the swatches reflect the scene, the key remains near neutral and the rim favors a contrasting hue.
3. Change only the background to red, then Sample scene colors. Compare the background swatch and rim. Repeat with a neutral background and different hair/outfit accents.
4. Leave a Brio panel over the character while sampling; it should be absent from the pre-ImGui capture. Native game panels may still interfere. Test native UI hidden/shown separately.
5. Move/roll the camera and test seated/lying characters. Re-sample with both portrait and full-body framing. Check very small/offscreen characters produce guidance rather than random colors.
6. Enable live follow and move the camera: lamp positions should update while colors stay fixed. Re-sample explicitly to update colors. Change the subject during a pending sample and verify the previous subject's result is ignored.
7. Compare strength zero and one, Auto Color off/on, preset saving/loading and Undo. Check ThreePoint to Rim and back: no leftover third light should remain when the new rig needs only two.
8. Exit GPose or unload during sampling; verify no delayed rig is applied and resources are released. Retain 0.1.1 as rollback.

The known upstream MessagePack restore warning is unchanged. The unrelated ReadOnly autosave/old-plugin cleanup problem is outside this release.
