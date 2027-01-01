# Focused runtime acceptance — pending

Use a separate scene and record the Brio/Dalamud/game versions, camera and settings. Keep official Brio installed but disabled.

## Installer identity (0.4.0)

- With Brio disabled, Portrait Light loads, appears under its own name and icon, and `/portraitlight` and `/brio` each open once.
- With Brio already loaded, enabling Portrait Light fails with the conflict message and Brio keeps working.
- With both enabled, restart the game. Portrait Light stays inactive or warns; there is no crash or doubled window.
- Enabling Brio while Portrait Light runs shows the conflict warning.
- Brio's own settings file is unchanged afterwards. **Import older presets** copies presets and does not overwrite any.
- Installing and then updating through the custom repository keeps settings and presets.
- Disabling and deleting Portrait Light succeeds without leftover-file errors.

## Light placement (0.4.0-rc4)

- ThreePoint, both moving placement modes: key high in front, fill in front on the other side, rim behind on the key side.
- Turn and tilt the head, and turn the character away from the camera. The key stays above the face.
- Rembrandt, ambient light low: a patch of light under the eye on the shadowed side, with the head straight on and turned about 30° each way. The key reads `character shadows: True`.
- Loop: a small nose shadow beside the nose, not joined to the cheek shadow.
- Butterfly and Clamshell: a small shadow centred under the nose.
- Split: one half of the face lit, the other dark.
- Three-Point, Low Key, Cinematic with the head turned 30° toward the key: after Auto Light the face is not flat.
- Rembrandt after Mirror: the patch moves to the other cheek. Repeat with half-body and full-body framing.

## Light textures and window size (0.4.0-rc6)

- Spawn a Spot light aimed at a character or wall. **Texture** opens a list with previews; picking one projects its pattern. Picking another replaces it; right-click on the button or **None** removes it, with no Dalamud log errors.
- (rc7) Apply a Portrait Light style with Follow on, select "Portrait Light / Key" and switch it to Spot: it stays Spot, its cone points at the face (Brio's overlay cone), and the Texture button appears. Add a texture, move the camera or character: the type, cone and texture stay. Undo restores them.
- Switch the light to Flat: the texture still shows. Point and World lights hide the Texture button.
- Type a game path such as `bgcommon/hou/indoor/general/0954/texture/fun_b0_m0954_0d_i.tex` and press Apply. A disk path or a misspelled path shows an error and changes nothing.
- Save a scene and a light preset with a textured light, reload both: the texture comes back. Scenes saved before rc6 still load.
- Delete a textured light, exit and reenter GPose, and unload the plugin: no crash and no errors in the log.
- Drag the Brio main window's edges: it resizes in both directions and keeps the size after closing and reopening. Its contents scroll when it is short. The Light window and the undocked entity window can be made wider.

## Light textures from pictures (0.4.0-rc8)

- With Penumbra running, open **Texture** on a Spot light and choose **Make texture from a picture**. Pick a PNG with a clear black and white shape. Within a few seconds the status says the texture was made, the light shows the shape, and the picture appears at the top of the list with a preview.
- Try a colour photo with **B&W** off and on, **Invert**, **Keep shape** off, and each size. The pattern changes as described; a wide picture keeps its proportions with black bars.
- Click another texture, then the picture again: it comes back. Right-click the picture in the list and delete it: it leaves the list; the light keeps showing it until you change texture.
- Save a scene and a light preset with a picture texture, restart the game and reload both: the picture texture comes back. Delete the picture first: the scene still loads, the light has no texture and the log has one warning.
- Disable Penumbra integration in Brio's settings (or disable Penumbra): the button is greyed out with a tooltip saying why, and existing picture rows report that Penumbra is needed. Turn it back on or reload Penumbra: the pictures work again without restarting.
- Check Penumbra's temporary mods: one called "Portrait Light custom light textures". Unload Portrait Light: it disappears and the log has no errors.
- Pick a text file renamed to .png, a 10000-pixel picture and a picture over 64 MB: each shows an error and changes nothing.
- (rc9) Make a texture from an 8-bit grayscale PNG with **B&W** off: the light stays white (its own colour), not red. dalamud.log has one line saying the picture was single-channel.

## New look and merged window (0.4.0-rc10)

- Enable the plugin: no errors in dalamud.log, and one line from Glasswork saying glass is on. Open Brio: the window shows the scene through it, and its title, scrollbar and text are crisp.
- `/portraitlight` opens Brio on the Portrait Light tab; again closes it. `/brio`, Scene, information and settings work.
- Open every Brio window (Library, Project, Settings, Auto save, Appearance, Animation, Posing, Transform, Light, Camera, Timeline, Catalog, file dialog, Spawn menu, a rename dialog). None is see-through without glass and all text is readable.
- Light bulb on a character: the tab opens on that character. Pencil on a lamp: Scene opens with that light selected.
- Drag Brightness, then Undo once: the lights return to where the drag started.
- Settings: switch through several looks, change Glass tint, turn glass off, choose Brio Dark, then Eorzea. Restart and check the choice is kept.
- Compare frame rate with the Brio windows open and closed. Change Dalamud's UI scale, resize the game window, and disable and enable the plugin: no crash and no errors.

## Double rim (0.4.0-rc19)

- At night, with lamps or signs well behind the character: pick **Double rim**, then Auto Light. Four lights appear, Focus turns on, both edges glow and the face is dim but readable.
- **From the scene**: the left and right colors fit what glows on each side. Turn the camera, **Sample the scene again**: they change.
- Pick a pair, change one color, swap them: the lights follow, also with Live follow on. Undo works.
- Walk the camera around the character with Live follow on: the left color stays on the left of the picture.
- Fill the picture with the character so there is no background: the lights still appear, in fixed colors, and the status line says why.
- Switch to Three-point and back: one rim light, then two, without leftovers.
- Save and load a preset; presets from rc18 still look the same.

## Keeping light off walls (0.4.0-rc18)

- Stand a character 1 to 2 m in front of a dark wall, Auto Light, turn on **Focus on the character**: the wall gets clearly darker, the character looks the same.
- Drag **Beam width**: the lit area on the character and the wall shrinks and grows.
- Narrow one light by hand with Live follow on: it stays. Change **Beam width**: all lights take the new width.
- Turn Focus off: the wall is lit as before.

## Moving lights by hand (0.4.0-rc17)

- Auto Light, open a light in Scene: its dot is on the light. Drag it a little: it moves from where it is, without a jump. Ctrl+Z puts it back.
- Repeat with **Live follow** on: the moved light stays, the others follow. Ctrl+Z: it follows again.
- Change **Brightness**: the moved light stays. Change **Distance** or press **Recalculate**: it returns to the setup.
- Turn a light off in Scene with Live follow on: it stays off.
- Switch all three lights to Spot and narrow each one: the wall gets darker.

## Colors picked by hand (0.4.0-rc16)

- Auto Light, turn on **Live follow**, open a light in Scene and pick red: it stays red. Switch it to Spot and add a texture: it stays red, and another color can be picked.
- Change **Warmth**: the light takes the tab's color. Pick red again and change **Brightness**: the color stays.
- The undo button beside an edited light in the Lights list brings the tab's color back. Undo after that brings red back.

## Effects that did not show (0.4.0-rc15)

- Press **All** on Afflatus Rapture, also right after casting the spell: the flower appears and repeats.
- Try **Effect** and **Target** on their own, then Afflatus Misery, Afflatus Solace and Afflatus Purgation (PvP).
- The plugin log (/xllog) has a line per placed effect with the number of bone links that were still set, and no "looks different than expected" warning.
- Leave GPose and cast the spell: nothing crashes. The spell may look detached until the game loads its effect again.

## Whole spells (0.4.0-rc14)

- In a fresh GPose, search "Afflatus Rapture" and press **Effect**: the flower appears at your character and repeats. If it does not, note whether you cast the spell shortly before GPose.
- Press **All** on Afflatus Rapture: one object appears in the list, with the flower and the target effect, repeating together.
- Press **All** on Afflatus Misery and Afflatus Purgation (PvP): all their effects show, the later ones slightly after the first.
- With a whole spell selected, move, rotate, scale, hide, recolor, slow down and pause it: every effect follows.
- Duplicate it, add it to Favorites, and save and load a scene: the whole spell comes back and repeats.
- Delete it: every effect disappears. Leave GPose with one placed: nothing stays behind and the game does not crash.

## Spell and ability effects (0.4.0-rc13)

- Object Catalog > Action VFX: the list loads in a moment without freezing the game, with icons. Search "Afflatus Rapture" and place **Effect**: the flower appears at your character and repeats without a long gap or an early cut.
- Move, rotate, scale and recolor it. Set Speed to 0.5: it keeps that speed after repeating and after moving. Pause it with the flower open, then move it.
- Place Target and Casting, an effect from another job, a weaponskill and an enemy's action. Note any that do not show.
- Copy a placed effect, save and load a scene: looping, interval, speed, intensity and color are kept. Load a scene from before this version.
- Place a scenery effect from the VFX tab: it plays as before and Looping is off.
- Place two of the same effect, delete one, then leave GPose with the other still there: no crash. Cast the real spell afterwards: it looks normal.

## Columns in wide windows (0.4.0-rc12)

- Select a character and slowly widen the Brio window: the sections move from below the list to two, three and more columns. Nothing flickers, overlaps or is cut off. Narrow it again: one column, as before.
- In a wide window, open and close sections: the others stay in their columns. Drag Model Transform values, open every menu and pop-up, and use the buttons that open other windows.
- Repeat with a light, a camera, Environment, a world object and several things selected at once. With nothing selected, a hint is shown.
- Drag the bottom edge of the list, undock the entity window and widen that too.
- Widen the Portrait Light tab: cards wrap, sliders and menus work, and the main buttons stay at the bottom.

## Crash after leaving GPose (0.4.0-rc11)

- Apply ThreePoint, switch one lamp off, turn Follow on and turn the character for about ten seconds. Leave GPose. The game keeps running. Repeat five times, looking at the place where the lamps were.
- Repeat with Before/Show, and with Brio's own eye button on a light you added in Brio.
- With one lamp switched off, change style, then Undo. The lamp is still off, and nothing crashes when the old lamps are removed.
- Switch a lamp off and on again: it lights up as before.
- Edit a world light, then leave GPose and change zone. The light returns to its old look and the game keeps running.

## Pattern size and reach (0.4.0-rc11)

- Put a texture on a Spot light aimed at the floor. Drag **Pattern size**: the whole pattern grows and shrinks, and Range rises when needed, so no straight or curved cut appears. Do the same with the two degree sliders.
- Move the light up, then press **Reach the whole pattern**: the far part of the pattern is lit again.
- Spot and Point lights show no Scale row; Flat lights do, and Scale X and Y change the panel's width and height.
- Open a scene saved with a scaled Spot light: it looks the same and does not vanish while its light is on screen.

## Lighting

1. Verify `/portraitlight` opens once and Brio's usual controls remain usable.
2. Enter GPose with existing lights, choose an actor from Portrait Light's Subject dropdown and apply ThreePoint. Verify exactly three named lights are added, only the chosen actor is targeted, and existing lights/settings remain unchanged. Verify a sole actor resolves without Brio selection and that selecting a camera/light in Brio retains the chosen subject. With multiple actors, explicitly choose the intended subject. Without a subject, Auto Light should be disabled and explain the missing choice.
3. With the camera fixed, compare ThreePoint → Rembrandt → Butterfly → Split. Record two screenshots per setup, then adjust the key elevation/side and fill. Confirm visible patterns rather than inferring success from light coordinates.
4. Toggle individual lights and Before/Show. Confirm disabled roles stay disabled during follow and that Before/Show restores their previous enable state.
5. Apply another style, Undo, remove rig, Undo again. Verify preceding light positions/colors/intensities/visibility return and that other lights remain untouched.
6. Tilt the head, sit, lie down and rotate the model. Test camera and subject placement separately. Check the key remains outside the head and apparent head-up/face direction is correct. Compare Lalafell, Roegadyn and scaled/custom characters; adjust manual size if accessories distort bounds.
7. Test default camera, Brio free camera and a rolled camera. Enable follow, move the camera/actor, then disable follow and manually edit an owned light. Confirm edits remain until recalculation. World placement must stay fixed during movement.
8. Save a preset, change style, load preset. Restart the preview and refresh presets. Verify persistence. Test an invalid JSON file and invalid numeric values; the current rig must remain usable.
9. Delete an owned light, delete the subject, import another scene, exit/reenter GPose and unload the preview while lights exist. Confirm clean removal/ownership handling without crash, leaks, or deletion of unrelated lights. Scene-saved copies are not automatically adopted.
10. Repeat portraits in daylight, a dark room and strong ambient light with varied skin tones, glossy gear, hair and custom materials. Record where existing ambient, shadows or materials defeat the intended pattern.

Restore by disabling Portrait Light and enabling official Brio. Mark runtime verified only after the relevant checks pass, with screenshots/recordings and exact binaries identified by SHA-256.

## 0.4.0-rc20: backgrounds, face color, Auto framing

1. Double rim, Rear colors Gold, framing Auto, whole character in view, Auto Light: the front of the skin is warm and the legs are lit.
2. Background, Curtain and string lights, **Place it and match the lights**: curtain, bulbs, hat stand and frame appear behind the character and fill the view. The curtain is dark red, not white.
3. Drag Distance, Size and Glow; change Wall color; try each set. Nothing flickers, is left behind or faces the wrong way.
4. Move the camera, **Fit to the camera again**. Delete one piece in Scene, fit again: it comes back.
5. **Remove the background**: every piece, glow and the folder are gone. Place it again and leave GPose: no crash, nothing left behind.

## 0.4.0-rc21: more backgrounds

1. Try each new set with **Place it and match the lights**, full body and face close-up. The view is filled and nothing covers the character.
2. Full moon, Crystal Tower, Kugane, northern lights, beach, sunset: no frame at the edges, picture bright enough. Try Glow.
3. Cherry blossoms, wisteria, autumn leaves, bamboo: leaves behind the head, trunks not through the character, petals on uneven ground.
4. Hearts and balloons, neon bar: balloons and bottles take their color.
5. Switch quickly between sets: nothing is left behind.

## 0.4.0-rc21: outlines and borders

1. Character outline: try all seven colors, with weapon drawn. Move the mouse over the character, target someone else, change gear: the outline stays.
2. Give a second character another color. **Same color for everyone**, then **Remove all outlines**: none left.
3. Hide the interface with the game's key and take a normal screenshot: the outline is in it. Leave GPose with an outline on: no crash, normal target outlines still work.
4. Try each border, color and width: the preview follows and stays behind Brio's window.
5. **Save picture with this border**: no interface or plugin window in the PNG, border matches the preview, colors match the game. The interface comes back complete, also when it was hidden before.
6. **Add this border to a saved screenshot** with a PNG, a JPG and a gray picture: the original is unchanged.
7. With ReShade or GShade on, note whether **Save picture** contains its effects.

## 0.4.0-rc22: crash on entering GPose

1. Update the plugin while the game is running, then enter and leave GPose a few times: no crash.
2. The log has "Started Mediator" after "Starting BRIO". If start-up fails instead, a notification says so and entering GPose does not crash.
3. Weather and environment settings still work.

## 0.4.0-rc23: scenery folder

1. Update from `/xlplugins` with the game running. Portrait Light restarts by itself; enter GPose: no crash.
2. **Open the scenery folder** in the Background section opens Documents/Portrait Light/Scenery in File Explorer, and makes it if it is missing.
3. Drag a pack folder in with the section on screen: after a few seconds the status says how many backgrounds were found, and they are at the end of the Scenery list. The set that was chosen stays chosen.
4. Place one: every piece appears at the right place and size, also the first time, while its models are still loading. No Dalamud log warnings. **Fit to the camera again**, then switch between pack and built-in sets quickly.
5. Turn Penumbra off and place a pack set: the status asks for Penumbra; nothing crashes. Turn it on again: placing works.
6. Delete the pack's folder: its sets leave the list. A saved scene that used them loads without them, with a log line.
7. Leave GPose with pack scenery placed, and update or disable the plugin with it placed: no crash, and the Penumbra temporary mod "Portrait Light scenery" is gone.

## 0.4.0-rc24: picture shapes and borders

1. Update from `/xlplugins` with the game running; enter GPose: no crash.
2. Choose **Portrait 4:5** under Picture shape: the sides of the screen are darkened and the border sits on the bright part. Move **Crop position** to -1 and 1: the frame reaches the left and right edges.
3. **Save picture in this shape** with no border, then with a border: the files in Pictures/PortraitLight are 4:5, show what the bright part showed, and have no interface or plugin windows.
4. **Custom** 3 by 1, then **Turn it sideways**: the frame becomes tall. **Add this border to a saved screenshot…** on an existing screenshot: the copy is cut the same way; the original is unchanged.
5. **Border size** from 0.4 to 5 on Plain frame, Corner brackets and Cherry blossoms: the whole border grows, and the middle of the picture stays clear. Try each of the ten new borders once.
6. Back to **Whole screen** with no border: nothing is drawn over the game.

## 0.4.0-rc25: water

1. Update from `/xlplugins` with the game running; enter GPose: no crash. The Portrait Light tab has a Water section.
2. **Place a puddle**: a Puddle appears in the Water folder in Scene. Lower the camera near a lamp: the ground under it looks wet and reflects. Try Size, Stretch, Turn and Height; move it with Brio's Object Editor, then change Size: it stays where it was moved.
3. **Place this effect** with Ripples: Ring of ripples, Freeze at Off: it keeps rippling. Set Freeze at 0.7: the ring stops at one size and stays.
4. Splashes: Landing splash at 0.3: the drops hang in the air. Move the frozen splash: it stays frozen. **Play the effects again**: it plays to the same moment.
5. Brio's Object Editor for any placed effect shows **Freeze at**. Save the scene with a frozen effect, load it: it freezes again.
6. Try every effect once and note any that do not show. **Remove the water**: the folder and its pieces are gone.

## 0.4.0-rc26: no pale box around a held splash

1. Update from `/xlplugins` with the game running; enter GPose: no crash.
2. Place a puddle, then **Place this effect** with Splashes: Diving in at Freeze at 0.3: the drops hang in the air with no pale box around them. The Dalamud log has a line "shimmering squares switched off" for the effect.
3. Do the same with Landing splash, Landing splash (other), Climbing out, Stepping out of water and Ring of ripples (0.7): no box, and the ring of the ripples still shows.
4. Big splash and the Water spell look as before.

## 0.4.0-rc27: panel order, Undo and outlines

1. Update from `/xlplugins` with the game running; enter GPose: no crash.
2. The Portrait Light tab shows Subject, Lighting, Light levels, Color from the scene, Lights, Presets, Advanced, Character outline, Picture and border, Background, Water. Widen the window to two and three columns: the order reads down each column, then the next.
3. Auto Light, then drag Brightness, change Style and turn Focus off. Press Undo three times: Focus, Style and Brightness come back one at a time, with the lights matching. Undo once more: the lights from before Auto Light (none) come back.
4. Before any Auto Light, move Fill, then Undo: Fill goes back.
5. Character outline offers Red to Magenta and no Black.

## 0.4.0-rc28: more lighting styles

1. Update from `/xlplugins` with the game running; enter GPose: no crash. Rembrandt looks as in rc27.
2. Turn the head about 30° from the camera, choose Loop and click Auto Light: the far cheek is lit. Turn on **Broad lighting**: the key moves to the cheek facing the camera. Do the same with Split.
3. **Split with fill**: the dark half shows detail; Fill changes how much. **Flat**: an even face from both sides. **Badger**: light on both cheeks from slightly behind, the Lights list shows Left side and Right side on those sides of the picture. **Key, fill and hair light**: the top of the hair shines; Rim changes it.
4. Raise **Background light** with a background placed: the wall behind gets brighter, the character barely changes, also with Focus on. Choose High key: Background light goes to 1.
5. Load a preset saved in rc27: it looks the same.

## 0.4.0-rc29: more backgrounds, folding sections

1. Update from `/xlplugins` with the game running; enter GPose: no crash.
2. Fold and unfold Subject, Lighting and Water: the sections below move up and back; with a wide window the columns rearrange. Advanced and License start folded, the others open.
3. Under Background choose each new set and click "Place it and match the lights": Azim Steppe, Royal Menagerie, Sea of Clouds, Urth's Fount, The Goblet, Lavender Beds, Mist, Shirogane, Empyreum (the picture fills the view), Starlight Celebration, All Saints' Wake, Tavern, Hingan room, Throne room. Nothing stands in front of the character; the wreath, wall scrolls, hanging lanterns and banners hang on the wall; the Hingan wall scrolls look clean.
4. Change Distance and Size on one furniture set: it refits. Remove the background: every piece goes.

## 0.4.0-rc30: dimmer Auto Light, quick brightness steps

1. Update from `/xlplugins` with the game running; enter GPose: no crash.
2. Choose a style and click Auto Light: the lights are dimmer than in rc29, and the 60% step is lit under Light levels.
3. Click each step from 10% to 100%: the lights change at once and the Brightness slider follows. Move the slider between two steps: the nearest step lights up. Undo goes back one step.
4. Load a preset saved in rc29: its brightness is unchanged.

## 0.4.0-rc31: furniture rooms instead of picture backgrounds

1. Update from `/xlplugins` and restart the game before testing (updating in a running game can stop plugins from setting up their hooks).
2. Under Background, choose each of the fifteen new rooms and click "Place it and match the lights": every piece loads, nothing stands in front of the character, nothing floats or sinks into the floor.
3. Look through the see-through walls (Greenhouse lattice, Garlean workshop grate, Doman garden screen, Toy room windows, Kugane round windows, Crystarium and Throne room arches): only the wall behind shows, never the place you stand in.
4. Check how pieces that can be dyed look undyed: the Allagan machinery wall, the beach chair, the Greenhouse lattice.

## 0.4.0-rc32: lens effects, Dinosaur dig

1. Update from `/xlplugins` and restart the game before testing (updating in a running game can stop plugins from setting up their hooks).
2. In GPose, under Picture, border and effects, choose each lens effect with **Show it while posing** on: it shows over the scene and under the border, and the panel stays responsive.
3. Rain on the lens, Rain on a window, Fine drizzle and Steamed-up window: the drops show the scene behind them upside down, lined up with the scene, and follow it when the camera moves. Note how smooth the game stays.
4. Change How many, Size and Lay it out differently; then **Save picture**: the file in Pictures/PortraitLight has the same drops in the same places as the preview, and no plugin window.
5. **Add this effect to a saved screenshot** makes a copy with the effect.
6. With ReShade or GShade on, note whether the drops show the scene with or without its effects.
7. Under Background, choose Dinosaur dig and click "Place it and match the lights": the skeleton and skull stand at the sides, nothing stands in front of the character, and nothing behind shows the place you stand in. Try it with a large mount.

## 0.4.0-rc33: camera overlays, stickers, stamping, T-rex

1. Update from `/xlplugins` and restart the game before testing (updating in a running game can stop plugins from setting up their hooks).
2. In GPose, under Picture, border and effects, choose each Camera overlay with **Show it while posing** on: it shows over the scene and under the border; type in Text and Second line where they show, and change Overlay color.
3. Add each sticker kind and move, size, turn and fade it; switch **Over the border** with a Frame border on. Add **Your own picture…** with a PNG that has see-through parts.
4. **Save picture**: the file in Pictures/PortraitLight matches the preview, with the overlay, stickers, effect and border, and no plugin window.
5. Turn on **Stamp new screenshots** and press the game's screenshot key in GPose: a copy appears in Pictures/PortraitLight within a few seconds, the screenshot itself is unchanged, and the copy does not show the border twice (it would if the game's screenshot included the preview). Note which folder is listed as watched.
6. Turn off **Only while posing** and take a screenshot outside GPose: it is stamped too. Try **Also watch a ReShade or GShade folder…** with a ReShade screenshot.
7. Under Background, choose Dinosaur dig and click "Place it and match the lights": the skull and the skeleton make one T-rex behind the character, head on the left, with no gap at the neck.

## 0.4.0-rc34: pages, outlines, camera angles, matching a picture

1. Update from `/xlplugins` and restart the game before testing.
2. In GPose the Portrait Light tab opens on Light. Scene shows Camera, Background and Water; Extras shows Character outline, the picture and the license.
3. Extras, Character outline with two characters: give each a different color, then set **Everyone**; it shows "Mixed colors" while they differ. **Remove all outlines**.
4. Scene, Camera: with the game camera in use, choose **Half body** and **Place the camera**. A "Portrait Light camera" appears in Brio's camera list and the view moves. Check dalamud.log for "Portrait Light camera check": the head should land within a few hundredths of where it was planned, and the panel should not say the camera did not land as planned.
5. Try every angle, and **From the other side**. Worm's eye: near the ground looking up; bird's eye: steeply down. Note the lens Brio shows for wide angles (worm's eye 85°, selfie 70°).
6. With **Light it again** on, the lights are redone for the new view (no "Reference camera changed" message left). **Back to the camera before** returns to the previous camera.
7. Move the camera with Brio's free camera keys, then place another angle: the same camera is reused.
8. Match a picture: choose a drawing or photo, mark the head, waist, knees, feet and horizon, and **Match the camera to the picture**. Your character lands on the marks in the faded guide. Try each lens, **Camera side: In front**, **Horizon tilt**, and **Cut saved pictures to its shape**; save a picture: the guide is not in it.
9. Leave GPose with the camera made, and enter again: nothing is left behind and Place the camera works again.

## 0.4.0-rc35: camera fixes

1. Update from `/xlplugins` and restart the game before testing.
2. Scene, Camera: place each angle. dalamud.log gets a "Portrait Light lens" line: the lens wanted, the lens the game shows (within a degree), and the steps. Then the "Portrait Light camera check" line: the head within a few hundredths of where it was planned.
3. Close-up and half body fill the frame as described; the low angle and worm's eye keep the head on the screen.
4. If the panel says the game gives another lens, the camera was moved to suit it: the character still fills the frame.
5. Match a picture with only the feet marked, and the horizon: the camera goes low and close to the shoes, and the section says it guessed.
6. The Horizon tilt slider shows degrees, and How strong shows a number.

## 0.4.0-rc36: cameras and lights that suit each other

1. Update from `/xlplugins` and restart the game before testing.
2. Scene, Camera, with a character chosen: **Lighting to suit the angle** names a lighting for each angle. Place the camera: the lights come back in that style, and the Light page shows it.
3. Undo, next to Hide and Remove: the style and lights from before come back.
4. Turn **Lighting to suit the angle** off: placing the camera lights again with the chosen style.
5. Light page: **Camera to suit it** places the named angle and lights again, keeping the style.
6. Profile with Butterfly and three-quarter with Rembrandt: the side of the face toward the camera is lit.

## 0.4.0-rc37: surroundings to suit the style

1. Update from `/xlplugins` and restart the game before testing.
2. In GPose, light a character with **Cinematic**, then switch on **Surroundings to suit the style** on the Light page. The background goes hazy while the face stays clear, and the note says how much haze and breeze it adds.
3. Change the style to **Flat**: the haze and breeze go away.
4. Choose **Neon cyberpunk**: the character looks wet, with a violet haze.
5. Try **Strength** and the **Haze**, **Breeze** and **Wet sheen** switches. Say whether 100% looks too strong or too faint.
6. Switch the section off: the zone's own fog and wind and the character's wetness come back.
7. Switch it on, change the style, and press Undo under the lights: the style and its surroundings go back together.
8. Leave GPose: the zone's fog and wind are as before.

## 0.4.0-rc38: Frontier themes and scenery

1. Update from `/xlplugins` and restart the game before testing.
2. In Brio's settings, Theme: the list has a **Frontier** group between the glass themes and Classic Brio.
3. Choose each Frontier theme. Brio's windows and the Portrait Light tab both change, the text is easy to read, and the cards show the game through frosted glass. Move the Glass tint slider: the glass gets clearer or more solid.
4. Restart the game: the chosen theme is kept.
5. In GPose, Background, Scenery: the fourteen Frontier sets are at the end of the list.
6. Choose each one, in a full-body and a close-up framing. The furniture loads, stands on the floor, and nothing passes through the character.
7. Match the lights: the rear lights take the set's two colors.
8. Leave GPose: all the furniture is gone.
