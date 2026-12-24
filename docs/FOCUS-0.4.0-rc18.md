# Keeping light off walls (0.4.0-rc18)

A user switched a portrait light to Spot and narrowed it to get light off a wall behind the character. The white outline got
narrower, the wall stayed lit.

## Cause

The narrowed light does get narrower. The game picks the drawing code from the light's type every frame, and its spot shaders
drop every pixel outside the cone. The rest of the wall's light came from the other lights of the setup.

They were still Point lights, which shine in every direction, and the rim stands behind the character, next to the wall. For the
default three-point portrait and a wall 2 m behind the character, about 62% of the light on the wall comes from the rim and 29%
from the key. Narrowing only the key to 20 degrees leaves about 71%.

## Change

**Focus on the character**, in the Portrait Light tab, turns every light of the setup into a beam aimed at the character. **Beam
width** sets all of them together. A light that stands closer gets a wider cone, so all of them cover the same area. The rim then
points at the character and away from the wall.

- It is off by default, so existing setups and presets keep their look.
- Position, color and brightness do not change, so whatever lies inside the beam is lit as before.
- A light with a texture keeps its own type and cone, because the cone sizes the pattern.
- A type or cone set by hand on one light stays until Focus or Beam width is changed.
- The beams still reach the wall straight behind the character. A smaller width leaves less of it.

## Evidence

Read from the game's code and shaders. The percentages come from a small model with the shaders' distance, range, facing and cone
terms and an assumed fade curve; they are estimates. The offline checks run it for every style and framing. That the other lights
lit this user's wall is the only explanation that fits, but it was not seen in game. Not yet tested in game.
