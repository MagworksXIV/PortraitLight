# Backgrounds, warm face light and Auto framing (0.4.0-rc20)

A Gold portrait in rc19 did not look like the reference: the front of the skin stayed white, the legs were dark and there was
nothing behind the character. These are three separate causes.

## Double rim lights the front in color

The key and fill were neutral white whatever the rear colors were. **Color on the face** (0 to 1, 0.70 by default) now blends
them toward the average of the two rear colors, slightly brighter to make up for the color. Two gold lights give a warm face.
Orange and blue mostly cancel out, so the face stays near neutral there. Set it to 0 for the rc19 look. Presets saved with
rc19 Double rim get the new default.

## Auto framing

Portrait framing aims at the head, so in a wider picture the beams missed the legs. **Auto**, the new default, checks how far
down the character the picture shows when Auto Light or Recalculate is clicked, and uses Portrait, Half or Full body. It does
not change while the camera moves. Presets keep the framing they were saved with.

## Background

Six sets built from furniture that is already in the game, so no files are added: curtain and string lights, string lights,
hedge and string lights, flower wall, neon wall, photo studio. They are placed behind the character, square to the camera, and
wide and tall enough to fill the picture. Seams and poles are kept away from the character.

- **Place it and match the lights** also switches to Double rim in the colors of the set.
- **Fit to the camera again** lays it out for the current view. It does not follow the camera by itself.
- Distance, Size, Glow and, for the curtain, neon wall and studio, Wall color. The sliders overwrite pieces moved by hand.
- The pieces are ordinary Brio objects in a Background folder in Scene. Brio removes them when GPose ends.
- They are local: other players do not see them. Scenery closer than Distance stays in front of the background.

## Brio fix

The object update loop counted objects but walked slots, so after one was deleted the last ones were no longer updated: a piece
of furniture could stay uncolored, and a looping effect could stop. It now walks every slot.

## Evidence

Model sizes, facing and which pieces can be dyed were read from the game files. The layout was checked by drawing the real
models with this code and approximate lighting offline. How bright the glow, bulbs and neon are in the game is not confirmed.
Not yet tested in game.
