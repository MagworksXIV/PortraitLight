# Frontier themes — 0.4.0-rc38

Settings, Brio's Theme, has a new group of themes under **Frontier**: fourteen glass themes, one for each kind of place
on a frontier world. Each has its own window, card and input colors, frame lines and accent. The cards are frosted glass
that shows a little of the game behind, like the other glass themes, and the Glass tint slider works on them too.

| Theme | Window | Accent | Looks like |
|---|---|---|---|
| Frontier City | `#0B1630` | `#4FD3FF` | Deep navy glass with cyan frames, like the consoles of a colony ship |
| Frontier Forest | `#0C1A12` | `#9BE06A` | Deep green glass and leaf green, like sunlight through tall trees |
| Frontier Caves | `#1C0E0A` | `#FF8A3D` | Dark rock and a glowing orange, like lava in a cave |
| Frontier Mines | `#10161A` | `#3FE0C5` | Gunmetal and teal signal lights, like a mine run by machines |
| Frontier Ruins | `#150A18` | `#E8508A` | Shadowed violet and a crimson glow, like ancient ruins far below |
| Frontier Temple (light) | `#E8E4DA` | `#2B7A86` | Pale marble, gold trim and teal, like a temple in the sun |
| Frontier Spaceship | `#121519` | `#6FB2FF` | Brushed steel and blue running lights |
| Frontier Jungle | `#0A1A17` | `#FFB547` | Dense teal green and a flash of orange |
| Frontier Mountain | `#141B24` | `#A9D6FF` | Cold slate and snow blue |
| Frontier Seaside (light) | `#F2EAD7` | `#1B7FA8` | Warm sand and ocean blue |
| Frontier Seabed | `#04141C` | `#48F2E3` | Deep-sea navy and a glowing aqua |
| Frontier Tower | `#140C0E` | `#FF5A5A` | Dark steel and red alert lights |
| Frontier Crater | `#1C120C` | `#E8A25C` | Dusty red earth and sandstone |
| Frontier Desert | `#1A160C` | `#42D3C3` | Dark ochre and turquoise, like an oasis underground |

## How they are made

The colors are in `src/PortraitLight.Core/ZoneLooks.cs`: seven per theme (window, card, input, frame, accent, text and
links). The rest is worked out from those: secondary and tertiary text are the text blended toward the window, the
switch and focus ring use the accent, the lines and fills use the frame color, and the ink on the accent is white or
near-black, whichever reads better. `src/BrioExtension/Ui/GlassThemes.cs` turns them into Glasswork looks with
rounded, frosted panes. Glasswork itself is not changed.

The checks measure every theme the way Glasswork's own contrast audit does. Text and links need 4.5:1 and tertiary text
3:1 on the window, the cards and the inputs; the ink on the accent, the four status colors, the focus ring and the switch
need 3:1. All fourteen pass.

## Not yet tested in game

1. Settings, Brio's Theme: the list has a **Frontier** group between the glass themes and Classic Brio.
2. Choose each theme. Brio's windows and the Portrait Light tab both change, the text is easy to read, and the cards
   show the game through frosted glass.
3. Move the Glass tint slider: the glass gets clearer or more solid.
4. Restart the game: the chosen theme is kept.
