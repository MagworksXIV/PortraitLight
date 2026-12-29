# More lighting styles (0.4.0-rc28)

rc28 compares Portrait Light with the 24 usual studio portrait setups and adds the ones it was missing. Rembrandt is
unchanged.

## Already there

| Studio setup | In Portrait Light |
|---|---|
| Rembrandt with a softbox, an umbrella or a honeycomb grid | Rembrandt; the modifier is Distance, and Focus with Beam width |
| Split, Loop, Butterfly, Clamshell | The styles of the same name |
| Key with a close or far softbox | Distance |
| Loop with a rim light | Loop, with Rim |
| Key and fill | Three-point with Rim at 0 |
| Hard key with kickers | Double rim with the Soft white pair |
| Coloured gels | Neon cyberpunk |

## New

- **Broad lighting** (Lighting section, for Rembrandt, Loop, Split and Split with fill). Auto Light lights the far cheek,
  with the shadow side toward the camera (short lighting), as before. Broad lighting switches to the cheek turned toward
  the camera. Switching it moves the key across. Split now also picks its side when the head is turned.
- **Split with fill.** Split, with a fill on the dark side at the strength of Fill. Split itself keeps its dark side
  almost black.
- **Flat.** Two equal lights 45° to each side at head height: an even face with almost no shadows. Fill below 0.3
  makes one side weaker.
- **Badger.** Two equal lights to each side, a little behind the character, so the light wraps both cheeks and the middle
  of the face stays darker. Fill adds a soft front light. The lights are named Left side and Right side as the camera
  sees them.
- **Key, fill and hair light.** Key and fill as in Three-point, with a light above and behind the head instead of the
  rim. Rim sets the hair light.
- **Background light** (Light levels, 0 to 3, off by default). One more light, behind the character as the camera sees
  them, pointing further back and a little up, so it lights the wall or scenery behind and not the character. It is
  always a wide beam, also with Focus, and Auto Color leaves its color alone. Choosing High key turns it on at 1, unless
  it was set by hand.

Old presets keep their style, have no background light and stay short.

Checked offline (305,174 regression assertions, panel preview). Not tested in game.
