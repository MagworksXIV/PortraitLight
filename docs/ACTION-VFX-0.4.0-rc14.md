# Whole spells as one object, and hidden effects (0.4.0-rc14)

Follows [placing spell and ability effects](ACTION-VFX-0.4.0-rc13.md). Two things from in-game use of rc13:

## Effects that did not show

Some effects, such as the flower of Afflatus Rapture, did not appear. An effect file can be attached to a character in two
places: on each of its parts, and on its whole timeline. rc13 cleared only the first. 886 of the 2,189 player effects also use
the second, including every effect of Afflatus Rapture; the wings of Temperance, which did show, do not. Both are cleared now,
but only while the game loads the file. That was not enough in game; see [the rc15 notes](ACTION-VFX-0.4.0-rc15.md).

## One click for a whole spell

Actions with more than one effect have an **All** button. It places everything the action shows as one object:

- Each effect starts at its own moment, read from the action's timeline. For Afflatus Rapture the part on targets starts 0.17 s in.
- They repeat together, timed to the one that ends last. Looping, Refresh Interval, speed, pause, intensity, color, moving and hiding apply to all.
- Copies, saved scenes and Favorites keep the whole spell. Official Brio and older versions open such a scene with the first effect only.
- **Casting** effects are left out. Place them with their own button.

Everything appears in one spot, so a spell with a caster and a target side shows both there. To keep them apart, place the parts one by one.

The repeat timer now follows the effect's speed, also when the speed is changed halfway or the effect is paused.

## Evidence

Checked offline against the game's own files: no effect is left attached, 741 of 984 listed player actions get an **All** button,
no part is lost, and all start times match the timelines. The list was rendered outside the game.
Not yet tested in game, including whether the flower now shows. An effect the game still has loaded from before GPose can keep its old attachment.
