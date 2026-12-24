// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-24: leaves alone what was set by hand on a portrait light. See docs/LAMP-MOVE-0.4.0-rc17.md.
using System.Numerics;

namespace PortraitLight.Core;

/// <summary>Everything the rig last gave a lamp. Where the lamp differs from it, it was edited by hand.</summary>
public sealed record LampGiven(string Role, LampLook Look, LampPlace Place, LampFinish Finish, LampBeam Beam)
{
    public bool Matches(LampLook look, LampPlace place, LampFinish finish, LampBeam beam)
        => Look.Matches(look) && Place.Matches(place) && Finish == finish && Beam.Matches(beam);
}

/// <summary>
/// Where a lamp is and how far it reaches. The rig moves these all the time while it follows a character, so a new value from
/// the rig says nothing: what was set by hand stays until the lights are laid out again.
/// </summary>
public readonly record struct LampPlace(Vector3 Position, Quaternion Rotation, float Range, float ShadowNear, float ShadowFar)
{
    private const float Tolerance = 1e-4f;

    /// <param name="given">What the rig gave the lamp last time, or null for a new lamp.</param>
    /// <param name="current">What the lamp has now.</param>
    /// <param name="wanted">What the rig asks for now.</param>
    /// <param name="layout">The lights are being laid out again, so nothing set by hand stays.</param>
    /// <returns>What the lamp gets, and what to compare it with next time.</returns>
    public static (LampPlace Use, LampPlace Given) Resolve(LampPlace? given, LampPlace current, LampPlace wanted, bool layout)
    {
        if(given is not { } was || layout)
            return (wanted, wanted);
        var use = wanted;
        var next = wanted;
        if(was.Moved(current))
        {
            use = use with { Position = current.Position, Rotation = current.Rotation };
            next = next with { Position = was.Position, Rotation = was.Rotation };
        }
        if(!Same(was.Range, current.Range))
        {
            use = use with { Range = current.Range };
            next = next with { Range = was.Range };
        }
        if(!Same(was.ShadowNear, current.ShadowNear))
        {
            use = use with { ShadowNear = current.ShadowNear };
            next = next with { ShadowNear = was.ShadowNear };
        }
        if(!Same(was.ShadowFar, current.ShadowFar))
        {
            use = use with { ShadowFar = current.ShadowFar };
            next = next with { ShadowFar = was.ShadowFar };
        }
        return (use, next);
    }

    public bool Moved(LampPlace other) => Vector3.Distance(Position, other.Position) > Tolerance
        // A rotation and its negative are the same turn.
        || MathF.Min((Rotation - other.Rotation).Length(), (Rotation + other.Rotation).Length()) > Tolerance;

    public bool Matches(LampPlace other) => !Moved(other) && Same(Range, other.Range) && Same(ShadowNear, other.ShadowNear) && Same(ShadowFar, other.ShadowFar);

    private static bool Same(float a, float b) => MathF.Abs(a - b) <= Tolerance;
}

/// <summary>Settings the rig rarely changes, so the last change wins, as for <see cref="LampLook"/>.</summary>
public readonly record struct LampFinish(LightFalloff Falloff, float Power, float ShadowRange, bool CastsShadow)
{
    public static LampFinish Resolve(LampFinish? given, LampFinish current, LampFinish wanted) => given is not { } was ? wanted
        : new(was.Falloff == wanted.Falloff ? current.Falloff : wanted.Falloff,
            was.Power == wanted.Power ? current.Power : wanted.Power,
            was.ShadowRange == wanted.ShadowRange ? current.ShadowRange : wanted.ShadowRange,
            was.CastsShadow == wanted.CastsShadow ? current.CastsShadow : wanted.CastsShadow);
}

/// <summary>The settings that decide where the lights go. Changing one lays them out again.</summary>
public readonly record struct RigLayout(Style Style, Alignment Alignment, Framing Framing, float Distance, float Elevation, bool Mirror)
{
    public static RigLayout Of(Settings s) => new(s.Style, s.Alignment, s.Framing, s.Distance, s.Elevation, s.Mirror);
}
