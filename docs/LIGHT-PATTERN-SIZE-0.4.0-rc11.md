# Size and reach of a textured spot light (0.4.0-rc11)

Reported 2026-12-17: a light texture was cut off when the angle changed, and the light's Scale did nothing.

## What the game does

Read from the game's spot light drawing code (game files on disk, not the running game):

- Nothing further from the light than **Range** is lit. With **Falloff** at 0 that edge is hard, so a pattern ends in a
  clean arc. A wider angle throws the pattern further out, past the range.
- **Scale** is not used to draw spot or point lights. For a spot light it only changes the box that decides whether the
  light is on screen. On a flat light, Scale X and Y are the size of the panel.
- The texture's field of view is half the cone, where the cone is angle plus smoothing. The game limits the angle to
  170 degrees and the cone to 175.

## What changed

- A textured spot light has a **Pattern size** slider: the pattern's width divided by its distance from the light.
- Changing the size, angle or smoothing of a textured spot light raises Range when the pattern would be cut off. It
  looks for the ground and walls under the pattern, up to 100 away, and never lowers Range.
- **Reach the whole pattern** sets Range the same way on demand, for use after moving the light.
- Portrait Light's own lamps keep a range raised this way.
- Scale is hidden for spot and point lights, and no longer affects when a spot light is hidden.

A longer range also makes the light a little brighter at a distance. Parts of a pattern that point at the sky stay unlit.

## Checked

Offline checks cover the size conversion, the game's limits and the range calculation. Not tested in game.
