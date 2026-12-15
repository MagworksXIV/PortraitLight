# Lighting styles review — 0.4.0-rc4

Each style was checked against what it is meant to produce, on the game's base face shapes: 44 faces from 11 race and
gender combinations, with the head straight on and turned 30° each way from the camera. The check runs the plugin's
own placement code through a ray tracer. It has no hair, ambient light, face sculpting or soft shadows, and has
**not yet been confirmed in game**.

| Style | What it should do | Before (rc3) | Now |
|---|---|---|---|
| Loop | Small nose shadow beside the nose, apart from the cheek shadow | 0–1 | 32–33 |
| Butterfly | Small shadow centred under the nose | 0–1 | 40 |
| Clamshell | As Butterfly, with a fill from below | 0–1 | 40–41 |
| Split | One half of the face lit, the other dark | 0–42 | 33–41 |
| Low Key | Shadow side much darker than the lit side | 0–11 | 35–39 |
| Cinematic | Clear modelling with a cool shadow side | 0–35 | 41–43 |
| Three-Point | Key, fill in front across from it, rim behind | 0–40 | 39 |
| Rembrandt | Patch of light under the eye on the shadowed cheek | 36–37 | 36–37 |
| Rim | Bright outline, dark face | 43–44 | 43–44 |
| High Key | Bright, low contrast | 44 | 44 |

Ranges cover the three head directions, in the default **Relative to reference camera** placement.

## What changed

- **Loop, Butterfly, Clamshell and Split now work like Rembrandt.** These styles are named after the shadow of the
  nose, so their key follows the face and always casts character shadows. Before, they cast no shadow at all.
  - Loop: key 30° from the nose, 25° up. Auto Light picks the side that faces the camera.
  - Butterfly and Clamshell: key in front of the face, 35° up (was 25°).
  - Split: key 90° from the nose, 10° up (was 25°).
- **Three-Point, Low Key and Cinematic** stay placed around the camera. When the head is turned toward the key, the
  key used to land almost in front of the nose and flatten the face. Auto Light now moves it to the other side.
  **Mirror** still switches it afterwards.
- **Low Key**: key at 60° from the camera instead of 40°, and the rim moved behind the key side so it no longer lights
  the shadowed cheek.
- **Cinematic**: fill halved.
- Groups follow the first character's face. With a manual target there is no face to follow, so the lights stay
  around the camera.

The misses are mostly Lalafell and Hrothgar faces, and in Loop, faces where the nose shadow reaches the cheek.
