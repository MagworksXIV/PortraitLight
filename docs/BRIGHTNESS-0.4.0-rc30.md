# Dimmer Auto Light and quick brightness steps (0.4.0-rc30)

- **Auto Light starts dimmer.** New settings and every style now start at brightness 0.6 instead of 1. Most characters
  looked too strongly lit at 1. Neon cyberpunk and Black and amber, which were already dimmer than the rest, were lowered
  by the same share (0.39 and 0.42), so they stay dimmer. Saved presets keep the brightness they were saved with.
- **Quick steps.** A row at the top of Light levels sets the brightness in one click: 10%, 20%, 30%, 45%, 60%, 80% or
  100%. The steps are closer together at the dim end. The step nearest to the current brightness is lit. The Brightness
  slider below still goes from 0 to 5, for values between the steps and above 100%.

Checked offline (regression checks, panel preview at 390 pixels wide). Not tested in game.
