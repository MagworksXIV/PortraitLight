# Portrait Light 0.4.0-rc38

Unofficial modified Brio build, based on work by Minmoose, Asgard and Brio contributors.
Release candidate, prepared 2026-12-30. **The changes in this version, Focus from rc18 and the fixes from rc17, rc16, rc15 and rc11 have not been tested in
game.** Placing and repeating spell effects worked in game in rc13, Double rim with fixed colors placed its lights in rc19, and backgrounds worked in rc20. If something misbehaves, 0.4.0-rc20 is on the releases page.

## Changes since 0.4.0-rc1

- **Frontier themes and scenery (new in rc38).** Brio's Theme setting has a new **Frontier** group: fourteen frosted
  glass themes, one for each kind of place on a frontier world (city, forest, caves, mines, ruins, temple, spaceship,
  jungle, mountain, seaside, seabed, tower, crater and desert), each passing the same contrast checks as the other glass
  themes. The Background section's Scenery list has fourteen matching sets at the end, built from the game's own housing
  furniture, each with rear light colors that suit it. Details: docs/FRONTIER-THEMES-0.4.0-rc38.md and
  docs/FRONTIER-SCENERY-0.4.0-rc38.md.
- **Surroundings to suit the style (rc37).** The Light page has a new section, off at first: **Surroundings to
  suit the style** adds a haze, a breeze and a wet sheen that suit the lighting (a haze for Cinematic, Rim and Low key,
  a breeze in the hair for Butterfly and Clamshell, a violet haze and a wet look for Neon cyberpunk, nothing for Flat),
  and says why. Water in the picture makes the character look wet. Strength and each part can be changed; switching it
  off puts back the zone's fog and wind and the character's wetness, and Undo steps back with the style. Details:
  docs/SURROUNDINGS-0.4.0-rc37.md.
- **Cameras and lights that suit each other (rc36).** Scene, Camera: **Lighting to suit the angle** lights the
  character with a style that suits the angle placed (Loop for a close-up, Rembrandt for three-quarter, Double rim for a
  worm's eye and so on), and says why. The Light page has **Camera to suit it**, which places the angle that shows the
  chosen lighting best and keeps the lighting. Details: docs/CAMERA-LIGHT-PAIRS-0.4.0-rc36.md.
- **Camera fixes (rc35).** In rc34 the camera went to the right place but with the wrong lens, so the character
  was too big, too small or off the screen. The lens is now set by waiting for the game's lens to settle at each step;
  if the game cannot give the lens, the camera is placed again for the lens it gives. Matching a picture works with one
  mark, such as a close drawing of the shoes. The Horizon tilt and How strong sliders show their values. Details:
  docs/CAMERA-FIXES-0.4.0-rc35.md.
- **Camera angles, matching a picture, pages and outlines for each character (rc34).** The Portrait Light tab
  has Scene, Light and Extras pages. Scene, Camera moves Brio's free camera to one of twelve angles (close-up to worm's
  eye, bird's eye, profile, Dutch tilt, selfie and more), worked out from the character's own body, then lights again.
  Match a picture: mark the head, waist, knees, feet and horizon on a drawing or photo, and the camera moves to show your
  character the same way, with the picture laid faded over the game as a guide. Character outline gives everyone in the
  scene their own color. Details: docs/CAMERA-ANGLES-0.4.0-rc34.md.
- **Camera overlays, stickers, stamping screenshots and a T-rex (rc33).** Under Picture, border and effects:
  eight camera overlays (viewfinder, recording, live stream, date stamp, rangefinder, cinema camera, magazine cover and a
  thirds grid), up to eight stickers (hearts, a star, sparkles, a blossom, a speech bubble or a picture of your own), and
  Stamp new screenshots, which saves a copy of every new game screenshot with all of it. The Dinosaur dig's skull and
  skeleton are joined into one T-rex, and scenery packs can join pieces with `along` and `sideways`. Details:
  docs/OVERLAYS-AND-STICKERS-0.4.0-rc33.md.
- **Lens effects and a dinosaur dig (rc32).** The Picture section, now **Picture, border and effects**, has a
  lens effect under the border: rain on the lens, rain on a window, fine drizzle, a steamed-up window, a frosted window,
  snow on the lens, a dusty lens, bokeh lights, a light leak or film grain. It shows while posing and goes into saved
  pictures. Rain drops bend the scene behind them. A new built-in background, Dinosaur dig, has the game's dinosaur
  skeleton and skull, Turali pillars, cycads, giant ferns and eggs. Details: docs/LENS-AND-DINOSAURS-0.4.0-rc32.md.
- **Furniture rooms instead of picture backgrounds (rc31).** The fifteen backgrounds that were one big
  phasmascape picture are now rooms built from the game's own furniture: Lominsan harbor, Ul'dahn courtyard, Ice palace,
  Doman garden, Greenhouse, Sharlayan study, Ishgardian hearth, Garlean workshop, Moonlit room, Toy room, Crystarium
  hall, Allagan laboratory, Kugane tea house, Beach hut and Gold Saucer arcade. Walls that can be seen through have a
  solid wall behind them, and the Throne room's open arches now have marble behind them. Scenery packs can still use
  pictures. Details: docs/BACKDROPS-0.4.0-rc31.md.
- **Dimmer Auto Light and quick brightness steps (rc30).** Auto Light now starts at brightness 0.6 instead of 1.
  A row of quick steps (10% to 100%, closer together at the dim end) sits above the Brightness slider, which still
  goes to 5. Saved presets keep their brightness. Details: docs/BRIGHTNESS-0.4.0-rc30.md.
- **More backgrounds and folding sections (rc29).** Fourteen more built-in backgrounds made from the game's own
  housing furniture: the Azim Steppe, Royal Menagerie, Sea of Clouds, Urth's Fount, Goblet, Lavender Beds, Mist,
  Shirogane and Empyreum phasmascapes (replaced in rc31 by furniture rooms), and Starlight Celebration, All Saints' Wake, Tavern, Hingan room and Throne room
  sets. Every section of the Portrait Light tab can now be folded away under its title, like Advanced. Details:
  docs/BACKDROPS-0.4.0-rc29.md.
- **More lighting styles (rc28).** Four new styles: Split with fill, Flat, Badger, and Key, fill and hair
  light. **Broad lighting** (for Rembrandt, Loop and Split) lights the cheek turned toward the camera instead of the far
  one. A **Background light** under Light levels lights what is behind the character; High key turns it on. Rembrandt
  and older presets are unchanged. Details: docs/STYLES-0.4.0-rc28.md.
- **Panel order, Undo and outlines (rc27).** The Portrait Light tab keeps the lighting together at the top:
  Subject, Lighting, Light levels (was Adjust, with Brightness), Color from the scene, Lights, Presets and Advanced, then
  Character outline and Picture and border, then Background and Water last. Wide windows keep that order, one column
  after the other. Undo now puts the settings back along with the lights (before, the sliders stayed on their new
  values), also before the first Auto Light, for up to 30 steps. The Black outline is gone: the game draws it as a
  magenta glow with green patches. Details: docs/PANEL-0.4.0-rc27.md.
- **No pale box around a held splash (rc26).** Six water effects made for characters (Ring of ripples, Stepping out
  of water, both Landing splashes, Diving in and Climbing out) have a square facing the camera that shimmers for about a
  second. Held still with Freeze at, it showed as a pale box around the splash. It is now switched off as the game loads
  the effect; the drops, bubbles, spray and ripple ring are unchanged. Details: docs/WATER-0.4.0-rc26.md.
- **Water (rc25).** A Water section places puddles of the game's own water at the character's feet, with size,
  stretch, turn and height, and 17 game water effects: ripples, splashes and drops. **Freeze at** holds an effect still at
  a chosen moment, so ripples stop at one size and splash drops hang in the air; Brio's Object Editor has it for every
  placed effect, and saved scenes keep it. Details: docs/WATER-0.4.0-rc25.md.
- **Picture shapes and more borders (rc24).** **Picture shape** cuts the saved picture to square, portrait 4:5 or
  2:3, phone 9:16, landscape 3:2, wide 16:9, ultrawide 21:9 or a custom shape, and **Crop position** chooses which part of
  the scene is kept. While posing, the part that will be cut off is darkened. **Border size** (was Border width, now 0.4 to
  5) makes the whole border bigger or smaller, not only its lines. Ten more borders: sparkles, crescent moons, cherry
  blossoms, scalloped edge, stitched, torn paper, washi tape, comic dots, camera viewfinder and checkerboard. Details:
  docs/PICTURES-0.4.0-rc24.md.
- **Scenery folder (rc23).** Backgrounds can come from scenery packs in Documents/Portrait Light/Scenery as well as
  from the game's furniture. **Open the scenery folder** in the Background section opens it. A pack dropped in shows up at
  the end of the Scenery list after a few seconds, without restarting the game, and a deleted one leaves it. Packs need
  Penumbra, stay on your computer, and only you see them. Portrait Light comes with no packs. How to make one:
  docs/SCENERY-PACKS.md.
- **Crash on entering GPose (fixed in rc22).** Updating plugins while the game is running can leave no room for one of the
  plugin's game hooks. Portrait Light then stopped halfway through starting, and the game crashed on entering GPose. The hook
  that failed is gone, because it was only used by a debug page. If the plugin cannot start for another reason, it now stops
  completely and says so, and a game restart brings it back. **Restart the game after updating.** Details:
  docs/GPOSE-ENTRY-CRASH-0.4.0-rc22.md.
- **Character outlines (rc21).** Give a character the game's own outline in red, green, blue, yellow, orange, magenta
  or black, each character their own or everyone the same. It stays on when you hide the game's interface. The colors and the
  thickness are the game's.
- **Picture borders (rc21).** Thirteen borders, such as instant photo, film strip, cinema bars, neon and hearts, with
  color and width, shown over the game while you pose. **Save picture with this border** saves the scene without the
  interface or plugin windows to Pictures/PortraitLight. **Add this border to a saved screenshot** makes a bordered copy of a
  picture you already have. The game's own screenshot key does not include the border, and ReShade or GShade effects may be
  missing from the saved picture. Details: docs/PICTURES-0.4.0-rc21.md.
- **Fifteen more backgrounds (rc21).** Cherry blossoms, wisteria garden, autumn leaves, bamboo and lanterns, ivy wall
  and string lights, full moon, northern lights, Crystal Tower at night, Kugane at night, sunny beach, red sunset (these six
  pictures became furniture rooms in rc31), stained
  glass, library, neon bar, and hearts and balloons. Details: docs/BACKDROPS-0.4.0-rc21.md.
- **Backgrounds (rc20).** The Portrait Light tab can place scenery made of the game's own furniture behind the
  character: curtain and string lights, string lights, hedge and string lights, flower wall, neon wall or photo studio. It
  fills what the camera sees, and **Place it and match the lights** also lights the character in its colors. Distance, size,
  glow and some wall colors can be changed. Only you see it, and it is gone when you leave GPose. Details:
  docs/BACKDROPS-0.4.0-rc20.md.
- **Double rim warms the face (rc20).** The face light was plain white whatever the rear colors were, so Gold still
  gave pale skin. It now takes on what the two rear colors share; **Color on the face** sets how much.
- **Auto framing (rc20).** Portrait framing left the legs dark in a wider picture. Auto, the new default, lights as much
  of the body as the picture shows when you click Auto Light or Recalculate. Saved presets keep their own framing.
- **Objects kept up to date (rc20).** After an object was deleted, others could stop updating, so furniture could stay
  uncolored and a placed effect could stop repeating.
- **Double rim style (rc19).** A dim light on the face and a strong light behind each shoulder, so both edges of the
  character glow. Each rear light takes the color that glows most on its side of the background, such as lamps or signs, or
  you pick one of six pairs or your own two colors. Choosing the style turns on Focus on the character. It works best at
  night or against a dark background. Details: docs/DOUBLE-RIM-0.4.0-rc19.md.
- **Focus on the character (rc18).** Narrowing one portrait light often left a wall lit, because the other lights still
  shone in every direction, the rim light from right beside the wall. This switch in the Portrait Light tab turns all of them
  into beams aimed at the character, with one **Beam width** slider. It is off by default, and a light with a texture keeps its
  own width. Details: docs/FOCUS-0.4.0-rc18.md.
- **Portrait lights can be moved by hand (rc17).** The first move or turn threw a light to where the camera had been,
  also with **Live follow** off, and Ctrl+Z did nothing. Lights now move from where they are. A light you move or change by hand
  stays that way with Live follow on; **Recalculate**, or a setting that places the lights such as Style or Distance, puts it
  back, and so does the undo button beside it. Details: docs/LAMP-MOVE-0.4.0-rc17.md.
- **Portrait lights keep the color you pick (rc16).** A color or brightness picked by hand was overwritten when the
  lights updated, several times a second with **Live follow** on, so a light jumped back to white. It now stays until you
  change the color or brightness in the Portrait Light tab. A light you edited has an undo button in the Lights list that
  brings the tab's own back. Spot lights and textures were not the cause. Details: docs/LAMP-COLOR-0.4.0-rc16.md.
- **Second fix for effects that stay invisible (rc15).** The Afflatus Rapture flower still did not show in rc14. The
  plugin now also detaches the copy of an effect that the game has already loaded, then starts it again. The plugin log
  (/xllog) has a line for each placed effect that shows whether this was needed. After you place a spell, really casting it
  may look detached from your character until the game loads its effect again. Details: docs/ACTION-VFX-0.4.0-rc15.md.
- **Place a whole spell with one click (rc14).** Spells with more than one effect have an **All** button in the Action
  VFX tab. It places them as one object: each effect starts at its own moment and they repeat together. Moving, hiding,
  color, speed and pause apply to all of them, and scenes, copies and favorites keep the whole spell. Casting effects keep
  their own button. Details: docs/ACTION-VFX-0.4.0-rc14.md.
- **Effects that did not show (rc14).** Some placed effects, such as the Afflatus Rapture flower, stayed invisible because
  they were still attached to a caster that was not there. rc14 detached them fully while the game loads the file, which did
  not make the flower show.
- **Place spell and ability effects (rc13).** The Object Catalog has an **Action VFX** tab: search a spell by name,
  such as Afflatus Rapture for its flower, and place its effect as an object. Effects that end repeat by themselves, timed
  to their own length. Details: docs/ACTION-VFX-0.4.0-rc13.md.
- **Placed effects play better (rc13).** A chosen speed lasts when an effect repeats or is moved. A paused effect stays
  paused while you move it. Copies and saved scenes keep looping, interval, speed and intensity.
- **Wide windows use columns (rc12).** Widen the Brio window and its sections wrap into more columns instead of
  stretching. In Scene, the list stays in the first column. The Portrait Light tab and the undocked entity window wrap
  too. Both windows can now be up to 2400 wide (they stopped at 1200). A narrow window looks as before. Details:
  docs/COLUMNS-0.4.0-rc12.md.
- **Crash after leaving GPose (fixed in rc11).** Hiding a light could make the game crash later, when that light was
  removed: on leaving GPose, removing the rig, Undo, or changing to a style with fewer lamps. Switching a Portrait
  Light lamp off or using Before was enough. Earlier versions all have this problem. Undo also no longer turns a
  switched-off lamp back on. If you still crash, please report it with the crash log. Details:
  docs/GPOSE-EXIT-CRASH-0.4.0-rc11.md.
- **Light textures no longer cut off (fixed in rc11).** On a Spot light, changing the degrees could push the pattern
  past the light's Range, where it ended in a hard edge. Range now grows to fit while you change the pattern, and
  **Reach the whole pattern** does it on request.
  - The new **Pattern size** slider resizes the texture. The game ignores Scale on Spot and Point lights, so that row
    is now shown only for Flat lights, where it works. Details: docs/LIGHT-PATTERN-SIZE-0.4.0-rc11.md.
- **One window with a new look (new in rc10).** Brio's windows are drawn on glass with Glasswork (MIT), and Portrait
  Light is a tab in the Brio main window instead of a window of its own. `/portraitlight` opens the tab, and so does
  the light bulb on a character in Scene. The pencil beside a light opens it in Scene.
  - The default look, Eorzea, follows the game's dark windows. Choose another, or one of Brio's classic themes, in
    Settings under **Brio's Theme**. **Glass tint** sets how much of the game shows through.
  - Auto Light, Live follow, Hide, Undo and Remove stay in view while the settings scroll.
  - Dragging a slider is now one Undo step, and the lighting diagram is no longer mirrored.
  - The Brio main window is now at least 340 wide (it was 280). Details: docs/GLASSWORK-UI-0.4.0-rc10.md.
- **Grayscale pictures give white light (fixed in rc9).** In rc8, a grayscale picture (for example an 8-bit gray PNG)
  turned into a red light texture, because it is decoded as a red-only image. It now keeps its gray values, so the
  light keeps its own colour. Colour pictures are unchanged. If you made a texture from a grayscale picture in rc8,
  delete it from the list and make it again.
- **Fixed light placement.** The rig read the head's direction wrongly. Depending on the placement mode, the fill
  landed behind the character or the whole rig was upside down, with the key shining from below.
- The fill now sits in front, 45 degrees across from the key, where it colors the key's shadows.
- ThreePoint puts its rim light behind the character on the key side, diagonal to the fill.
- **Rembrandt reworked.** The key now follows the face instead of the camera and casts the nose shadow that leaves a
  patch of light under the eye. Auto Light picks the side that shows it, and Mirror switches it. It does not work on
  Lalafell or most Hrothgar faces. Details: docs/REMBRANDT-0.4.0-rc3.md.
- With Character shadows on, the fill no longer casts one.
- **Other styles corrected (new in rc4).** Loop, Butterfly, Clamshell and Split now follow the face and cast the nose
  shadow they are named after; before, they cast none. Three-Point, Low Key and Cinematic no longer go flat when the
  head is turned toward the key. Low Key and Cinematic have more contrast. Details: docs/LIGHTING-STYLES-0.4.0-rc4.md.

Saved presets still load, but their lights will move. Reset **Mirror** or a negative key elevation if you used them
to work around the old placement. Details: docs/HEAD-AXES-FIX-0.4.0-rc2.md.

- **Light textures (new in rc6).** Spot and Flat lights can shine through a game texture, such as a stained-glass
  window or a leaf pattern. Pick one from the **Texture** button in the light's settings: 88 named textures, a
  search box and previews. Any other game `.tex` path also works. Right-click the button to remove the texture.
  Textures are saved with scenes and light presets. The list comes from Ktisis (GPL-3.0). Details:
  docs/LIGHT-TEXTURES-0.4.0-rc6.md.
- **Portrait Light's own lights can take a texture (new in rc7).** In rc6, switching one of them to Spot did not
  stick: the rig turned it back into a Point light at its next update, so the Texture button never appeared. Now a
  Portrait Light lamp keeps the Spot or Flat type, cone and texture you give it, and every lamp faces the subject,
  so a Spot shines at the face.
- **Your own pictures as light textures (new in rc8).** In the Texture list, choose **Make texture from a picture**
  and pick a PNG, JPG or other picture. White lets light through, black blocks it and colours tint it. Options:
  size, black and white, invert, and keep proportions. The picture is converted on your computer and kept in
  Portrait Light's settings folder; it then appears at the top of the list. Right-click it there to delete it. This
  needs Penumbra: the game loads the picture through a temporary Penumbra redirect. Details:
  docs/CUSTOM-LIGHT-TEXTURES-0.4.0-rc8.md.
- **Resizable windows (new in rc6).** Drag the edge of the Brio main window to resize it. It no longer sizes itself
  to fit its contents. The light window and the undocked entity window can now be made much larger.
- **The GitHub repository no longer stores copies of the libraries** the plugin uses (rc5, never published).
  The source download on each release still includes them, and building from the repository downloads the
  identical packages from nuget.org.

## Install

Disable official Brio and earlier Portrait Light builds, then follow the README. To go back, disable
Portrait Light and enable Brio.

## Known problems

- Automatic targeting can report `No head bone available` while a character's skeleton is unavailable.
  Retry after the character finishes loading, or use Manual target.
- Autosave cleanup can fail with "access denied" when save folders are read-only.
- MessagePack 3.1.7 has advisory GHSA-qhrr-8q5h-9q3h. The affected data type is not used here.
- Color sampling, recipes, group exposure, character shadows, preset import and the Brio conflict check have not
  been confirmed in game.

## Source

Matching source and build scripts are in `PortraitLight-source-0.4.0-rc38.zip`, beside the plugin download.
See NOTICE.md, LICENSE and THIRD-PARTY-NOTICES.md for license terms.
