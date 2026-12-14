# Photography recipes, scene colors and groups — preview 0.3.0

## Try the fixed recipes first

Unload the old development preview, extract the new ZIP to a separate folder and update its developer-plugin path to the new `Brio.dll`. Keep normal Brio disabled. Verify the window says 0.3.0. Keep 0.2.3 as rollback.

Select a Light target and Reference camera. Choose **NeonCyberpunk** or **BlackAndAmber** under Lighting style, then click **Load recommended recipe defaults**, followed by **Auto Light / Recalculate**. The defaults button intentionally restores that recipe's settings and turns Auto Color off so the original palette can be evaluated. Reference camera selection activates the chosen Brio view; wait for that view before recalculating.

| Recipe | This implementation's starting arrangement |
|---|---|
| NeonCyberpunk | Left magenta face key, lower cyan counterlight on the right, elevated violet rear highlight; cubic falloff; brightness 0.65. |
| BlackAndAmber | Dim neutral key close to the face, amber light farther to the left/rear, and deeper orange-red counterlight; cubic falloff; brightness 0.7. |

These are original parameterized interpretations of qualitative arrangements in the Gposingway articles. The exact RGB values, distances and strengths above are authored defaults for this implementation, not measured settings extracted from the reference images. Brio's point lights are not asserted to reproduce vanilla GPose Type 1 exactly. Lighting Distance, Brightness, Fill, Rim, Warmth/Tint and Mirror remain adjustable. A dark/simple backdrop helps evaluate both recipes.

## Auto Color intentions

After checking a recipe with fixed colors, optionally enable Auto Color:

- **Separate from background** retains the previous behavior: a restrained key/fill and a contrasting rim, with the character accent as a secondary color-harmony preference.
- **Match sampled scene** uses the background's sampled hue for fill and rim, with a subtler version on the key. Neutral backgrounds can use the character accent on the rim. This supports a scene-consistent palette without always introducing a complementary rim.

Match sampled scene is a color-harmony heuristic. It does not recognize a torch, moon, water reflection, sky direction or physical emitter, and it does not reposition lamps based on inferred source location. Lights retain the chosen recipe's geometry. Sampling still uses the current rendered frame before ImGui; native game UI, other characters and existing illumination can influence the colors. Changes to group membership or Auto Color intention invalidate the previous sample. Colors remain locked during live follow until explicitly resampled.

## Group lighting

Enable **Group lighting** and check 1–8 scene actors. The selected Light target is initially added. The checked list is authoritative: to include another actor, check it. A selected Light target supplies character-relative orientation only when it is also a member; otherwise the first checked actor in scene-object order supplies that orientation.

One shared 2–3-light rig is centered on the checked group's average head/body target. Spacing expands with the group's size and spread, and nominal light range covers every member's head/body plus a margin. Color sampling unions the members' body masks, preserving the gaps between people as potential background pixels. Intensities are not multiplied by member count. This is geometric coverage, not a guarantee of equal exposure across actors or skin tones. Adjust fill, brightness and actor spacing while viewing all faces. Physical light spill can affect nearby unchecked characters too.

Manual target mode temporarily takes precedence over Group lighting. Groups and camera/actor identifiers are scene data, not written into portable style presets. Removing a checked member clears the owned rig and invalidates the sample; review the remaining group and recalculate. Scene exit clears membership. Eight actors cap the sampling cost and keep this preview's scope bounded.

## Shadow and falloff checks

Brio's `SpawnGameLight` starts lights with Reflection enabled, and `BrioLight.cs` exposes `CharaShadow = 4`. The added **Character shadows (experimental)** option explicitly sets/clears that existing bit on owned lights. Applied diagnostics show the actual bit and falloff type. This is verified at source/type level only; whether it produces the desired point-light facial shadow in this game build needs runtime confirmation. No claim of validated Rembrandt/Butterfly shadow shapes is made. Recipes leave shadows off by default, retaining prior behavior.

The two new recipes select Brio's existing Cubic falloff enum, while older styles keep Quadratic. Light DTO snapshots do not include that field or shadow flags, so the extension now preserves both alongside its Undo snapshots and restores them explicitly. Snapshots also retain light names; role-specific visibility is retained when switching between two- and three-light layouts. No new memory offsets/signatures are introduced. The existing display RGB -> engine RGB conversion (`RGB² * 6`) remains at the DTO boundary.

## Reference articles and scope

- [Neon Cyberpunk Lighting Setup](https://www.gposingway.org/articles/019ecde1-69e0-7676-a8ed-1d5f52b15009/how-to-neon-cyberpunk-lighting-setup): three vivid sources, including lower side and upper rear placement.
- [Black and Amber Lighting Setup](https://www.gposingway.org/articles/019ecde0-f3ec-7a66-9af7-a64bd46c11cb/how-to-black-and-amber-lighting-setup): dim neutral face light with amber and deeper red-orange separation.
- [Lighting 102: Outdoors](https://www.gposingway.org/articles/019ecde1-9e51-77e7-9163-4cec6f77bfba/lighting-102-outdoors): supplemental light that supports the surrounding scene motivated the optional matching palette.
- [Group Shots](https://www.gposingway.org/articles/019ecde1-89da-7ac5-a59b-4dfac8f77dea/how-to-group-shots): coverage and falloff concerns motivated a shared group rig and range checks.
- [GPosing Dark-skinned characters](https://www.gposingway.org/articles/019ecde1-ae45-7f05-91ac-561c76d55229/gpose-guide-dark-skinned-characters): reinforces using placement and separation rather than simply raising global brightness. Automatic face-exposure protection and per-person exposure balancing are not implemented in this release.

The source articles were reviewed in this chat. They are artistic references, not evidence of current plugin API behavior. Existing Brio code supplies the verified implementation interfaces. The broader studio-builder/composition/particle-capture ideas remain separate future work.

## Evidence

The normal suite passes **2,996 offline assertions** across all 12 styles, previous selection/RGB/close-up cases, exact recipe arrangements and default serialization, both color intentions, group sizes/centers/ranges, single-member equivalence, translation invariance, invalid group limits and disjoint group masks. The optional screenshot diagnostic adds one assertion using manually annotated body segments, not runtime skeleton data. Full logs and upstream provenance are packaged in `evidence`.

Built and offline checked are distinct from runtime verified. No current in-game test was performed for 0.3.0. The sampler still needs a fresh in-game capture with sampling guides, and group exposure/recipe appearance must be assessed on real characters/materials. The upstream MessagePack warning remains unchanged; autosave cleanup/ReadOnly attributes are not modified.

## Focused runtime sequence

1. With a fixed camera and one actor, load NeonCyberpunk defaults, apply, and confirm three owned lights, visibly different requested/applied colors and Cubic falloff. Repeat BlackAndAmber and compare placement plus a dimmer, closer neutral key.
2. Use a colored backdrop. Enable Auto Color and sample with Separate from background; change only Color intention to Match sampled scene and resample. Confirm the rim shifts from contrasting hue to the sampled surrounding hue. Undo once to verify restoration of the previous light state, including falloff.
3. Enable Group lighting and add a second actor, preferably of a different size. Apply ThreePoint with Auto Color off. Inspect both faces and adjust fill/spacing. Enable Auto Color and sampling guides: green masks should cover both actors while their gap remains available as background.
4. Move a checked actor with live follow enabled, then remove a member from Brio. Confirm follow pauses/owned rig clears and no stale sample is applied. Recheck the remaining group and recalculate. Test all eight members only after the two-actor case succeeds.
5. For a portrait pattern, compare the character-shadow option off/on using the same camera/pose. Check both the readout and actual facial shadow. Treat a changed readout without visible shadow as an unverified renderer limitation, not success.
6. Save/load a recipe preset and an older preset; confirm old Style IDs still map correctly. Switch NeonCyberpunk to an older Quadratic style and use Undo; verify Cubic falloff and shadow flags return. Disable the preview and restore the prior build if loading or scene cleanup regresses.
