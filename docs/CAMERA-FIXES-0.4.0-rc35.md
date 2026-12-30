# Camera fixes — 0.4.0-rc35

Fixes for the camera angles and picture matching added in rc34, after the first test in the game.

## The lens

In rc34 the camera went to the right place and pointed the right way. Its lens was wrong, so the character was too big,
too small or off the screen. The game eases its lens to a new setting over several frames. rc34 measured it one frame
after each change, read a lens that was still moving, and went the wrong way until Brio's limit.

- Now each step waits until the lens has stopped moving before it measures. Then it learns how far the lens moves for
  each step of Brio's field of view.
- Once it knows a setting below the lens wanted and one above it, it closes in between them. This works even while the
  game holds its lens at its narrowest or widest.
- If the game cannot give the lens, the camera is placed again for the lens it gives, so the character still fills the
  frame as the angle says. The Camera section says so.
- dalamud.log gets a "Portrait Light lens" line for each placement: the lens wanted, the lens the game shows, and each
  step taken. The "Portrait Light camera check" line then says where the head lands.

## Matching a picture with one mark

A close drawing of the shoes shows only the feet, so rc34 could not match it: it needed two marks. Now one mark is
enough. The next part of the body is taken to be just outside the picture: the knees above it for the feet, or the
waist below it for the head. Mark the horizon too, so the camera's height is known. The section says the match is a
guess.

## Small fixes

- The Horizon tilt slider showed "%.0f°" instead of its value. The guide's How strong slider had the same fault.

## Checks

- The lens is reached against a simulated game lens in 189 cases. The game turns it either way, by half to two and a
  half times Brio's setting. It eases quickly or slowly, and shows the change at once or four frames late. Each case
  takes a few seconds at most.
- A lens past what the game allows stops at the game's widest. A game that does not change its lens is noticed.
- Every angle, re-placed for a lens 18°, 60° or 100° high, still has the head where the angle puts it.
- Only the feet marked, with three lenses, with and without the horizon: the feet land on the mark, the knees are just
  above the picture, and the camera is low and close to the shoes. Only the head marked: the waist is just below the
  picture, at eye level.

Not tested in game.
