// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-27: water for a scene, made from the game's own effects and water surface. See docs/WATER-0.4.0-rc25.md.
using System.Numerics;

namespace PortraitLight.Core;

public enum WaterKind { Ripple, Splash, Drip }

/// <param name="Freeze">Seconds after it starts that make a good still picture. Zero keeps it playing.</param>
/// <param name="Shimmer">It has a square that shimmers for a moment and shows as a pale box when held still; it is switched off.</param>
public sealed record WaterEffect(WaterKind Kind, string Name, string Path, float Freeze, string Description, bool Shimmer = false);

public sealed class PuddleSettings
{
    public const float MinSize = .3f, MaxSize = 8, MinStretch = 1, MaxStretch = 4, MaxLift = .3f;

    /// <summary>Width in meters.</summary>
    public float Size { get; set => field = Water.Clamp(value, MinSize, MaxSize, 1.6f); } = 1.6f;
    /// <summary>How much longer than wide: 1 is round.</summary>
    public float Stretch { get; set => field = Water.Clamp(value, MinStretch, MaxStretch, 1); } = 1.4f;
    /// <summary>Degrees, turning the long side.</summary>
    public float Turn { get; set => field = float.IsFinite(value) ? ((value % 360) + 360) % 360 : 0; }
    /// <summary>Meters above the ground under the character.</summary>
    public float Lift { get; set => field = Water.Clamp(value, 0, MaxLift, .02f); } = .02f;
}

public readonly record struct PuddlePlacement(Vector3 Position, Quaternion Rotation, Vector3 Scale);

public static class Water
{
    /// <summary>
    /// A round water surface from a Kugane garden basin: 16 sides, 1.05 m across, lying flat 0.253 m above the model's
    /// origin. It uses the same material as the pond surfaces that were seen in GPose.
    /// </summary>
    public const string PuddleModel = "bg/ex2/02_est_e3/twn/e3t1/bgparts/e3t1_e0_mizu1.mdl";
    public const float PuddleWidth = 1.05f, PuddleSurface = .253f;
    public const float MaxFreeze = 30;

    public static readonly WaterEffect[] Effects =
    [
        new(WaterKind.Ripple, "Ring of ripples", "vfx/common/eff/foot_swim0f.avfx", .7f, "The ring that spreads around a swimmer.", Shimmer: true),
        new(WaterKind.Ripple, "Wading ripples", "vfx/common/eff/foot_water_a.avfx", .5f, "The ripples of a step in shallow water."),
        new(WaterKind.Ripple, "Wading ripples, wider", "vfx/common/eff/foot_water_b.avfx", .5f, "A larger step in shallow water."),
        new(WaterKind.Ripple, "Stepping into water", "vfx/common/eff/water_in0f.avfx", .4f, "Walking into water."),
        new(WaterKind.Ripple, "Stepping out of water", "vfx/common/eff/water_out0f.avfx", .4f, "Walking out of water.", Shimmer: true),
        new(WaterKind.Splash, "Landing splash", "vfx/common/eff/foot_splash0f.avfx", .3f, "Jumping into water. Freeze it to hang the drops in the air.", Shimmer: true),
        new(WaterKind.Splash, "Landing splash, other", "vfx/common/eff/foot_splash1f.avfx", .3f, "The second version of the landing splash.", Shimmer: true),
        new(WaterKind.Splash, "Diving in", "vfx/common/eff/water_in1f.avfx", .3f, "Diving into water.", Shimmer: true),
        new(WaterKind.Splash, "Climbing out", "vfx/common/eff/water_out1f.avfx", .3f, "Climbing out of water.", Shimmer: true),
        new(WaterKind.Splash, "Sea spray", "bg/ffxiv/sea_s1/common/vfx/eff/s1splash01_o.avfx", .5f, "A wave breaking on rocks, from La Noscea."),
        new(WaterKind.Splash, "Small splash", "bg/ffxiv/wil_w1/common/vfx/eff/w1splash01_y.avfx", 0, "Scenery from Thanalan. It plays by itself."),
        new(WaterKind.Splash, "Big splash", "bg/ex4/06_wil_w5/common/vfx/eff/b2710spla01_f1.avfx", .4f, "Scenery from Endwalker."),
        new(WaterKind.Splash, "Fine spray", "bg/ex5/02_ykt_y6/common/vfx/eff/b3080spla1_a2.avfx", .4f, "Scenery from Dawntrail."),
        new(WaterKind.Splash, "Water spell", "vfx/action/mg_water1/eff/mgc_wter1t0t.avfx", .3f, "The splash of the Water spell."),
        new(WaterKind.Drip, "Dripping wet", "vfx/common/eff/wet_statusloop_c0i.avfx", 0, "Drops and spray, as from someone soaked. Keeps playing."),
        new(WaterKind.Drip, "Falling drops", "bg/ex2/05_zon_z3/common/vfx/eff/z3r3drop01_u.avfx", 0, "Scenery from Heavensward. It plays by itself."),
        new(WaterKind.Drip, "Watering can", "vfx/pc_contentsaction/bkj005_watering/eff/bkj005_watering0t.avfx", 1, "Water poured from a can."),
    ];

    /// <summary>The effect at this path is one of the water effects whose shimmering square is switched off.</summary>
    public static bool HidesShimmer(string path) => Effects.Any(x => x.Shimmer && string.Equals(x.Path, path, StringComparison.OrdinalIgnoreCase));

    public static string KindName(WaterKind kind) => kind switch { WaterKind.Ripple => "Ripples", WaterKind.Splash => "Splashes", _ => "Drops" };

    /// <summary>Where the puddle goes so its surface lies <see cref="PuddleSettings.Lift"/> above the ground.</summary>
    public static PuddlePlacement Puddle(Vector3 ground, PuddleSettings s)
    {
        float wide = s.Size / PuddleWidth;
        var rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, s.Turn * MathF.PI / 180);
        return new(ground with { Y = ground.Y + s.Lift - PuddleSurface }, rotation, new(wide, 1, wide * s.Stretch));
    }

    /// <summary>The ground a puddle stands on, read back from where it is now.</summary>
    public static float GroundUnder(PuddlePlacement placed, float lift) => placed.Position.Y - lift + PuddleSurface;

    /// <summary>True once an effect that should hold still at <paramref name="freezeAt"/> has played that long.</summary>
    public static bool FreezeDue(float time, float freezeAt) => freezeAt > 0 && time >= freezeAt;

    public static float ClampFreeze(float seconds) => Clamp(seconds, 0, MaxFreeze, 0);

    internal static float Clamp(float value, float min, float max, float fallback)
        => float.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;
}
