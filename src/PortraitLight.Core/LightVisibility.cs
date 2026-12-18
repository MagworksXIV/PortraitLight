// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-17: shows and hides a light without losing the game's culling entry for it.
namespace PortraitLight.Core;

// The game keeps "this light already has a culling entry" in the same byte as the visibility bits. Writing 0 to
// hide a light also cleared that mark, so the next update gave the light a second entry and forgot the first.
// Destroying the light then freed only the second one, and the game crashed on the first.
// See docs/GPOSE-EXIT-CRASH-0.4.0-rc11.md.
public static class LightVisibility
{
    public const byte Registered = 0x04;
    public const byte Shown = 0x4B;      // what the game gives a new light

    public static byte Set(byte flags, bool visible)
        => (byte)((visible ? Shown : 0) | (flags & Registered));

    public static bool IsVisible(byte flags) => (flags & ~Registered) != 0;
}
