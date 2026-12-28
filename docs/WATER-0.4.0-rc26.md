# Water: no pale box around a held splash (0.4.0-rc26)

Six of the water effects are splashes and ripples made for characters in water: **Ring of ripples**, **Stepping out of
water**, both **Landing splash** effects, **Diving in** and **Climbing out**. Each has a flat square that always faces the
camera and only bends the picture behind it for about a second, a shimmer at the moment of the splash. Held still with
**Freeze at**, that square stayed on screen as a pale box around the splash.

Portrait Light now switches that square off when the game loads one of these six effects for a placed effect. The rest of
the effect is unchanged: the drops, the bubbles, the spray and the flat ring of the ripples. Nothing is copied or saved: the
change is made to the game's own file in memory as it loads, the same way placed effects are already detached from the
character they were made for. Other effects are left alone, including the Water spell and Big splash, where such squares
are the splash itself.

If the game already had the same effect loaded (for example from a character swimming nearby), it uses that copy and the
square can still show. The Dalamud log then says so for that effect.

## What these effects look like on dry ground

These effects are made for water. Their base is the water surface, and parts of them are meant to be under it: Diving in
sends bubbles down, and Ring of ripples starts one spray cloud 0.5 m below its base. Real water hides those parts; on dry
ground the ground hides them, and a camera below the ground sees them. Falling drops end up there too when an effect is
held late. They are not upside down: turning an effect does not change which way its drops fall.

The puddle's surface lies 0.25 m above the point it turns around, so tilting a puddle in Brio's Object Editor swings it
down through the ground. Turning it left and right keeps it in place.

## Evidence

Read from the game's data: in each of the six effects, the camera- or screen-facing square that bends the picture, the
emitter items that create it (one or two per effect), and its life (Diving in: 30 frames, one second). The checks switch
off every item that creates such a square, in every repeated item block, and leave a flat ripple, a square that does not
bend the picture, drops and child emitters alone; damaged files are read safely. Run on the game's files, it switches off
exactly the items that create the square (1 or 2 bytes per effect).

In game (rc25, user screenshots): the pale box around a Diving in splash held at 0.3 s, at the size and place of that
square. Not yet tested in game: the splashes with the square switched off.
