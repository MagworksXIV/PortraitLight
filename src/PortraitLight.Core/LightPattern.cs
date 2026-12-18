// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-18: size and reach of the texture a spot light projects.
using System;
using System.Collections.Generic;
using System.Numerics;

namespace PortraitLight.Core;

// The game draws a spot light's texture with a field of view of half the cone (angle plus smoothing), and draws
// no light past Range. It ignores the light's Scale, so the cone is the only thing that sizes the pattern.
// See docs/LIGHT-PATTERN-SIZE-0.4.0-rc11.md.
public static class LightPattern
{
    public const float MaxAngle = 170f;  // the game's own limits, in degrees
    public const float MaxCone = 175f;
    public const float MaxReach = 100f;
    public const float MinSize = 0.05f;
    public static readonly float MaxSize = SizeFor(MaxAngle, MaxCone - MaxAngle);

    /// <summary>Width of the pattern divided by its distance from the light.</summary>
    public static float SizeFor(float angle, float smoothing)
        => 2f * MathF.Tan(Cone(angle, smoothing) * MathF.PI / 180f / 4f);

    /// <summary>The cone that gives a pattern size. Smoothing is kept unless the cone is too narrow or too wide for it.</summary>
    public static (float Angle, float Smoothing) ForSize(float size, float smoothing)
    {
        size = float.IsFinite(size) ? Math.Clamp(size, MinSize, MaxSize) : 1f;
        smoothing = float.IsFinite(smoothing) ? Math.Max(0f, smoothing) : 0f;
        float cone = Math.Min(MaxCone, MathF.Atan(size / 2f) * 4f * 180f / MathF.PI);
        smoothing = Math.Clamp(smoothing, Math.Max(0f, cone - MaxAngle), cone);
        return (cone - smoothing, smoothing);
    }

    /// <summary>Directions from the light through an even grid over the pattern, edges and corners included.</summary>
    public static IEnumerable<Vector3> Rays(Quaternion rotation, float angle, float smoothing, int steps = 9)
    {
        float edge = SizeFor(angle, smoothing) / 2f;
        for(int y = 0; y < steps; y++)
            for(int x = 0; x < steps; x++)
                yield return Vector3.Normalize(Vector3.Transform(new Vector3(
                    edge * (2f * x / (steps - 1) - 1f),
                    edge * (2f * y / (steps - 1) - 1f), 1f), rotation));
    }

    /// <summary>Range that lights everything the rays hit, or null when they hit nothing.</summary>
    public static float? RangeFor(IEnumerable<float> hitDistances)
    {
        float far = 0f;
        foreach(var d in hitDistances)
            if(float.IsFinite(d) && d > far)
                far = d;
        return far > 0f ? Math.Min(MaxReach, far * 1.1f) : null;
    }

    private static float Cone(float angle, float smoothing)
        => Math.Clamp(Math.Clamp(angle, 0f, MaxAngle) + Math.Max(0f, smoothing), 0f, MaxCone);
}
