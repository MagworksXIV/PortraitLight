# Character outlines and picture borders (0.4.0-rc21)

## Character outline

Uses the outline the game draws around targets: red, green, blue, yellow, orange, magenta or black, one thickness, weapons and
mounts included. Each character can have their own color. The colors come from the game, so there is no free color choice.
The game turns all outlines off while its interface is hidden. Portrait Light turns them back on while one is chosen, so a
target outline can show as well. Everything is reset when the outline is removed or GPose ends.

## Picture and border

Thirteen borders: plain frame, thin line, double line, instant photo, rounded corners, cinema bars, film strip, two-color fade, soft
edges, neon, corner brackets, hearts, stars. Color and width can be changed. The border lies over the picture and does not
make it larger, so parts of the scene at the edge are covered. The preview and the saved file use the same drawing.

- **Save picture** hides the game's interface for a moment, takes the frame the game shows before any plugin window is drawn,
  adds the border and writes a PNG to `Pictures/PortraitLight`. It never replaces a file.
- **Add this border to a saved screenshot** makes a bordered copy there. The original is not changed.
- The game's own screenshot key takes the picture without the border. Effects from ReShade or GShade may be missing from
  **Save picture**; take the screenshot with that tool and add the border to the file.

## Evidence

Read from the game's code: how the outline color is stored, that hiding the interface turns outlines off, and that the function
used to hide the interface is a switch. The checks cover every border at several sizes and widths, the blending and the PNG
files. Not yet tested in game.
