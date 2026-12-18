# Crash after leaving GPose (0.4.0-rc11)

A user's game crashed twice just after leaving GPose. Both reports stop at the same instruction, so it is one bug.

## Cause

The game keeps a list of lights that it checks each frame to see whether they are on screen. A light's visibility
byte also holds the mark for "already in that list" (`0x04`).

Brio hid a light by setting the whole byte to 0, which removed that mark. The next update added the light to the list a
second time, and the game forgot the first entry. When the light was destroyed, only the second entry was removed. The
next frame that checked the first entry read a light that no longer existed, and the game closed.

Leaving GPose destroys every light at once, which is why it happened there. Removing a rig, Undo, or a style with fewer
lamps could do the same.

Portrait Light made this much more likely than Brio alone: it updates each lamp right after setting its visibility, so
switching a lamp off, or using Before, was enough. With Follow on, a hidden lamp gained an entry on every move.

## Change

- Showing or hiding a light keeps the mark (`LightVisibility` in PortraitLight.Core). All of the plugin's show and hide
  controls go through it.
- A hidden light now reads as hidden after an update. Before, it could read as visible again, so Undo could bring back a
  lamp that had been switched off.
- A light that is being destroyed is never updated. When the game removes a light itself, such as a GPose light or an
  edited world light, the plugin drops its pointer. This is a precaution found while reading the code, not the cause of
  these reports.

## Evidence

- Crash location, the mark, the second entry and the single removal: read from the game's code, and consistent with
  both reports.
- The checks include a small model of the game's list. It finds extra entries with the old way of hiding and none with
  the new one.
- Not confirmed: that the user had hidden a lamp before the crash, and the fix itself in the running game.
