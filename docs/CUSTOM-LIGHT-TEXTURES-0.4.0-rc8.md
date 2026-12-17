# Light textures from your own pictures (0.4.0-rc8)

A Spot or Flat light can shine through one of your own pictures, as well as through the game textures
described in [LIGHT-TEXTURES-0.4.0-rc6.md](LIGHT-TEXTURES-0.4.0-rc6.md). This has not been tested in game yet.

## Requirements

Penumbra must be running, and **Penumbra integration** must be switched on in Brio's settings (it is by
default). The game can only load textures by game path, so Portrait Light gives each converted picture a
made-up path and asks Penumbra to serve the file from your computer. Without Penumbra, the button is
greyed out.

## Making a texture

1. Select a Spot or Flat light and click its **Texture** button.
2. Under the list, choose the options:
   - **Size**: 256, 512 or 1024 pixels. 512 suits most pictures. 1024 keeps fine detail but takes about 5.5 MB.
   - **B&W**: makes the picture black and white, so the light keeps its own colour and the picture only shapes it.
     Leave it off to tint the light with the picture's colours, like stained glass.
   - **Invert**: swaps light and dark. Use it for a dark shape on a light background.
   - **Keep shape**: adds black bars so the picture is not stretched. Off stretches it to fill the square.
3. Click **Make texture from a picture…** and choose a PNG, JPG, BMP, GIF, TIFF or WebP file, up to
   8192 pixels on each side and 64 MB.

After a few seconds the light shows the picture. The picture appears at the top of the list, with a
preview, so you can put it on other lights. Right-click it in the list to delete it.

## How pictures are turned into light

- White lets the light through, black blocks it, and colours tint it.
- Transparent parts count as black, so a logo on a transparent background shines only where the logo is.
  With **Invert**, the transparent part shines and the logo becomes a shadow.
- A thin black frame is always added, so the edge of the picture does not smear across the cone.
- Making the same picture with the same options again reuses the first texture.
- Grayscale pictures (8-bit gray PNGs, for example) are kept gray. In rc8 they came out red, because Dalamud
  decodes them as a red-only texture; this is fixed in 0.4.0-rc9. On rc8, save the picture as an RGB
  (colour) PNG first; **B&W** does not help there, because it would only see the red channel and come out dim.

## Where things are kept

- Converted textures are stored in `pluginConfigs/PortraitLight/Data/LightTextures`, with a small
  `names.json` holding their names. The original picture is not copied or changed.
- Scenes and light presets save only the made-up game path, such as `bgcommon/portraitlight/light_<hash>.tex`.
  If you share a scene, the other person sees no texture unless they have the same converted file.
- Penumbra lists one temporary mod, **Portrait Light custom light textures**, while the plugin is loaded. It is
  not saved in Penumbra and disappears when Portrait Light unloads.

## Offline checks

The conversion is checked offline: file header, mipmap layout and sizes, the black frame, colour order,
transparency, black and white, invert, proportions, resampling and path rules (14,066 checks in total).
Converted files were also read back with Lumina, the game-data reader Dalamud uses. Whether the game and
Penumbra load them in GPose still has to be tested.
