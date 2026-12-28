# Water: puddles, ripples, splashes and drops (0.4.0-rc25)

rc26 switches off the square that showed as a pale box around a held splash: see WATER-0.4.0-rc26.md.

The **Water** section in the Portrait Light tab places water at the chosen character's feet, made from the game's own water
and effects. Everything goes into a **Water** folder in Scene, where Brio's Object Editor can move, turn or delete each piece.
Only you see it, and it is gone when GPose ends.

## Puddles

**Place a puddle** lays a round piece of the game's water on the ground under the character. It is the water surface of a
small garden basin in Kugane, so it ripples and reflects like the game's ponds. **Size** sets its width (0.3 to 8 m),
**Stretch** makes it oval, **Turn** turns the long side, and **Height** lifts it above the ground (0 to 0.3 m) where uneven
ground would cover it. The sliders change the newest puddle and keep it where it was moved to; **Add another puddle** places
one more. Water is clear when looked at from above: it shows most from a low camera, against lights and in reflections.

## Water effects

Seventeen game effects: ripples (the ring around a swimmer, wading steps, stepping into and out of water), splashes (landing
in water, diving, sea spray, three scenery splashes, the Water spell) and drops (dripping wet, falling drops, a watering can).
**Place this effect** puts the chosen one at the character's feet, on the puddle if there is one.

**Freeze at** holds an effect still that long after it starts, so ripples stop at one size and the drops of a splash hang in
the air. Each effect has a suggested time; Off keeps it playing. Changing it plays the newest effect again to the new moment,
and **Play the effects again** replays all of them. The freeze uses speed 0, which keeps every particle where it is; the
game's own pause ends an effect instead.

Brio's Object Editor has **Freeze at** for every placed effect too, not only water, and saved scenes keep it.

## Evidence

In game (rc23, one test): a Kugane pond surface placed as a Brio world object 1 m above the ground appeared to be drawn. With it
shown, a hazy line crossed the character at its height and everything under it looked murkier; hidden, it was clear. The
puddle model uses the same material. Read from the game's data: all 17 effects and the model exist, the model is a flat
16-sided surface 1.05 m across lying 0.253 m above its origin, and the effects' lengths. The checks cover the puddle's size,
length, turn, height above the ground, reading the ground back after a move, and freezing within one frame at every speed.

Not yet tested in game: the puddle at puddle size, whether character effects such as wading ripples look right without a
character in water, the suggested freeze times, and freezing.
