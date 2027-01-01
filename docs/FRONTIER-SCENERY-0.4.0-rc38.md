# Frontier scenery — 0.4.0-rc38

The Background section's Scenery list has fourteen new sets at the end, one for each kind of place on a frontier world.
Each is built from the game's own housing furniture, like the other built-in sets, so nothing is downloaded or
shipped: Portrait Light only names the game's models. Each set also brings a pair of rear light colors that suit it.

| Set | What stands around the character | Rear lights |
|---|---|---|
| Frontier city | Bright metal walls, tall shelves, a vending machine, lampposts and neon strips | `#4FD3FF` `#A0C8FF` |
| Frontier forest | An ivy wall, tall trees, mossy rocks, a fallen log and path lights | `#9BE06A` `#FFE2A0` |
| Frontier caves | Dark stone, clusters of red crystal and braziers | `#FF8A3D` `#FF5A3A` |
| Frontier mines | Factory walls, steel pillars, crates, a locker and work lamps | `#3FE0C5` `#FFB347` |
| Frontier ruins | Old stone with cracked arches, tall stone pillars and pale wall lamps | `#E8508A` `#8A5CFF` |
| Frontier temple | Marble arches, slender stone pillars, a marble fountain and crystal lanterns | `#7FE0E8` `#FFE2A0` |
| Frontier spaceship | Machine walls, steel lockers, safety lamps and blue light strips | `#6FB2FF` `#C8D8FF` |
| Frontier jungle | An ivy wall, palms, broad banana leaves, red flowers and a mossy rock | `#FFB547` `#7FE0A0` |
| Frontier mountain | Stone arches onto ice, snow-dusted trees and rocks | `#A9D6FF` `#E8F0FF` |
| Frontier seaside | White arches, island palms, a parasol and path lights | `#7FD8FF` `#FFE0AC` |
| Frontier seabed | A dark wall, a great aquarium, coral and jellyfish lamps | `#48F2E3` `#3A7FFF` |
| Frontier tower | Factory walls, pipes, lockers and light strips | `#FF5A5A` `#FFB347` |
| Frontier crater | Warm stone walls, desert trees, boulders and a campfire | `#E8A25C` `#FF7A4A` |
| Frontier desert | Sandstone arches, cacti, glowing violet crystals and path lights | `#B07CFF` `#FFD27A` |

They go well with the Frontier themes of the same name, but either can be used alone.

## How they were checked

- The sets are in `src/PortraitLight.Core/Backdrops.cs`, in the same form as a scenery pack's recipe.
- Every built-in check for backgrounds runs on them too: at three distances, two sizes and both picture shapes,
  the wall fills the picture without gaps, the pieces face the camera and stay in the picture, and no two sets are the same.
- The pieces were placed by their measured sizes, and an offline clash check found no piece inside another, inside a
  wall or inside the character.

## Not yet tested in game

1. In GPose, Background, Scenery: the fourteen Frontier sets are at the end of the list.
2. Choose each one, in a full-body and a close-up framing. The furniture loads, stands on the floor, and nothing
   passes through the character.
3. Match the lights: the rear lights take the set's two colors.
4. Leave GPose: all the furniture is gone.
