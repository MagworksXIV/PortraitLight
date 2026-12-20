// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-20: keeps a color or brightness picked by hand. See docs/LAMP-COLOR-0.4.0-rc16.md.
using System.Numerics;

namespace PortraitLight.Core;

/// <summary>A lamp's color, in the game's encoding, and its brightness.</summary>
public readonly record struct LampLook(Vector3 Color, float Intensity)
{
    private const float Tolerance = .001f;

    /// <summary>
    /// The last change wins. The lamp keeps what it has, which may have been edited by hand, until the rig asks for something
    /// else than it did before. Color and brightness are decided separately.
    /// </summary>
    /// <param name="asked">What the rig asked for last time, or null for a new lamp.</param>
    /// <param name="current">What the lamp has now.</param>
    /// <param name="wanted">What the rig asks for now.</param>
    public static LampLook Resolve(LampLook? asked, LampLook current, LampLook wanted) => asked is not { } before ? wanted
        : new(SameColor(before, wanted) ? current.Color : wanted.Color, SameIntensity(before, wanted) ? current.Intensity : wanted.Intensity);

    public bool Matches(LampLook other) => SameColor(this, other) && SameIntensity(this, other);

    private static bool SameColor(LampLook a, LampLook b) => Vector3.Distance(a.Color, b.Color) <= Tolerance;
    private static bool SameIntensity(LampLook a, LampLook b) => MathF.Abs(a.Intensity - b.Intensity) <= Tolerance;
}
