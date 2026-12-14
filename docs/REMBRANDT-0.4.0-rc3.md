# Rembrandt review — 0.4.0-rc3

Goal: a patch of light under the eye on the shadowed side of the face.

## What was wrong

1. **The key followed the camera.** The patch depends on the angle between the key and the nose. With the head turned
   30° from the camera, the old setup almost never produced it.
2. **No nose shadow.** Character shadows were off by default, and turning them on also gave the fill a shadow.
3. **Too much light on the shadowed side.** The fill was strong, and the rim lit that side of the head.
4. **Wider framings lowered the key** relative to the face, because they aim at the body.

## Now

- Key: 50° from the nose and 35° up, measured at the face, for every framing and for both moving placement modes.
- The key always casts character shadows in this style. The fill never does, in any style.
- **Auto Light** picks the side that turns the shadowed cheek toward the camera when the head is turned 10° or more.
  **Mirror** switches it afterwards.
- Fill is halved, and the rim sits behind the key side.
- The key's near shadow plane is further from the light, to give a small nose more depth precision. This is based on
  how such planes normally work and has not been confirmed for this game.

**Fixed in world** and **Manual target** do not know where the face points, so they cannot aim at the triangle.

## Offline check

The placement code was run against the game's base face shapes with a ray tracer: 44 faces from 11 race and gender
combinations. "Before" is the unpublished 0.4.0-rc2 setup with shadows on.

| Head turned from camera | Faces with the patch, before | Now |
|---|---|---|
| 0° | 25 | 35 |
| 15° | 11 to 23, depending on side | 37 |
| 30° | 2 to 4 | 37 |
| 50° | 0 | 37 |

The misses are Lalafell, whose noses are too small to cast the shadow, and most Hrothgar faces, whose muzzle blocks
the light. The simulation has no hair, ambient light, face sculpting or soft shadows. **Not yet checked in game**,
including whether point lights draw a sharp enough nose shadow there.

## If the patch is missing

- Use **Relative to selected character** or **Relative to reference camera**, then click **Auto Light**.
- Lower the GPose ambient light and **Fill amount**.
- Check for hair covering that cheek, and try **Mirror**.
- Adjust **Key elevation** between 20 and 45.
- The light's readout should say `character shadows: True` for the key.
