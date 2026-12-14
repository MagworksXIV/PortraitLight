# Explicit character and camera selection — preview 0.2.1

**Light target** lists the scene's Brio actor entities with their names and visible object indices, so similarly named characters can be distinguished. This selects one character for the current rig. It retains that selection while camera/light objects are selected in Brio. Manual target remains available.

**Reference camera** lists the default camera and all current Brio camera entities with name, ID and type. Its displayed selection follows Brio's active virtual camera. Choosing an entry explicitly switches Brio's active view using `VirtualCameraManager.SelectCamera`. A queued selection rechecks scene membership before activation. Removing a camera does not leave a stale entry bound in this window; the list is rebuilt from live scene entities.

The native active camera/view matrix is shared by Brio's saved virtual cameras, and Auto Color samples the actual rendered viewport. Consequently this release activates the chosen reference camera before using it, rather than pretending an inactive saved camera's shared native pointer represents its saved view. Camera switching pauses Live follow, invalidates pending/saved scene color samples, and waits a few framework updates before allowing recalculation. Click **Auto Light** after the new view is visible. Switching cameras through Brio also invalidates the old palette.

**Placement mode** describes the rig's coordinate basis, separately from the two object selectors:

- Relative to reference camera: use the active chosen view to arrange lights around the selected character.
- Relative to selected character: use that character's head orientation.
- Fixed in world: use world axes and hold the calculated positions until recalculated.

All three modes use the selected Light target (or manual target). Camera mode does not change the light target to a camera. The reference camera is also used for the background image sampled by Auto Color. This remains one owned lighting rig for one target at a time; simultaneous independent rigs for multiple characters/cameras are not implemented. Character/camera scene identifiers are not written into portable style presets.

## Verification

Source inspected: Brio's `VirtualCameraManager.GetAllCameras`, `GetDefaultCamera`, `SelectCamera`, `CurrentCamera`; `CameraEntity` name, ID and type; the existing active view/projection path. Build and the existing 2,143 calculation/selection/color assertions are recorded in `evidence/build-and-checks-0.2.1.log`. Actual camera switching, scene imports, free/game/cutscene behavior, and capture timing remain pending in-game validation.

Test with two similarly named characters and two differently positioned cameras. Choose each target/camera combination, click Auto Light, and confirm the displayed target remains bound and light placement follows the visible chosen camera. Confirm changing cameras through Brio refreshes the Reference camera display and invalidates the old sampled palette. Delete an inactive camera and verify its entry disappears. Retain the previous ZIP for rollback.

## Log cleanup guidance

The supplied log confirms preview 0.2.0 loaded. Its repeating `AutoSaveService.CleanOldSaves` errors concern old autosave subdirectories under `pluginConfigs/Brio/Data/AutoSaves`; removing old installed plugin binaries cannot repair those failures. Earlier inspection found the reported folders had ReadOnly attributes while the user retained Full Control; an isolated generated ReadOnly directory reproduced the same deletion failure.

Do not delete the whole `pluginConfigs/Brio` directory or your active installed/development build. It contains personal Brio data. Obsolete version folders explicitly identified by Dalamud under `installedPlugins/Brio` are optional cleanup with the game and launcher closed, keeping the current normal Brio as rollback. None were removed, and no live ReadOnly attributes or permissions were changed by this release. The targeted autosave repair would address the affected directory attributes after preserving the saves, rather than broadly deleting plugin/configuration folders.
