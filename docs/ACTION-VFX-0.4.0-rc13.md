# Placing spell and ability effects (0.4.0-rc13)

Brio could already place effects as objects, but its catalog only listed scenery. The Object Catalog now has an
**Action VFX** tab with the effects of every spell and ability, for example the flower of Afflatus Rapture.

1. In GPose, open the Scene tab, press **+** (Spawn New) and **Open Object Catalog**, then choose **Action VFX**.
2. Search by name or pick a job. Tick **Enemies, items and other actions** for everything else in the game.
3. Choose an effect. It appears at your character, named after the action. Right-click a button to add it to Favorites or copy its path.

**Effect** is the action itself, **Target** is what appears on those it hits, and **Casting** plays while casting.

## How placed effects play

- An effect that ends repeats by itself, timed to its own length. Turn this off with **Looping**, or change **Refresh Interval**.
- A chosen speed now lasts. It used to be lost whenever the effect repeated or was moved.
- **Pause** holds an effect. It stays held while you move it, though some effects only show at the new place after you press play.
- Copies and saved scenes keep looping, interval, speed and intensity. A paused effect starts playing when a scene loads.
  Official Brio and older versions can still open these scenes.

## Limits

- Only you see placed effects. Sync plugins do not send them.
- Effects are detached from bones, so one made of parts on hands, weapon or target shows them all in one spot.
- If the game still has an effect loaded from before GPose, it may keep its old attachment. After GPose, a spell you placed may
  look detached until the game loads its effect again.
- Effects of paid expansions are not listed on a free trial account.

## How it works

`ActionEffectCatalog` reads the Action sheet and the action timelines (.tmb) from the player's own game files; nothing from
the game is included here. Where to look follows VFXEditor (MIT). `EffectFile` reads an effect's length and clears the bone
links of all its parts. Brio cleared only the first part of each block, which left 1,141 of 2,189 player effects partly attached.

## Evidence

All 2,189 player effect files were found and read offline: none missing, and only the bone links changed. rc13 missed a second
kind of link, so some effects did not show; see [the rc14 notes](ACTION-VFX-0.4.0-rc14.md). Replaying resetting the speed was confirmed in the game's code. The list was rendered outside the game.
Placing and repeating have since been seen working in game. Lengths assume 30 frames a second; if an effect is faster, there is a gap before it repeats.
