# Colors picked by hand (0.4.0-rc16)

A user switched the three portrait lights to Spot for a light texture and could then no longer change their color: it stayed
white.

## Cause

Portrait Light writes its own color and brightness to its lights each time it updates them: on Recalculate, when a setting in
its tab changes, and about seven times a second with **Live follow** on. It kept a light's type, angle and texture, but not
a color picked by hand. The tab's plain color is white, so an edited light turned white again.

Spot lights and textures do not lock the color. In the game's code the color goes into a spot light the same way as into a
point light, and the shader multiplies it with the texture. So white light through a colored texture shows the texture's
colors, and a colored light tints it.

## Change

The last change wins, separately for color and brightness:

- A color or brightness you pick in Scene stays, also with Live follow on and after Recalculate.
- Changing it in the Portrait Light tab (Warmth, Tint, Brightness, Auto Color, a style with other colors) replaces it.
- A light you edited has an undo button in the tab's Lights list. It gives the light the tab's color and brightness again.
- Undo brings back edited colors, and they then stay.

Position, range and falloff are still set by the rig.

## Evidence

The overwrite is plain in Portrait Light's own code. The game side was read from the game's code and its spot light shaders.
Which update the user ran into is not known; Live follow fits best. Not yet tested in game.
