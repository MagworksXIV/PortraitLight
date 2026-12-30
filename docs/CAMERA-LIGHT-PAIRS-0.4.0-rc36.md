# Cameras and lights that suit each other — 0.4.0-rc36

## Lighting to suit the angle

Scene, Camera has a new switch, **Lighting to suit the angle**, under Light it again. Both are on at first. When the
camera is placed, the lights are placed again with the lighting below, instead of the style chosen on the Light page.
The row names the lighting and says why it suits the angle. Undo, under the lights, puts back the style and lights from
before.

| Angle | Lighting | Why |
|---|---|---|
| Close-up | Loop | A small loop of shadow beside the nose shapes a face seen close |
| Half body | Three-point | The usual light for a picture from the waist up |
| Full body | High key | Bright and even from head to toe, with what is behind lit too |
| Low angle | Cinematic | A warm key and a cool rim make a view from below strong |
| Worm's eye | Double rim | Both edges glow against the sky or the dark above |
| High angle | Butterfly | The key is high in front, like the camera |
| Bird's eye | Flat | Even light reads clearly from high above |
| Three-quarter | Rembrandt | The classic light for a turned face |
| Profile | Butterfly | The key in front of the face lights the profile |
| From behind | Rim light | Light from the far side draws the outline |
| Dutch tilt | Neon cyberpunk | Strong colors suit a tilted picture |
| Selfie | Clamshell | Soft light from above and below, like a ring light |

## A camera to suit the lighting

The Light page has a button under the style, **Camera to suit it**. It places the camera angle below and lights again,
without changing the lighting. Back to the camera before, under Scene, returns the camera.

| Lighting | Angle |
|---|---|
| Three-point, Key, fill and hair light | Half body |
| Rembrandt, Low key | Three-quarter |
| Loop, Butterfly, Clamshell, Split, Split with fill, Badger | Close-up |
| Rim light | Profile |
| High key | Full body |
| Cinematic, Black & amber | Low angle |
| Neon cyberpunk | Dutch tilt |
| Double rim | Worm's eye |
| Flat | Bird's eye |

## Checks

- Every angle has a lighting and every lighting has an angle, each with a reason. Most pairs agree both ways.
- Each angle's camera, from both sides, is lit with its lighting. The lights are found near the character. Except for the
  outline lights, the key is on the camera's side of the character, so the face the camera sees is lit.
- Choosing a style moves the key height and the background light with it, unless they were set by hand. The style list
  on the Light page and the camera now use the same rule.

Not tested in game.
