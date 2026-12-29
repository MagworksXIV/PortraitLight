# Furniture rooms instead of phasmascape pictures (0.4.0-rc31)

Fifteen backgrounds were each one big phasmascape picture: nine added in rc29 and six from rc20/rc21. In game they
looked flat, so rc31 replaces all fifteen with rooms built only from furniture and yard pieces, like Starlight
Celebration and the Tavern. No built-in background uses a phasmascape any more. Scenery packs can still use pictures.

The nine from rc29 (after Hearts and balloons in the list):

| Background | What stands there |
|---|---|
| Lominsan harbor | Riviera wall, a ship's wheel and a mounted marlin on the wall, two floor lamps |
| Ul'dahn courtyard | Oasis arches, two potted maguey, two brass floor lamps |
| Ice palace | Unmelting Ice wall, two crystal clusters, two crystal wall lanterns, a crystal garland |
| Doman garden | Oriental screen in front of a Hingan wall, an indoor waterfall, a Doman dogwood, a stone lantern |
| Greenhouse | Lattice planter wall in front of an ivy wall, two potted orange trees, an umbrella fig, a dragon tree |
| Sharlayan study | Hannish bookshelf wall, a star globe, a globe, two pendant lights |
| Ishgardian hearth | Stone wall, a deluxe manor fireplace, two Ishgardian shelves, two candelabra |
| Garlean workshop | Factory grate in front of a stone wall, wall pipes, a Garlean stove, a tool board, two work lamps |
| Moonlit room | Dark poplar wall, two moonlit windows, a clock window, two candelabra |

The six older ones keep their places in the list (after Ivy wall and string lights), under new names:

| Was | Now | What stands there |
|---|---|---|
| Full moon | Toy room | Window wall with a flower wall behind the windows, a big stuffed moogle, a stuffed carbuncle, a stuffed chocobo and tonberry, a moogle balloon |
| Northern lights | Crystarium hall | Marble walls and arches with marble behind them, two stained crystal panes, two flower lamps, two Lakeland trees |
| Crystal Tower at night | Allagan laboratory | Enigma machinery wall, a Crystal Tower model, two Allagan terminals, two crystal clusters |
| Kugane at night | Kugane tea house | Hingan wall with round windows and a Hingan wall behind them, paper lanterns, wind chimes, two stone lanterns, a bonsai |
| Sunny beach | Beach hut | Wooden wall, two palms, two roselle bushes, two rattan lamps, a beach chair |
| Red sunset | Gold Saucer arcade | Dark wall, the Moogle's Paw machine and two more game machines |

Some walls can be seen through: the lattice planters, the factory grate, the top of the Oriental screen, the windows of
the window walls and the marble arches. Each has a solid wall behind it, so the place where you stand does not show
through. The Throne room from rc29 had open marble arches too; it now has marble behind them.

As before, the backgrounds only name the game's own furniture; no game file is in the plugin. Choose one under
Background and click "Place it and match the lights".

Checked offline: the regression checks lay out every set from many camera positions and check that nothing stands
before the character, every wall layer fills the view without gaps, and everything faces the camera. A model clash check
and renders from full-body, low and close-up cameras showed no overlaps. Not tested in game.
