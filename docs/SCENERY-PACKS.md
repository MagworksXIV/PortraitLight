# Scenery packs

Portrait Light can show backgrounds from a folder on your own computer, next to its built-in ones.

Status: new in 0.4.0-rc23, unchanged in rc24. Offline checks pass; **not tested in game**.

To add a pack: in the Background section, click **Open the scenery folder** and drag the pack's folder into it. Its backgrounds show up at the end of the Scenery list after a few seconds, while the game is running. Unzip a ZIP first. To remove a pack, delete its folder.

The folder is `Documents\Portrait Light\Scenery`. A pack in it is a folder that holds:

- `scenery.json`, the recipe
- models (`.mdl`), materials (`.mtrl`) and textures (`.tex`) in the game's own formats, with names in small letters

The game loads them under `bgcommon/portraitlight/scenery/<id>/<file>`, so that is what the materials in a model and the textures in a material have to say. This works through a Penumbra temporary mod, so Penumbra has to be installed, with Penumbra integration switched on in Brio's settings. Nothing is uploaded or sent to other players. Portrait Light contains no packs. Only use models you are allowed to use.

A pack that cannot be read is left out, and the Background section says why.

## The recipe

```json
{ "id": "my_pack", "name": "My pack", "sets": [
  { "name": "Garden", "about": "What the panel says about it.", "left": "#FFB347", "right": "#9ADCFF",
    "glow": { "front": 1.4, "up": 2.3, "count": 3, "strength": 0.5 },
    "items": [
      { "do": "wall", "use": ["m_wall"], "name": "Wall", "step": 4, "height": 4 },
      { "do": "pair", "use": ["m_lamp"], "name": "Lamp", "aside": 0.5, "front": 0.8, "turn": 20 } ] } ] }
```

`id` may only have small letters, numbers and `_`; without it the folder's name is used. `left` and `right` are the colors of the rear lights and the glow. `use` names models without `.mdl`, or a group of the game itself such as `bgcommon/hou/outdoor/general/0165/asset/gar_b0_m0165.sgb`. Models face +Z. Sizes are in meters.

| `do` | What it does | Settings |
|---|---|---|
| `wall` | Repeats a piece until it fills the picture | `step` width, `height`, `bottom`, `smallest`, `front`; several models alternate outward from the middle |
| `picture` | One flat picture that fills the view | `step` width, `height`, `bottom`, `behind`, `aside`, `high` (1 keeps its top, 0 its bottom) |
| `floor` | Tiles from the wall to the camera | `step`, `top` height of its surface, `scale`, `behind`, `turn` |
| `plants` | A row, each turned a little differently | `step`, `behind`, `bottom` how deep it stands, `scale`, `shift` |
| `pair` | One on each side of the character | `aside`, `most` largest distance, `front`, `up`, `scale`, `turn`, `along`, `sideways` |
| `one` | A single piece | the same as `pair`; a negative `aside` is left |
| `bulbs` | A row of the game's string lights | `front`, `scale`, `shift` |

`along` moves a `pair` or `one` piece that many meters along its own width (before it is scaled and turned), so two
pieces can be joined, such as a body behind a head: give both the same `aside`, `most`, `front`, `scale` and `turn`.
Set `sideways` to `true` for a pair of models that face to the side instead of the camera: the right one is then turned
to mirror the left (180 minus `turn`), and moved the mirrored way.
