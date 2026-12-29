# More backgrounds from the game's own furniture (0.4.0-rc29)

Fourteen more built-in backgrounds, all made from FFXIV housing furniture that every player's game already has. Portrait
Light only names the game files; it does not include or change them. They work like the earlier backgrounds: Distance,
Size and Glow apply, and "Place it and match the lights" gives the character a double rim in the set's two colors.

| Background | What is in it |
|---|---|
| Azim Steppe, Royal Menagerie, Sea of Clouds, Urth's Fount | The phasmascape picture of that place, filling the view |
| The Goblet, Mist, Empyreum | The phasmascape of the housing district |
| Lavender Beds | Its phasmascape, with a row of lupins in front |
| Shirogane | Its phasmascape, with two stone lanterns |
| Starlight Celebration | A log cabin wall, a Starlight tree, string lights, a wreath and a snowman |
| All Saints' Wake | A stone wall, a pumpkin tower, haunted pumpkins, pumpkin candles and pennants |
| Tavern | A wooden wall, a back bar with bottles, wine barrels and candles |
| Hingan room | Hingan paper walls, wall scrolls, hanging paper lanterns and floor lamps |
| Throne room | A marble hall with arches, a throne, banners and candles |

The sets are written as recipes in `Backdrops.Sets`, in the same form as a scenery pack's `scenery.json` (see
SCENERY-PACKS.md), so they are laid out by the same code. The picture-only sets keep the lower part of a district
picture when the view is too wide to show all of it.

Three phasmascapes are not used: Azure Sky, Starry Sky and Sunset (1267, 1268, 1372) are flat ceiling pieces, not
pictures on a wall. Phasmascapes from crossover events are left out.

Checked offline: the regression checks place every set at three distances, two sizes and many camera angles; an
offline render with the game's textures from three cameras; and a check for pieces running into each other or into the
character. Not tested in game.
