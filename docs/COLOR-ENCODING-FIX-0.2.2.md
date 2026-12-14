# Light RGB correction — preview 0.2.2

## Evidence

The supplied screenshot selects `Portrait Light / Key` and displays RGB approximately `104, 103, 103` at intensity `1.000`. This confirms a near-neutral applied key, but the screenshot contains no rendered scene and cannot validate sampling or visual appearance.

Brio's `Brio/UI/Controls/Editors/LightEditor.cs`, in `DrawLightProperties`, reads display RGB using `Vector3.SquareRoot(light->Color / 6)` and writes edited RGB using `color * color * 6`. `LightingService.LoadLightFromDTO` writes `dto.Color` directly into the engine field.

Portrait Light previously supplied display-space palette values directly to that engine field. Intended white `1,1,1` therefore appeared in Brio's editor as `sqrt(1/6)*255`, approximately `104,104,104`. The screenshot matches that failure. Saturated palette channels were also distorted because of the missing component-wise square.

## Correction

`LightColorEncoding.ToEngine` now applies Brio's exact component-wise `displayRGB * displayRGB * 6` conversion when constructing each light DTO. The calculation/palette code retains display RGB; the conversion occurs once at the game integration boundary. Existing light DTO snapshots for Undo already contain raw engine values and are restored without another conversion. Scalar intensity remains unchanged. Corrected lamps can be substantially brighter than the previous incorrectly encoded version; adjust Brightness while inspecting the rendered scene.

The window now shows **Applied RGB** read directly from each owned light using Brio's inverse conversion, and **Requested RGB** from the last calculated rig. These should match after recalculation; manual edits through Brio can intentionally make them differ. Intensity is also shown. A near-neutral key is intentional; fill and rim show the stronger automatic tint, depending on the style and Auto Color strength. A style with a disabled rim retains intensity zero even if its requested color is saturated.

This build includes the 0.2.1 named Light target/Reference camera selectors and clearer Placement mode labels. It does not alter autosave cleanup, installed version folders or live filesystem attributes.

## Verification

Regression checks reproduce the original 104/255 display value, require white to encode to engine RGB `6,6,6`, verify a known asymmetric channel vector, test round trips including HDR values, and run the conversion over every style's lamp colors. The full offline count is recorded in `evidence/build-and-checks-0.2.2.log`. Build and package checks do not establish rendered visual quality.

Unload the previous preview, extract the 0.2.2 ZIP into a new folder, and point the developer plugin at its `Brio.dll`. Keep normal Brio disabled. Verify the Portrait Light window says 0.2.2. Choose Light target and Reference camera, enable Auto Color if desired, and click Auto Light. Compare Requested/Applied RGB for Key, Fill and Rim against Brio's corresponding editor. A plain neutral key at zero Warmth/Tint with Auto Color off should display RGB `255,255,255` at Brightness 1; Brightness controls scalar intensity, not those RGB numbers. Then sample a colored background and verify the actual rendered effect with the same fixed camera. Runtime confirmation is pending.
