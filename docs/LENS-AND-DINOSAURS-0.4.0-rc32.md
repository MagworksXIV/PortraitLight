# Lens effects and a dinosaur dig (0.4.0-rc32)

## Lens effects

The Picture section (now **Picture, border and effects**) has a **Lens effect** next to the border. It shows while posing, and
**Save picture** and **Add … to a saved screenshot** put it in the file. It lies under the border.

| Effect | What it looks like |
|---|---|
| Rain on the lens | Big round drops on the camera, each showing the scene upside down |
| Rain on a window | Drops of every size, and a few running down the glass with a wet trail |
| Fine drizzle | Hundreds of tiny drops |
| Steamed-up window | Misty glass with clear lines where drops ran down, and beads of water |
| Frosted window | A frosted haze along the edges with feathery ice crystals, thickest in the corners |
| Snow on the lens | Soft clumps of snow stuck to the camera, mostly near the edges |
| Dusty lens | Faint rings, specks and the odd hair, like an old camera |
| Bokeh lights | Soft glowing circles in a color you choose, mostly along the top and sides |
| Light leak | Warm light spilling in from one side, in a color you choose |
| Film grain | Fine grain over the whole picture |

- **How many** (or **Strength**) and **Size** change the effect. **Lay it out differently** gives the same effect in another
  arrangement, so a drop can be moved off the face.
- The drops really bend what is behind them. While posing, Portrait Light uses a copy of the game's picture, taken before any
  window is drawn. Each drop is drawn as a small mesh that takes its colors from where the saved picture takes them. Only the
  700 biggest drops bend the live view. Smaller ones show their shading only, and the saved picture bends them all.
- If the game's picture cannot be copied, the drops show their shading only, and the section says so.
- The same settings give the same layout at any size of the same shape, so the saved picture matches the preview.

## Dinosaur dig

A new built-in background, made from the game's own housing furniture:

- the Dinosaur Skeleton and the Dinosaur Skull on their stone stands, turned toward the character
- Lesser Pillars of Tural, Yak T'el scale trees and giant wild banana ferns
- Scattered Archon Eggs in front of an ivy wall

It goes with a dinosaur mount. Nothing in it can be seen through, so the place you stand in does not show behind it.

## Checks

- Every effect at several picture sizes: it draws something, the same settings draw the same picture, another layout looks
  different, and more of it covers more.
- Drops lie on the picture and not on each other. A drop shows the scene upside down, and the rest of the picture is left
  alone.
- On an even color the saved picture is exactly the preview laid over it.
- A cut to a shape keeps the effect inside the cut.
- A 4K picture with the most drops is done in time.
- The Dinosaur dig passes every background check, with the skeleton and skull counted as turned pieces.
- Offline renders from three cameras: no piece overlaps another or the character.

Not tested in game.
