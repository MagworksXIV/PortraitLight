// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-30: haze, a breeze and a wet sheen to suit each light style.
using System.Numerics;

namespace PortraitLight.Core;

/// <summary>What the surroundings add to a light style, each from 0 (nothing) to 1, and the color of the haze.</summary>
public sealed record StyleAir(Style Style, float Haze, Vector3 HazeColor, float Breeze, float Wet, string Why);

/// <summary>The game's fog, as Brio and Ktisis name its fields. Distance is where the fog starts.</summary>
public readonly record struct FogValues(Vector4 Color, float Distance, float Thickness, float Opacity);

/// <summary>What to set, worked out from the zone's own values. Null leaves that part as the zone has it.</summary>
public sealed record AirLook(float Haze, Vector3 HazeColor, float Breeze, float Wet, string Why)
{
    public bool Empty => Haze <= 0 && Breeze <= 0 && Wet <= 0;
}

public static class StyleSurroundings
{
    static Vector3 Rgb(float r, float g, float b) => new(r, g, b);

    /// <summary>One row for every style, in the styles' order.</summary>
    public static readonly StyleAir[] ForStyles =
    [
        new(Style.ThreePoint, 0, Rgb(.8f, .8f, .8f), .25f, 0, "Clear air like a studio, and a little breeze in the hair."),
        new(Style.Rembrandt, .15f, Rgb(.95f, .82f, .65f), 0, 0, "A faint warm haze, like an old painter's room."),
        new(Style.Loop, 0, Rgb(.8f, .8f, .8f), .2f, 0, "Clear air keeps the face crisp; a light breeze moves the hair."),
        new(Style.Butterfly, 0, Rgb(.8f, .8f, .8f), .35f, 0, "A glamour shot: clear air and a fan on the hair."),
        new(Style.Clamshell, 0, Rgb(.8f, .8f, .8f), .35f, 0, "A beauty shot: clear air and a fan on the hair."),
        new(Style.Split, .2f, Rgb(.6f, .62f, .66f), 0, 0, "A grey haze keeps the dark half from turning flat black."),
        new(Style.Rim, .45f, Rgb(.75f, .8f, .9f), .3f, 0, "Haze shows the light from behind and makes the edge glow."),
        new(Style.HighKey, .1f, Rgb(1, 1, 1), .3f, 0, "A pale, airy haze and a breeze for a bright, light feel."),
        new(Style.LowKey, .35f, Rgb(.25f, .28f, .35f), 0, 0, "A dark blue haze swallows what is behind them."),
        new(Style.Cinematic, .5f, Rgb(.6f, .7f, .8f), .3f, 0, "A cool haze so the beams show, as in a film, against the warm key."),
        new(Style.NeonCyberpunk, .55f, Rgb(.55f, .35f, .8f), .15f, .45f, "A rainy neon street: a colored haze for the glow and a wet sheen that catches it."),
        new(Style.BlackAndAmber, .3f, Rgb(.9f, .6f, .3f), 0, 0, "A smoky amber haze around the warm light."),
        new(Style.DoubleRim, .4f, Rgb(.7f, .7f, .8f), .25f, 0, "Haze makes both rim lights show and the edges glow."),
        new(Style.SplitWithFill, .15f, Rgb(.6f, .62f, .66f), 0, 0, "A light haze softens the shadow side."),
        new(Style.Flat, 0, Rgb(.8f, .8f, .8f), 0, 0, "Even, plain light: nothing is added."),
        new(Style.Badger, .2f, Rgb(.6f, .62f, .66f), 0, 0, "A grey haze behind the stripes of light."),
        new(Style.HairLight, .2f, Rgb(.8f, .8f, .85f), .45f, 0, "A breeze lifts the hair for the hair light to pick out."),
    ];

    public static StyleAir For(Style style) => ForStyles[(int)style];

    /// <summary>How much of the breeze to use: hair across a close face looks untidy, while a full-length picture shows clothes moving.</summary>
    public static float BreezeShare(Framing framing) => framing switch
    {
        Framing.Portrait => .5f,
        Framing.HalfBody => .8f,
        _ => 1,
    };

    /// <summary>How wet the character looks when water is in the picture.</summary>
    public const float WaterWet = .6f;
    public const float MaxStrength = 2;

    /// <summary>What to add for this style and picture. Strength 1 is as suggested.</summary>
    public static AirLook Choose(Style style, Framing framing, bool water, float strength, bool haze = true, bool breeze = true, bool wet = true)
    {
        var air = For(style);
        float s = Math.Clamp(float.IsFinite(strength) ? strength : 1, 0, MaxStrength);
        float h = haze ? Math.Min(1, air.Haze * s) : 0;
        float b = breeze ? Math.Min(1.5f, air.Breeze * BreezeShare(framing) * s) : 0;
        float w = wet ? Math.Min(1, Math.Max(air.Wet, water ? WaterWet : 0) * s) : 0;
        string why = water && air.Wet < WaterWet && wet ? air.Why + " Water is in the picture, so they look wet." : air.Why;
        return new(h, air.HazeColor, b, w, why);
    }

    // The nearest the fog may start, so it never covers the character's face.
    public const float NearestFog = 6;
    // Where a full haze starts, and how thick and opaque it gets. Inside the game's usual ranges.
    const float HazeStart = 12, HazeThickness = 40, HazeOpacity = .7f;
    /// <summary>Wind speed at a full breeze. Ktisis lets it run from 0 to 1.5.</summary>
    public const float BreezeSpeed = 1;

    static float Lerp(float a, float b, float t) => a + (b - a) * t;

    /// <summary>The fog for this haze, from the zone's own fog. Haze 0 gives the zone's fog back unchanged.</summary>
    public static FogValues Fog(FogValues zone, float haze, Vector3 color)
    {
        float t = Math.Clamp(haze, 0, 1);
        if(t <= 0) return zone;
        var rgb = Vector3.Lerp(new(zone.Color.X, zone.Color.Y, zone.Color.Z), color, t * .8f);
        // Only ever nearer, thicker and more opaque than the zone already is, never less.
        float start = zone.Distance < NearestFog ? zone.Distance : Math.Max(NearestFog, Lerp(zone.Distance, Math.Min(zone.Distance, HazeStart), t));
        float thickness = Math.Min(100, Lerp(zone.Thickness, Math.Max(zone.Thickness, HazeThickness), t));
        float opacity = Lerp(zone.Opacity, Math.Max(zone.Opacity, HazeOpacity), t);
        return new(new(rgb, zone.Color.W), start, thickness, opacity);
    }

    /// <summary>The wind speed for this breeze, never slower than the zone's own wind.</summary>
    public static float Wind(float zone, float breeze) => breeze <= 0 ? zone : Math.Max(zone, breeze * BreezeSpeed);

    /// <summary>The wetness and how far up the body it goes (Brio's 0 to 3), never drier than the character already is.</summary>
    public static (float Wet, float Depth) Wetness(float zoneWet, float zoneDepth, float wet)
        => wet <= 0 ? (zoneWet, zoneDepth) : (Math.Max(zoneWet, Math.Clamp(wet, 0, 1)), Math.Max(zoneDepth, 3));
}
