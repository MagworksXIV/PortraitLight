# One window, drawn with Glasswork (0.4.0-rc10)

Brio's windows use [Glasswork](https://gitlab.com/grindless/ffxiv-glasswork) 0.1.0-beta.5 (MIT), and Portrait Light is a tab in Brio's main window instead of a window of its own.

## What changed

- The main window has two tabs, **Scene** (Brio as before) and **Portrait Light**. `/portraitlight` opens the second one; run again, it closes the window.
- A character's buttons in Scene include a light bulb that opens Portrait Light aimed at that character.
- The pencil beside each lamp in Portrait Light selects that light in Scene, where its type, texture, shadows and position are edited.
- The main buttons and the status line stay at the bottom while the settings scroll.
- Dragging a slider is one Undo step. Before, every frame of the drag was one, which used up the history.
- The lighting diagram is a true top view. The old one was mirrored.
- The main window is at least 340 wide; it was 280.

## Looks

Settings > General > Brio's Theme lists Glasswork's looks first, then Brio's classic themes. **Eorzea** is the default, also for existing installs: it follows the game's dark windows, with gold on a near-black pane, and its tint keeps text readable over a bright scene. **Glass tint** sets how much of the game shows through. Turning off "Glass and Background Blur" keeps the colors on a solid window.

Glasswork controls are used for the main window's top row and the Portrait Light tab. Brio's other editors keep their compact controls, recolored and placed on the glass. Popups and menus stay solid.

## How it fits together

- `src/BrioExtension/Ui/GlassUi.cs` owns the single `GlassworkHost`. UIManager opens its frame before Brio's windows and closes it after them, and disposes it once the draw handler is gone.
- `GlassThemes.cs` builds a Brio theme from a look, and a look from a classic theme.
- `PortraitLightPanel.cs` draws the tab through `IPortraitLightModel`; `PortraitLightService` implements it. The panel needs no game, so it can be rendered offline.

## Evidence

Built with no warnings, and the tab and a stand-in for the Scene tab were rendered outside the game with Glasswork's preview tool. **Not tested in game:** glass over the real scene, frame rate, every Brio window on glass, fonts at other UI scales, and unloading.
