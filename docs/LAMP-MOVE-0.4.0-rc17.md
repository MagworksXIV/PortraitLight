# Moving portrait lights by hand (0.4.0-rc17)

A user could not move or turn a portrait light, even with Live follow off: the first drag threw it somewhere else, to a yellow
dot, and Ctrl+Z did nothing. Narrowing the beam moved the guide lines but did not take the light off a wall.

## Causes

- **The jump and the dead Ctrl+Z.** A light is created at the camera and then put in its place. Brio's editor keeps its own copy
  of the position, and nothing told it about the second step. The yellow dot was that old copy. The first edit started from it,
  and Undo went back to it.
- **Live follow** wrote position, range, falloff and shadow settings over those set by hand, several times a second. 0.4.0-rc16
  fixed this for color and brightness only.
- **The wall.** The game does use the beam angle, and Portrait Light does not overwrite it. A portrait setup has three lights, and
  lights you did not switch to Spot are Point lights, which shine in every direction. One of those most likely lit the wall.

## Change

- The editor, its dot, Undo and Reset now start from where the light really is.
- A light you move, turn or change by hand stays that way, also with Live follow on. It shows "moved" in the Lights list.
- **Recalculate**, and the settings that place the lights (Style, framing, Distance, Key height, Mirror, alignment), put moved
  lights back. Brightness, color and shadow settings do not move anything.
- The undo button beside a light puts that one light back. Ctrl+Z in Scene undoes the last move.
- Switching a light off in Scene now stays too.
- The tab says that Point lights also hit walls.

## Evidence

The causes were read from the code, and from the game's code for the beam angle. The rules for keeping edits are covered by the
offline checks; the part inside Brio's editor is not. Which light hit the user's wall is a guess. Not yet tested in game.
