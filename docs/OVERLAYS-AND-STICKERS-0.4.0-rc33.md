# Camera overlays, stickers, stamping screenshots and a T-rex (0.4.0-rc33)

Everything here is under **Picture, border and effects**. It shows while posing, and **Save picture**, **Add … to a saved
screenshot** and **Stamp new screenshots** put it in the file. From the bottom up, a picture gets the lens effect, the
camera overlay, the stickers under the border, the border, and the stickers over it.

## Camera overlays

| Overlay | What it shows |
|---|---|
| Camera viewfinder | Corner marks, a green focus box where a face usually is, and the camera's settings along the bottom |
| Recording | A red REC light, the time and the battery, and your own clip name |
| Live stream | A red LIVE badge, a viewer count, the time, and a caption of your own |
| Date stamp | The date in glowing orange numbers in the corner, like an old film camera |
| Rangefinder | Bright frame lines and a focus patch in the middle |
| Cinema camera | Guides for a 2.39:1 cut, the safe areas, and the camera's settings in the corners |
| Magazine cover | A big title across the top, a second line, the month and a barcode |
| Thirds grid | Lines that split the picture in thirds. It is saved too, so remove it before the last picture |

- The overlays that show words have a **Text** box (the title, for the magazine), and the magazine has a **Second line**.
  Letters are drawn as capitals, and numbers and `. , : ' - / ! ? & + % # ( ) @` work too.
- **Overlay color** changes the color of the marks and words.
- The time and date are when the picture was taken. A saved screenshot uses the time its file was written.

## Stickers

Up to eight: **Heart**, **Hearts**, **Star**, **Sparkles**, **Blossom**, a **Speech bubble** with your own words, or
**Your own picture…** (PNG, JPG, BMP, GIF, TIFF or WebP; see-through parts stay see-through).

- Each one has **Left to right**, **Top to bottom**, **Size**, **Turn**, **Opacity** and a color. **Over the border** puts
  it on top of the border instead of under it. **Add one more like it** copies it a little lower and to the right.
- New stickers start in the corners and along the edges, away from the face.
- Your own pictures are read once and kept as they are, at most 1024 pixels on their longer side. If one cannot be read,
  the section says why and the sticker is left out.

## Stamping new screenshots

**Stamp new screenshots** watches the game's screenshot folder (the one in the game's settings, or the usual one under
Documents, My Games). Each new picture there gets a copy with the shape, border, effect, overlay and stickers in
Pictures, PortraitLight. The screenshot itself is not changed.

- **Only while posing** (on at first) stamps only screenshots taken during GPose.
- **Also watch a ReShade or GShade folder…** adds one more folder, for screenshots taken with them.
- A file is read only once it is fully written. Pictures whose names start with "PortraitLight " and Portrait Light's own
  folder are never stamped, so copies are not stamped again.
- Like the other picture settings, this stays on until the game closes.

## A T-rex for the Dinosaur dig

The game's Dinosaur Skeleton is a T-rex body without its head, and the Dinosaur Skull is the head and neck. The Dinosaur
dig now joins them into one T-rex that stands behind the character, with its head on the left, looking toward the camera.

Scenery packs can do the same with two new settings for `pair` and `one` pieces (see docs/SCENERY-PACKS.md):

- `along` moves a piece along its own width, so a body can be joined to its head.
- `sideways` mirrors a pair of models that face to the side rather than the camera.

## Checks

- Every overlay at several picture sizes: it draws something, the middle stays mostly clear, the same settings and time
  draw the same picture, and the color and words change it. Only the overlays that show the time or date change with them.
- Words are cleaned to what the font can draw and capped.
- Every sticker, turned three ways, stays around its place. It moves when moved, covers more when bigger and less when
  fainter. Under and over the border work as named.
- A picture of your own is drawn where its sticker is and turns with it. Its see-through parts stay see-through, and a
  picture that cannot be read is left out. A big picture is made smaller without darkening its edges.
- On an even color, the saved picture is exactly the preview laid over it, with a lens effect, a border, an overlay and
  stickers. A cut to a shape works too.
- A 4K picture with eight of the biggest stickers and a magazine cover is done in time.
- Joined pieces: a body stays joined to its head at every size and distance, a sideways pair mirrors properly, and the
  Dinosaur dig makes one T-rex. Offline renders from three cameras: no piece overlaps another or the character.

Not tested in game.
