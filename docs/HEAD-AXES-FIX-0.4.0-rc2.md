# Head axes and three-point placement fix — 0.4.0-rc2

A user reported that the ThreePoint fill was on the wrong side, behind the character, and that Rembrandt did not
produce its usual look.

## Cause

Lights are placed from the rotation of the head bone, `j_kao`. Portrait Light treated the bone's +Z axis as the
face direction and +Y as up. In the game's skeleton +X points out of the face, +Y points down and +Z points to
the character's left. Brio's own T-pose and A-pose files show this, and 146 other poses agree.

| Placement mode | What happened for an upright head |
|---|---|
| Relative to selected character | Fill was beside and behind the character. Key came from below |
| Relative to reference camera | The rig was upside down: key and rim came from below, on swapped sides |
| Fixed in world, or Manual target | Not affected |

## Changes

- The head rotation is converted to forward and up before lights are placed. This affects every style.
- Fill moves from 25° to 45° on the side opposite the key, in front, so it lands on the key's shadows.
  Butterfly, Clamshell and the two authored recipes keep their own fill angles.
- ThreePoint places its rim behind the character on the key side, diagonal to the fill, at 35° elevation.
- Rembrandt was reworked again in 0.4.0-rc3; see REMBRANDT-0.4.0-rc3.md.

Saved presets still load. Their lights will land in different places, because the old positions were wrong.
If you used **Mirror** or a negative elevation to compensate, reset those.

## Checks

Regression tests use the T-pose head rotation with five headings and three tilts. They confirm that the key is
above the face, the fill is in front and across from the key, and the rim is behind and above. They fail with the
old axes. **Not yet checked in game.**
