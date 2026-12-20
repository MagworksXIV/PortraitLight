# Effects that still did not show (0.4.0-rc15)

In rc14, Afflatus Rapture was still invisible when tested. [rc14](ACTION-VFX-0.4.0-rc14.md) had the right kind of bone link, but
removed it at only one moment: while the game loads the file, in GPose, under exactly the expected name. The game reads a file
once and reuses its own copy for as long as it stays loaded. A file that was loaded before GPose, or under another name (which
a mod manager can cause), kept its link.

rc15 also removes the links in the copy the game has loaded, for every effect you place from the Action VFX tab, and then starts
the effect again. It no longer matters when the file was loaded or under which name.

## Why a linked effect is invisible

Read from the game's code: a placed effect belongs to the placed object, which has no character. When a timeline is linked to a
caster or target, the game asks that object for the character, gets none, and does not position the effect. Without the link it
starts the effect at the object itself.

## Safety

`LoadedEffect` first checks that the copy has the expected shape: its size, its timelines (counted in two places) and every list
inside its own memory. If anything differs, for example after a game update, it changes nothing and writes a warning to the log.
A spell you placed may look detached when really cast, until the game loads its effect again.

## Evidence

The layout, the loaded check and the effect of a link were read from the game's code. Afflatus Rapture's particles are of the
same kinds as those of the wings that did show, so a link that was still there is the most likely reason. Why rc14 missed it is
not known. It was not a copy left over from rc13: rc14 also failed after a full restart of the game.

Not yet tested in game. The plugin log has one line for each placed effect:

- "N bone links were still set", N above 0: rc14's edit had not reached the file, and rc15 cleared the links.
- 0 links and the effect is still invisible: the links are not the cause.
- "has not loaded the file" or "looks different than expected": rc15 could not do its work.
