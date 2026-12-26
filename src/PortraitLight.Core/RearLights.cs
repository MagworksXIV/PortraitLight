// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-25: colors of the two rear lights of the Double rim style. See docs/DOUBLE-RIM-0.4.0-rc19.md.
using System.Numerics;

namespace PortraitLight.Core;

/// <summary>Two rear light colors as 0xRRGGBB, named as they appear in the picture.</summary>
public readonly record struct RearPair(string Name, uint Left, uint Right);

public static class RearLights
{
    public const string LeftRole = "Left rim", RightRole = "Right rim";
    public static readonly RearPair[] Pairs = [
        new("Orange and blue", 0xFF8A2E, 0x3D8CFF),
        new("Pink and cyan", 0xFF4FA8, 0x33D6FF),
        new("Violet and orange", 0x8A55FF, 0xFF8A3A),
        new("Cream and teal", 0xFFE2C0, 0x2FC9B8),
        new("Gold", 0xFFB347, 0xFFB347),
        new("Soft white", 0xFFF0E4, 0xFFF0E4)];

    private const int Bins = 24;
    private const float NeutralBelow = .1f;     // average saturation of a side that counts as colorless
    private const float SameHue = .1f, OtherHue = .15f, AccentShare = .2f;

    public static Vector3 ToColor(uint rgb) => new Vector3(rgb >> 16 & 255, rgb >> 8 & 255, rgb & 255) / 255;
    public static uint ToRgb(Vector3 color)
    {
        static uint Channel(float x) => (uint)MathF.Round(Math.Clamp(x, 0, 1) * 255);
        return Channel(color.X) << 16 | Channel(color.Y) << 8 | Channel(color.Z);
    }

    public static bool FromScene(Settings s) => s.Style == Style.DoubleRim && s.RearFromScene;
    /// <summary>These settings need a sample of the picture before the lights can be placed.</summary>
    public static bool NeedsSample(Settings s) => s.AutoColor || FromScene(s);
    public static Settings WithScene(Settings s, ScenePalette palette)
        => FromScene(s) ? s with { RearLeft = ToRgb(palette.Left), RearRight = ToRgb(palette.Right) } : s;

    /// <summary>The pair the settings use, in either order, or -1 for colors picked by hand.</summary>
    public static int PairOf(Settings s) => Array.FindIndex(Pairs, p =>
        (p.Left == s.RearLeft && p.Right == s.RearRight) || (p.Left == s.RearRight && p.Right == s.RearLeft));

    /// <summary>
    /// The color of the face light, and how much brighter it has to be to make up for it. Two different rear colors mostly
    /// cancel out, so the face stays near neutral between orange and blue and turns warm between two gold lights.
    /// </summary>
    public static (Vector3 Color, float Lift) Face(Settings s)
    {
        var both = (ToColor(s.RearLeft) + ToColor(s.RearRight)) / 2;
        float max = MathF.Max(both.X, MathF.Max(both.Y, both.Z));
        if(max < .01f) return (Vector3.One, 1);
        var color = Vector3.Lerp(Vector3.One, both / max, s.FaceColor);
        float light = Vector3.Dot(color * color, new Vector3(.2126f, .7152f, .0722f));
        return (color, Math.Clamp(MathF.Sqrt(1 / MathF.Max(light, 1e-3f)), 1, 1.5f));
    }

    /// <summary>Evens out how bright two colors look, because violet and blue carry much less light than orange or cyan.</summary>
    public static float Balance(Vector3 color)
    {
        float light = Vector3.Dot(color * color, new Vector3(.2126f, .7152f, .0722f));
        return Math.Clamp(MathF.Sqrt(.4f / MathF.Max(light, 1e-3f)), .75f, 1.5f);
    }

    /// <summary>
    /// The color that glows most on each side of the character. Lamps and signs count for more than dark walls. When both
    /// sides glow in the same color and the picture has a clear second one, the side with more of it gets that.
    /// </summary>
    /// <param name="background">Background pixels and how far they are across the picture, 0 to 1.</param>
    /// <param name="center">Where the character stands across the picture.</param>
    public static (Vector3 Left, Vector3 Right) Pick(IReadOnlyList<(Vector3 Color, float Across)> background, float center)
    {
        var left = new Glow(background.Where(x => x.Across < center).Select(x => x.Color));
        var right = new Glow(background.Where(x => x.Across >= center).Select(x => x.Color));
        if(left.Total <= 0) left = right;
        if(right.Total <= 0) right = left;
        int l = left.Peak(), r = right.Peak();
        if(!left.Neutral && !right.Neutral && Distance(l, r) < SameHue)
        {
            int main = left.Window(l) + right.Window(l) >= left.Window(r) + right.Window(r) ? l : r;
            float strongest = left.Window(main) + right.Window(main);
            int second = Enumerable.Range(0, Bins).Where(b => Distance(b, main) >= OtherHue).MaxBy(b => left.Window(b) + right.Window(b));
            if(left.Window(second) + right.Window(second) >= strongest * AccentShare)
            {
                if(left.Window(second) / left.Total > right.Window(second) / right.Total) l = second;
                else r = second;
            }
        }
        return (left.At(l, right), right.At(r, left));
    }

    private static float Distance(int a, int b) => AutoColor.HueDistance(a / (float)Bins, b / (float)Bins);

    private sealed class Glow
    {
        private readonly float[] weight = new float[Bins];
        private readonly Vector3[] sum = new Vector3[Bins];
        public float Total { get; }
        public bool Neutral { get; }

        public Glow(IEnumerable<Vector3> colors)
        {
            float light = 0;
            foreach(var c in colors)
            {
                float max = MathF.Max(c.X, MathF.Max(c.Y, c.Z)), min = MathF.Min(c.X, MathF.Min(c.Y, c.Z));
                // Saturation times the square of the brightness.
                float w = (max - min) * max;
                int bin = Math.Min(Bins - 1, (int)(AutoColor.Hue(c) * Bins));
                weight[bin] += w; sum[bin] += c * w;
                Total += w; light += max * max;
            }
            Neutral = light <= 0 || Total / light < NeutralBelow;
        }

        // A color often straddles two neighboring bins.
        public float Window(int bin) => weight[(bin + Bins - 1) % Bins] + weight[bin] + weight[(bin + 1) % Bins];
        public int Peak() => Enumerable.Range(0, Bins).MaxBy(Window);

        /// <summary>The average color around a bin at full brightness. A color this side lacks is taken from the other side.</summary>
        public Vector3 At(int bin, Glow other)
        {
            var from = Window(bin) > 0 ? this : other;
            float total = from.Window(bin);
            if(total <= 0) return Vector3.One;
            var c = (from.sum[(bin + Bins - 1) % Bins] + from.sum[bin] + from.sum[(bin + 1) % Bins]) / total;
            float max = MathF.Max(c.X, MathF.Max(c.Y, c.Z)), min = MathF.Min(c.X, MathF.Min(c.Y, c.Z)), saturation = (max - min) / MathF.Max(max, 1e-4f);
            return AutoColor.Hsv(AutoColor.Hue(c), Neutral ? MathF.Min(saturation, .12f) : Math.Clamp(saturation * 1.15f, .35f, .85f));
        }
    }
}
