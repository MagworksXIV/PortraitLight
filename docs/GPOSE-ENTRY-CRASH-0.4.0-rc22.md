# Crash on entering GPose (found in 0.4.0-rc21, fixed in rc22)

Status: fixed in 0.4.0-rc22. Offline checks pass; **not tested in game**.

## What happened

1. The plugin was updated while the game was running. One of its game hooks could not be placed (`BufferAllocationException`,
   no memory near the target). Other plugins had the same hook error in the same minute.
2. That hook was in `EnvironmentService`. The exception ended start-up halfway. The camera hooks were already running,
   because `PortraitLightService` needs `CameraService` and so creates it earlier. `SetupDefaultEntities` never ran.
3. On entering GPose, `CameraService.CameraCollisionDetour` used `EntityManager.EntityManagerContainer`, which was still null.
   The `NullReferenceException` went into the game's camera update and closed the game.

Confirmed from the crash dump: the exception's own stack trace names `CameraCollisionDetour`, called from `CameraUpdateDetour`,
in `PortraitLight.dll`. The log of a healthy start has a "Started Mediator" line; this session had none.

The code is Brio's and is older than rc21. It was not caused by the outlines or borders.

## The fix

- `EnvironmentService`: the hook that failed is removed. It only fed one value on a debug page.
- `Brio.cs`: if start-up fails for any other reason, the plugin stops itself, reports it in a notification and asks for a game restart.
  Services are disposed one at a time: `ServiceProvider.Dispose` stops at the first one that throws (tested).
- `GPoseService.Shutdown`: after a failed start every remaining hook sees GPose as off and passes through to the game.
- `CameraCollisionDetour`: null check.

## Limits

The shortage of hook memory itself belongs to the game session, not this plugin. If an essential hook cannot be placed, Portrait Light
now stays off until the game is restarted, instead of crashing it.
