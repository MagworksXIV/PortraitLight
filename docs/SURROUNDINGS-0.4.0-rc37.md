# Surroundings to suit the style — 0.4.0-rc37

The Light page has a new section under the style, **Surroundings to suit the style**. It starts off, because it changes
the zone and not only the lights. When it is on, Portrait Light adds the haze, breeze and wet sheen below for the chosen
style. The note under the switch says why, and how much of each it is adding now.

- **Strength** runs from 0% to 200%. 100% is the amount in the table.
- **Haze**, **Breeze** and **Wet sheen** can each be switched off on their own.
- The breeze is weaker the closer the picture: half for a portrait framing, 80% for half body, and all of it for full
  body. Hair blowing across a close face looks untidy, while a full-length picture shows the clothes moving.
- With water in the picture (Extras, Water), every style makes the character look wet.

| Style | Haze | Breeze | Wet | Why |
|---|---|---|---|---|
| Three-point | — | 25% | — | Clear air like a studio, and a little breeze in the hair |
| Rembrandt | 15% warm | — | — | A faint warm haze, like an old painter's room |
| Loop | — | 20% | — | Clear air keeps the face crisp |
| Butterfly | — | 35% | — | A glamour shot: a fan on the hair |
| Clamshell | — | 35% | — | A beauty shot: a fan on the hair |
| Split | 20% grey | — | — | Keeps the dark half from turning flat black |
| Rim light | 45% cool | 30% | — | Haze shows the light from behind and makes the edge glow |
| High key | 10% white | 30% | — | A pale, airy haze |
| Low key | 35% dark blue | — | — | Swallows what is behind them |
| Cinematic | 50% cool | 30% | — | The beams show, as in a film |
| Neon cyberpunk | 55% violet | 15% | 45% | A rainy neon street |
| Black & amber | 30% amber | — | — | A smoky haze around the warm light |
| Double rim | 40% | 25% | — | Both rim lights show |
| Split with fill | 15% grey | — | — | Softens the shadow side |
| Flat | — | — | — | Nothing is added |
| Badger | 20% grey | — | — | A haze behind the stripes of light |
| Key, fill and hair light | 20% | 45% | — | A breeze lifts the hair for the hair light |

## How it changes the game

- **Haze** is the game's fog, set through Brio's environment override, as Brio's Environment editor does. It only
  ever makes the zone's own fog nearer, thicker and more opaque, never less. It never starts closer than 6 units, so the
  character's face stays clear, and the haze color is blended into the zone's own fog color.
- **Breeze** is the game's wind speed. It is never slower than the zone's own wind, and its direction is left as the
  zone has it. A full breeze is a speed of 1. Ktisis lets the speed run from 0 to 1.5.
- **Wet sheen** is each character's wetness, written to the character the way Brio's appearance editor does, so nobody is
  redrawn. Wetness is never made drier than the character already is.
- Everything is worked out from the zone's own values, kept from before Portrait Light first changed them. Setting the
  same look again changes nothing.
- Switching the section off puts back the zone's fog and wind, and each character's wetness. So does leaving GPose, for
  the fog and wind; outside GPose the game sets wetness itself again.
- Undo, under the lights, puts back the style and settings, and the surroundings follow them.
- If you change the fog or wind by hand in Brio's Environment editor, Portrait Light leaves your change until you next
  change the style or these switches.

## Not yet tested in game

The field meanings come from Brio's and Ktisis's editors. Neither says exactly what each fog field does, so the amounts
are a first guess and the Strength slider is there to correct them. To try it:

1. In GPose, light a character with **Cinematic**, then switch on **Surroundings to suit the style**. The background
   should go hazy while the face stays clear.
2. Change the style to **Flat**. The haze and breeze should go away.
3. Choose **Neon cyberpunk**. The character should look wet, with a violet haze.
4. Switch the section off. The zone's own fog, wind and the character's wetness should come back.
5. Switch it on again, change the style, and press Undo under the lights. The style and its surroundings should go back
   together.
6. Leave GPose. The zone's fog and wind should be as before.
