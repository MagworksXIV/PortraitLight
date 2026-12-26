# Double rim (0.4.0-rc19)

A user asked for the lighting of a set of portraits: a dim, soft face and a strong colored light on both edges of the
character, in the colors of the lamps and signs behind. Every earlier style has one rim light at most.

## The style

| Light | Place, seen from the camera | Strength at the default sliders |
|---|---|---|
| Key | 25 degrees to the side, at Key height | 0.30 |
| Fill | 35 degrees to the other side | 0.09 |
| Left rim, Right rim | 122 degrees to each side, 20 degrees up | about 2.3, evened out by color |

- Left and right are as seen in the picture, whatever the lights are placed around. Mirror only moves the face light.
- Violet and blue carry less light than orange or cyan, so the strength is adjusted to make both sides look about equal.
- Choosing the style turns **Focus on the character** on, because two strong lights behind the character would otherwise light the background.

## Rear colors

- **From the scene** (default) samples the picture once. Each side takes the color that glows most there: saturation times
  brightness squared, so a small lamp counts for more than a large dark wall. If both sides glow in the same color and there is
  a clear second one, the side with more of it gets that. A colorless side gives a nearly white light.
- Six pairs: orange and blue, pink and cyan, violet and orange, cream and teal, gold, soft white. Either color can be changed.
- If the scene cannot be sampled, the lights use the two fixed colors and the status line says so.
- Auto Color still colors only the face light and the fill.

The sample includes whatever is on screen, so earlier portrait lights that shine on the background can influence it. Hide them
and sample again if the colors look wrong.

## Limits

Lights do not make blurred lamps, glow, petals or logos. Those come from depth of field, bloom and editing.

## Evidence

The angles and strengths were chosen by lighting a simple figure offline and comparing it with the reference pictures. The color
picking was run on nine reference pictures with roughly drawn character masks. Both are approximations of the game. Not yet
tested in game.
