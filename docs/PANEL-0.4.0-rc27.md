# Panel order, Undo and outlines (0.4.0-rc27)

## The sections are in working order

The Portrait Light tab now keeps the lighting together, at the top:

1. Subject
2. Lighting (style, framing, focus)
3. **Light levels** (was Adjust): brightness, fill, rim, distance, key height, warmth and tint
4. Color from the scene
5. Lights
6. Presets
7. Advanced
8. Character outline
9. Picture and border
10. Background
11. Water
12. License, credits and source

In a wide window the sections used to go to whichever column was shortest, which split the lighting controls up. They
now fill one column from top to bottom and then the next, keeping this order. The split is chosen so the tallest column
is as short as possible.

## Undo goes back to the settings too

Before, Undo brought back the earlier lights but left the sliders, style and switches on their new values, so the panel
no longer matched the lights. Changes made before the first Auto Light were not kept, and after 20 steps the whole
history was dropped.

Now every step keeps the lights and the settings from just before the change, and Undo puts both back: Auto Light,
Recalculate, any slider (one drag is one step), style, framing, the switches, a preset or recipe, and Remove. It keeps 30
steps and forgets the oldest first. Moving a light by hand in Scene is still Brio's own undo. Backgrounds, water and
outlines have their own Remove buttons.

## No Black outline

The game's last outline color is named Black, but the game draws it as a magenta glow with green patches over the body,
not as a black line. It is no longer offered; the six other colors are unchanged.

Checked offline (build, 301001 regression assertions, panel preview). Not tested in game.
