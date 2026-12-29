// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-24: beams that light the character and not the walls. See docs/FOCUS-0.4.0-rc18.md.
using System.Numerics;

namespace PortraitLight.Core;

/// <summary>A lamp's type, as the game numbers it, and its cone in degrees. The game lights nothing outside angle plus smoothing.</summary>
public readonly record struct LampBeam(uint Type, float Angle, float Smoothing)
{
    public const uint Point = 2, Spot = 3;
    public const float MinWidth = 10, MaxWidth = 120;
    private const float SoftPart = .25f;      // of the cone, faded towards its edge
    private const float Tolerance = 1e-3f;

    public float Cone => Angle + Smoothing;

    /// <summary>
    /// The beam the settings ask for. Every lamp covers the same area around the target, so one that stands closer gets a wider cone.
    /// </summary>
    public static LampBeam For(Rig rig, Lamp lamp, Settings settings)
    {
        // The background light lights a wall, so it is always a wide beam pointing away from the character.
        if(lamp.Aim is not null)
            return new(Spot, MaxWidth * (1 - SoftPart), MaxWidth * SoftPart);
        if(!settings.Focus)
            return new(Point, 90, 1);
        float width = Math.Clamp(settings.BeamWidth, MinWidth, MaxWidth);
        float far = rig.Lamps.Where(x => x.Aim is null).Max(x => Vector3.Distance(x.Position, rig.Target)), near = Vector3.Distance(lamp.Position, rig.Target);
        float cone = near > 1e-4f
            ? Math.Clamp(2 * MathF.Atan(MathF.Tan(width * MathF.PI / 360) * far / near) * 180 / MathF.PI, MinWidth, MaxWidth)
            : MaxWidth;
        return new(Spot, cone * (1 - SoftPart), cone * SoftPart);
    }

    /// <param name="given">What the rig gave the lamp last time, or null for a new lamp.</param>
    /// <param name="changed">The beam settings changed, so they replace a type or cone set by hand.</param>
    /// <returns>What the lamp gets, and what to compare it with next time.</returns>
    public static (LampBeam Use, LampBeam Given) Resolve(LampBeam? given, LampBeam current, LampBeam wanted, bool changed)
        => given is { } was && !changed && !was.Matches(current) ? (current, was) : (wanted, wanted);

    public bool Matches(LampBeam other) => Type == other.Type
        && MathF.Abs(Angle - other.Angle) <= Tolerance && MathF.Abs(Smoothing - other.Smoothing) <= Tolerance;
}
