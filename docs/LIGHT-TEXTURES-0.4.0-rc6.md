# Light textures and resizable windows — 0.4.0-rc6

## Light textures

A Spot or Flat light can shine through a game texture, like light through a window. Photographers call
the cut-out a *gobo*.

1. Select a light in Brio and set its type to **Spot** or **Flat**.
2. Click **Texture: None** under the angle sliders.
3. Pick a texture from the list, or search for one by name or path.
4. To use any other game texture, type its game path (it ends in `.tex`) and press **Apply**.
5. To remove it, right-click the button or choose **None**.

Portrait Light's own lights (named "Portrait Light / Key", "Fill" and so on) are Point lights. Select one in
Brio and switch it to Spot to give it a texture. From rc7 it keeps the Spot type and the texture when the rig
updates, and it is aimed at the subject. In rc6 the rig turned it back into a Point light straight away, so the
Texture button never appeared.

Tips:

- Aim the light at the subject or a wall. The pattern follows the light's cone, so a narrow cone gives a
  sharp, small pattern.
- Colour and intensity work as usual. A warm colour through a window texture gives a sunset look.
- Point and World lights cannot project a texture, so the button is hidden for them.

The texture is saved with scenes and light presets as a game path. Disk paths are refused, so a saved
scene never contains a folder from your computer. A texture that only a mod adds (one not in the
base game files) cannot be entered.

### Where it comes from

The 88 named textures are Ktisis's list (`Data/Library/gobos.csv`, GPL-3.0, by the Ktisis
contributors), copied unchanged. Portrait Light is also GPL-3.0, so this is allowed with credit; see
CREDITS.md and THIRD-PARTY-NOTICES.md. The game hook that loads the texture was already in Brio but
unused. Portrait Light now uses it and adds clearing and replacing a texture. Ktisis's light editor
showed how to clear one.

Checked offline on 2026-12-14:

- All 88 paths exist in the installed game data. Every texture is DXT1, from 128×256 to 1024×1024.
- Brio's texture hook and Ktisis's match the same function in the installed game, `ffxiv_dx11.exe`.
  So does the path classifier.
- 20 new offline checks cover path cleaning, refusal of disk paths and the bundled list.

Not yet tested in game: whether textures show, clear and reload correctly.

## Resizable windows

The Brio main window used to size itself to its contents at a fixed width of 280. You can now drag
any edge to resize it, between 280 pixels wide and 1200. It opens at 280 × 700 the first time and
then keeps the size you choose. The Light window and the undocked entity window can also be made
larger, up to 1200 wide (they were limited to 355 and 400).
