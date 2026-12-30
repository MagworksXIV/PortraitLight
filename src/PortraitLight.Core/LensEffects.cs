// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-30: rain, frost and other things on the lens or a window in front of it. The preview and the saved
// picture use the same drops and the same drawing; the drops bend the scene behind them.
using System.Numerics;

namespace PortraitLight.Core;

public enum LensEffect { None, RainLens, RainWindow, Drizzle, Steam, Frost, Snow, Dust, Bokeh, LightLeak, Grain }

/// <param name="Color">Null when the effect has no color to choose.</param>
public sealed record LensKind(LensEffect Effect, string Name, string Description, uint? Color = null);

/// <summary>A water drop, in pixels of the picture.</summary>
/// <param name="Bend">How far out the drop looks, in its own radii at the middle. Negative turns the view upside down, as a real drop does.</param>
public readonly record struct LensDrop(Vector2 Center, Vector2 Radius, float Bend);

/// <summary>Where water ran down the glass: a line of points, in pixels, and its width.</summary>
public sealed record LensTrail(Vector2[] Points, float Width);

/// <summary>What one effect puts on a picture of a given size.</summary>
public sealed record LensLayout(LensDrop[] Drops, LensTrail[] Trails);

public static class LensEffects
{
    public static readonly LensKind[] Kinds =
    [
        new(LensEffect.None, "No effect", "The picture as it is."),
        new(LensEffect.RainLens, "Rain on the lens", "Big round drops on the camera, each showing the scene upside down."),
        new(LensEffect.RainWindow, "Rain on a window", "Drops of every size, and some running down with a wet trail."),
        new(LensEffect.Drizzle, "Fine drizzle", "Hundreds of tiny drops, like the start of a shower."),
        new(LensEffect.Steam, "Steamed-up window", "Misty glass with clear lines where drops ran down."),
        new(LensEffect.Frost, "Frosted window", "Ice crystals growing in from the edges."),
        new(LensEffect.Snow, "Snow on the lens", "Soft flakes stuck to the camera, mostly near the edges."),
        new(LensEffect.Dust, "Dusty lens", "Faint rings and specks of dust, like an old camera."),
        new(LensEffect.Bokeh, "Bokeh lights", "Soft glowing circles from lights out of focus.", 0xFFD9A0),
        new(LensEffect.LightLeak, "Light leak", "Warm light spilling in from one side, like old film.", 0xFF8A3D),
        new(LensEffect.Grain, "Film grain", "Fine grain over the whole picture."),
    ];

    public static int IndexOf(LensEffect effect) => Math.Max(0, Array.FindIndex(Kinds, x => x.Effect == effect));

    /// <summary>The most drops and points one effect may use, so a huge amount cannot stall the game.</summary>
    public const int MaxDrops = 6000, MaxSpots = 12000;

    /// <summary>The drops and trails of the effect. The same settings give the same layout at any size of the same shape.</summary>
    public static LensLayout Layout(int width, int height, BorderSettings s)
    {
        var drops = new List<LensDrop>();
        var trails = new List<LensTrail>();
        float u = Math.Min(width, height), area = width / u * (height / u);
        float amount = Amount(s), size = Size(s);
        var rng = new Rng(Seed(s, 1));
        switch(s.Effect)
        {
            case LensEffect.RainLens:
                Scatter(drops, ref rng, width, height, (int)MathF.Round(16 * amount * area), u * .03f * size, u * .11f * size, -1f, 1.12f, true);
                break;
            case LensEffect.RainWindow:
                Run(drops, trails, ref rng, width, height, (int)MathF.Ceiling(5 * amount * area), u * .016f * size, -2.4f);
                Scatter(drops, ref rng, width, height, (int)MathF.Round(34 * amount * area), u * .009f * size, u * .04f * size, -2.4f, 1.08f, true);
                Scatter(drops, ref rng, width, height, (int)MathF.Round(260 * amount * area), u * .0022f * size, u * .007f * size, -2.6f, 1.05f, true);
                break;
            case LensEffect.Drizzle:
                Scatter(drops, ref rng, width, height, (int)MathF.Round(900 * amount * area), u * .0016f * size, u * .0075f * size, -2.6f, 1.05f, true);
                break;
            case LensEffect.Steam:
                Run(drops, trails, ref rng, width, height, (int)MathF.Ceiling(6 * amount * area), u * .012f * size, -2.4f);
                Scatter(drops, ref rng, width, height, (int)MathF.Round(12 * amount * area), u * .006f * size, u * .016f * size, -2.4f, 1.1f, true);
                break;
        }
        return new([.. drops.Take(MaxDrops)], [.. trails]);
    }

    /// <summary>Where the drop takes the color for this point from; the point itself when it is outside the drop.</summary>
    public static Vector2 Sample(in LensDrop d, Vector2 p)
    {
        var q = (p - d.Center) / d.Radius;
        float r2 = q.LengthSquared();
        if(!(r2 < 1))
            return p;
        // Toward its rim a drop curves faster, so it shows more of the scene there.
        return d.Center + (p - d.Center) * (d.Bend * (1 + .45f * r2));
    }

    /// <summary>
    /// The effect alone, as RGBA rows from the top, not premultiplied and clear where the picture shows: shading of the drops,
    /// mist, frost, flakes and so on. The bending of the scene inside the drops is not in it.
    /// </summary>
    public static byte[] Overlay(int width, int height, BorderSettings s) => Overlay(width, height, s, Layout(width, height, s));

    public static byte[] Overlay(int width, int height, BorderSettings s, LensLayout layout)
    {
        var px = new Canvas(width, height);
        if(s.Effect == LensEffect.None)
            return px.Pixels;
        float u = Math.Min(width, height), amount = Amount(s), size = Size(s), area = width / u * (height / u);
        uint seed = Seed(s, 2);
        var rng = new Rng(Seed(s, 3));
        var tint = Rgb(s.EffectColor);
        switch(s.Effect)
        {
            case LensEffect.RainWindow:
                foreach(var t in layout.Trails)
                    px.Trail(t, new Vector3(.86f, .9f, .95f), .16f);
                break;
            case LensEffect.Steam:
            {
                var clear = new float[width * height];
                foreach(var t in layout.Trails)
                    Mark(clear, width, height, t);
                float thick = Math.Clamp(.36f + .16f * amount, .3f, .78f);
                Parallel.For(0, height, y =>
                {
                    for(int x = 0; x < width; x++)
                    {
                        float n = Fbm(x / u * 5 / size, y / u * 5 / size, seed, 4);
                        // Mist gathers toward the bottom and the edges of the glass.
                        float edge = Math.Min(Math.Min(x, width - x), Math.Min(y, height - y)) / u;
                        float a = thick * (.72f + .45f * n) * (1 + .25f * (y / (float)height) + .2f * Clamp01(1 - edge * 6));
                        a *= 1 - clear[y * width + x];
                        px.Put(x, y, new Vector3(.86f, .89f, .92f) * (.96f + .06f * n), Clamp01(a));
                    }
                });
                // Tiny beads of water in the mist.
                int beads = Math.Min(MaxSpots, (int)(2200 * amount * area));
                for(int i = 0; i < beads; i++)
                {
                    var p = new Vector2(rng.Next() * width, rng.Next() * height);
                    int at = Math.Clamp((int)p.Y, 0, height - 1) * width + Math.Clamp((int)p.X, 0, width - 1);
                    if(clear[at] > .5f)
                        continue;
                    float r = u * (.0007f + .0016f * rng.Next()) * size;
                    px.Spot(p, r, new Vector3(.55f, .6f, .66f), .32f, .2f);
                    px.Spot(p - new Vector2(r, r) * .35f, r * .4f, Vector3.One, .5f, .5f);
                }
                break;
            }
            case LensEffect.Frost:
            {
                // A frosted haze along the edges, thickest in the corners...
                float reach = .13f * (.6f + .4f * amount) * u;
                Parallel.For(0, height, y =>
                {
                    for(int x = 0; x < width; x++)
                    {
                        float ex = Math.Min(x, width - x), ey = Math.Min(y, height - y);
                        float edge = Math.Min(ex, ey) - .45f * Math.Max(0, reach * 1.6f - Math.Max(ex, ey));
                        float n = Fbm(x / u * 9 / size, y / u * 9 / size, seed, 4);
                        float a = .6f * Smooth(reach * (.5f + .9f * n), 0, edge);
                        if(a > 0)
                            px.Put(x, y, new Vector3(.86f, .92f, .98f), a);
                    }
                });
                // ...and feathery crystals growing inward from it.
                int crystals = Math.Min(1600, (int)MathF.Round(150 * amount * (width + height) / u));
                for(int i = 0; i < crystals; i++)
                {
                    float along = rng.Next();
                    int side = (int)(rng.Next() * 4);
                    var start = side switch
                    {
                        0 => new Vector2(0, along * height), 1 => new Vector2(width, along * height),
                        2 => new Vector2(along * width, 0), _ => new Vector2(along * width, height),
                    };
                    float inward = side switch { 0 => 0, 1 => MathF.PI, 2 => MathF.PI / 2, _ => -MathF.PI / 2 };
                    // Crystals near a corner reach further.
                    float corner = 1 - Math.Min(along, 1 - along) * 2;
                    float length = reach * (.25f + .75f * rng.Next() + .9f * corner * corner) * size;
                    Crystal(px, ref rng, start, inward + (rng.Next() - .5f) * 1.4f, length, Math.Max(1, u * .0009f * size), 3);
                }
                break;
            }
            case LensEffect.Snow:
            {
                int flakes = (int)MathF.Round(13 * amount * area);
                for(int i = 0; i < flakes; i++)
                {
                    var p = NearEdge(ref rng, width, height, u, .7f, .16f);
                    float r = u * (.016f + .05f * rng.Next() * rng.Next()) * size;
                    px.Flake(p, r, seed + (uint)i * 31);
                }
                int bits = Math.Min(MaxSpots, (int)MathF.Round(70 * amount * area));
                for(int i = 0; i < bits; i++)
                {
                    var p = NearEdge(ref rng, width, height, u, .5f, .25f);
                    px.Spot(p, u * (.0025f + .005f * rng.Next()) * size, new Vector3(.97f, .98f, 1), .75f, .55f);
                }
                break;
            }
            case LensEffect.Dust:
            {
                int rings = (int)MathF.Round(34 * amount * area);
                for(int i = 0; i < rings; i++)
                {
                    var p = new Vector2(rng.Next() * width, rng.Next() * height);
                    float r = u * (.012f + .035f * rng.Next()) * size;
                    px.Ring(p, r, new Vector3(.93f, .92f, .88f), .08f + .09f * rng.Next(), .55f);
                }
                int specks = Math.Min(MaxSpots, (int)MathF.Round(220 * amount * area));
                for(int i = 0; i < specks; i++)
                {
                    var p = new Vector2(rng.Next() * width, rng.Next() * height);
                    bool dark = rng.Next() < .7f;
                    px.Spot(p, u * (.0006f + .0012f * rng.Next()) * size, dark ? new Vector3(.12f, .11f, .1f) : new Vector3(.95f), dark ? .4f : .3f, .4f);
                }
                int hairs = (int)MathF.Round(2 * amount * area);
                for(int i = 0; i < hairs; i++)
                {
                    var p = new Vector2(rng.Next() * width, rng.Next() * height);
                    var pts = new Vector2[18];
                    float angle = rng.Next() * MathF.Tau, turn = (rng.Next() - .5f) * .5f, step = u * .006f * size;
                    for(int k = 0; k < pts.Length; k++, angle += turn)
                    {
                        pts[k] = p;
                        p += new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * step;
                    }
                    px.Trail(new LensTrail(pts, Math.Max(1, u * .0008f)), new Vector3(.1f), .35f);
                }
                break;
            }
            case LensEffect.Bokeh:
            {
                int lights = (int)MathF.Round(24 * amount * area);
                for(int i = 0; i < lights; i++)
                {
                    // Lights sit mostly along the top and the sides, away from the face.
                    var p = NearEdge(ref rng, width, height, u, .8f, .3f);
                    float r = u * (.025f + .07f * rng.Next()) * size;
                    float hue = rng.Next();
                    var c = Vector3.Lerp(tint, hue < .5f ? Vector3.One : new Vector3(tint.Z, tint.X, tint.Y) * .5f + tint * .5f, hue * .7f);
                    px.Ring(p, r, c, .16f + .2f * rng.Next(), .3f);
                }
                break;
            }
            case LensEffect.LightLeak:
            {
                var second = new Vector3(1, .24f, .42f);
                int side = (int)(rng.Next() * 4);
                var from = side switch
                {
                    0 => new Vector2(0, height * (.2f + .3f * rng.Next())),
                    1 => new Vector2(width, height * (.2f + .3f * rng.Next())),
                    2 => new Vector2(width * (.15f + .7f * rng.Next()), 0),
                    _ => new Vector2(rng.Next() < .5f ? 0 : width, rng.Next() < .5f ? 0 : height),
                };
                float reach = u * .95f * size, strength = Math.Clamp(.5f + .22f * amount, .2f, .92f);
                Parallel.For(0, height, y =>
                {
                    for(int x = 0; x < width; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), from) / reach;
                        float n = Fbm(x / u * 2.2f, y / u * 2.2f, seed, 3);
                        float a = strength * MathF.Exp(-d * d * (1.6f - .8f * n));
                        if(a < .002f)
                            continue;
                        px.Put(x, y, Vector3.Lerp(Vector3.One * .5f + tint * .5f, Vector3.Lerp(tint, second, Clamp01(d * 1.2f)), Clamp01(d * 2.5f)), Clamp01(a));
                    }
                });
                break;
            }
            case LensEffect.Grain:
            {
                float strength = .1f * amount, cell = Math.Max(1, size * Math.Max(1, u / 1080));
                Parallel.For(0, height, y =>
                {
                    for(int x = 0; x < width; x++)
                    {
                        float n = Value(x / cell, y / cell, seed) + Value(x / cell + 17.3f, y / cell + 5.1f, seed + 1) - 1;
                        px.Put(x, y, n > 0 ? Vector3.One : Vector3.Zero, Clamp01(Math.Abs(n) * 2 * strength));
                    }
                });
                break;
            }
        }
        foreach(var d in layout.Drops)
            px.Drop(d);
        return px.Pixels;
    }

    /// <summary>Puts the effect on a tightly packed, opaque RGBA picture: the drops bend what is behind them, then the overlay goes on top.</summary>
    public static void Apply(byte[] picture, int width, int height, BorderSettings s)
    {
        if(s.Effect == LensEffect.None)
            return;
        if(picture.Length != width * height * 4)
            throw new ArgumentException("The picture data does not match its size.");
        var layout = Layout(width, height, s);
        if(layout.Drops.Length > 0)
        {
            var scene = (byte[])picture.Clone();
            foreach(var d in layout.Drops)
                Bend(scene, picture, width, height, d);
        }
        var over = Overlay(width, height, s, layout);
        Parallel.For(0, height, y =>
        {
            for(int i = y * width * 4, end = i + width * 4; i < end; i += 4)
            {
                int a = over[i + 3];
                if(a == 0)
                    continue;
                for(int c = 0; c < 3; c++)
                    picture[i + c] = (byte)((over[i + c] * a + picture[i + c] * (255 - a) + 127) / 255);
            }
        });
    }

    /// <summary>Lays one RGBA layer over another, both not premultiplied.</summary>
    public static void Over(byte[] under, byte[] over)
    {
        if(under.Length != over.Length)
            throw new ArgumentException("The layers have different sizes.");
        for(int i = 0; i < under.Length; i += 4)
        {
            int a = over[i + 3];
            if(a == 0)
                continue;
            int b = under[i + 3];
            if(a == 255 || b == 0)
            {
                over.AsSpan(i, 4).CopyTo(under.AsSpan(i, 4));
                continue;
            }
            float fa = a / 255f, fb = b / 255f * (1 - fa), out_ = fa + fb;
            for(int c = 0; c < 3; c++)
                under[i + c] = (byte)Math.Clamp((over[i + c] * fa + under[i + c] * fb) / out_ + .5f, 0, 255);
            under[i + 3] = (byte)Math.Clamp(out_ * 255 + .5f, 0, 255);
        }
    }

    private static void Bend(byte[] scene, byte[] picture, int width, int height, in LensDrop d)
    {
        int x0 = Math.Max(0, (int)(d.Center.X - d.Radius.X - 1)), x1 = Math.Min(width - 1, (int)(d.Center.X + d.Radius.X + 1));
        int y0 = Math.Max(0, (int)(d.Center.Y - d.Radius.Y - 1)), y1 = Math.Min(height - 1, (int)(d.Center.Y + d.Radius.Y + 1));
        float soft = Math.Min(d.Radius.X, d.Radius.Y);
        for(int y = y0; y <= y1; y++)
            for(int x = x0; x <= x1; x++)
            {
                var p = new Vector2(x + .5f, y + .5f);
                float r = ((p - d.Center) / d.Radius).Length();
                float cover = Clamp01((1 - r) * soft + .5f);
                if(cover <= 0)
                    continue;
                var at = Sample(d, p * (1 - 1e-4f) + d.Center * 1e-4f);
                int o = (y * width + x) * 4;
                for(int c = 0; c < 3; c++)
                {
                    float v = Bilinear(scene, width, height, at, c);
                    picture[o + c] = (byte)Math.Clamp(v * cover + picture[o + c] * (1 - cover) + .5f, 0, 255);
                }
            }
    }

    private static float Bilinear(byte[] img, int width, int height, Vector2 at, int c)
    {
        float fx = Math.Clamp(at.X - .5f, 0, width - 1), fy = Math.Clamp(at.Y - .5f, 0, height - 1);
        int x = Math.Min((int)fx, width - 2 < 0 ? 0 : width - 2), y = Math.Min((int)fy, height - 2 < 0 ? 0 : height - 2);
        int x2 = Math.Min(x + 1, width - 1), y2 = Math.Min(y + 1, height - 1);
        float tx = fx - x, ty = fy - y;
        float a = img[(y * width + x) * 4 + c], b = img[(y * width + x2) * 4 + c];
        float e = img[(y2 * width + x) * 4 + c], f = img[(y2 * width + x2) * 4 + c];
        return (a + (b - a) * tx) * (1 - ty) + (e + (f - e) * tx) * ty;
    }

    // Drops that do not touch each other; a few tries each, so a full picture simply gets fewer.
    private static void Scatter(List<LensDrop> drops, ref Rng rng, int width, int height, int count, float small, float big, float bend, float tall, bool apart)
    {
        count = Math.Min(count, MaxDrops - drops.Count);
        for(int i = 0; i < count; i++)
            for(int attempt = 0; attempt < 6; attempt++)
            {
                float t = rng.Next();
                float r = small + (big - small) * t * t * t;
                var radius = new Vector2(r, r * (1 + (tall - 1) * rng.Next()));
                var c = new Vector2(rng.Next() * width, rng.Next() * height);
                if(apart && drops.Any(d => Vector2.Distance(d.Center, c) < Math.Max(d.Radius.X, d.Radius.Y) + radius.Y + 1))
                    continue;
                drops.Add(new(c, radius, bend * (.9f + .2f * rng.Next())));
                break;
            }
    }

    // Drops that ran down the glass: a heavy drop at the bottom, a wavy wet line above and a few beads left on it.
    private static void Run(List<LensDrop> drops, List<LensTrail> trails, ref Rng rng, int width, int height, int count, float r, float bend)
    {
        for(int i = 0; i < count; i++)
        {
            float x = (.04f + .92f * rng.Next()) * width, bottom = (.35f + .62f * rng.Next()) * height;
            float top = Math.Max(0, bottom - (.3f + .7f * rng.Next()) * height), head = r * (.8f + .5f * rng.Next());
            // Water runs nearly straight down, with small kinks where it met a speck on the glass.
            float sway = head * (.3f + .9f * rng.Next()), wave = (.6f + 1.2f * rng.Next()) / height, phase = rng.Next() * MathF.Tau;
            int steps = Math.Max(2, (int)((bottom - top) / Math.Max(1, head * .8f)));
            var pts = new Vector2[steps + 1];
            float kink = 0;
            for(int k = 0; k <= steps; k++)
            {
                float y = top + (bottom - top) * k / steps;
                if(rng.Next() < .12f)
                    kink += (rng.Next() - .5f) * head * .8f;
                pts[k] = new Vector2(x + sway * MathF.Sin(y * wave * MathF.Tau + phase) + kink, y);
            }
            trails.Add(new LensTrail(pts, head * .4f));
            var end = pts[^1];
            drops.Add(new(end + new Vector2(0, head * .3f), new Vector2(head, head * 1.3f), bend));
            for(float y = top + head * 2; y < bottom - head * 3; y += head * (2 + 4 * rng.Next()))
            {
                if(rng.Next() < .35f)
                    continue;
                var at = pts[Math.Clamp((int)((y - top) / (bottom - top) * steps), 0, steps)];
                float b = head * (.18f + .3f * rng.Next());
                drops.Add(new(at, new Vector2(b, b * 1.1f), bend));
            }
        }
    }

    // One frost crystal: a slightly bending spine with side branches at about sixty degrees, which branch again.
    private static void Crystal(Canvas px, ref Rng rng, Vector2 at, float angle, float length, float width, int depth)
    {
        float step = Math.Max(1.5f, length / 9);
        var pts = new List<Vector2> { at };
        float bend = (rng.Next() - .5f) * .08f;
        for(float gone = 0; gone < length; gone += step)
        {
            angle += bend + (rng.Next() - .5f) * .2f;
            at += new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * step;
            pts.Add(at);
            // Branches leave in pairs, like the barbs of a feather, and get shorter toward the tip.
            if(depth > 0 && rng.Next() < .6f)
            {
                float left = length - gone, spread = .95f + .2f * rng.Next();
                Crystal(px, ref rng, at, angle + spread, left * (.2f + .3f * rng.Next()), Math.Max(1, width * .8f), depth - 1);
                if(rng.Next() < .7f)
                    Crystal(px, ref rng, at, angle - spread, left * (.2f + .3f * rng.Next()), Math.Max(1, width * .8f), depth - 1);
            }
        }
        px.Trail(new LensTrail([.. pts], width), new Vector3(.95f, .98f, 1), depth == 3 ? .5f : .34f);
    }

    private static void Mark(float[] clear, int width, int height, LensTrail t)
    {
        float w = t.Width * 1.2f;
        for(int k = 1; k < t.Points.Length; k++)
        {
            var a = t.Points[k - 1]; var b = t.Points[k];
            int x0 = Math.Max(0, (int)(Math.Min(a.X, b.X) - w - 2)), x1 = Math.Min(width - 1, (int)(Math.Max(a.X, b.X) + w + 2));
            int y0 = Math.Max(0, (int)(Math.Min(a.Y, b.Y) - w - 2)), y1 = Math.Min(height - 1, (int)(Math.Max(a.Y, b.Y) + w + 2));
            for(int y = y0; y <= y1; y++)
                for(int x = x0; x <= x1; x++)
                {
                    float d = Segment(new Vector2(x + .5f, y + .5f), a, b);
                    float v = Clamp01((w - d) / Math.Max(1, w * .35f));
                    int o = y * width + x;
                    if(v > clear[o])
                        clear[o] = v;
                }
        }
    }

    private static float Segment(Vector2 p, Vector2 a, Vector2 b)
    {
        var e = b - a;
        float t = e.LengthSquared() > 0 ? Clamp01(Vector2.Dot(p - a, e) / e.LengthSquared()) : 0;
        return Vector2.Distance(p, a + e * t);
    }

    private static Vector2 NearEdge(ref Rng rng, int width, int height, float u, float chance, float within)
    {
        var p = new Vector2(rng.Next() * width, rng.Next() * height);
        if(rng.Next() >= chance)
            return p;
        float depth = rng.Next() * rng.Next() * within * u;
        return (int)(rng.Next() * 4) switch
        {
            0 => p with { X = depth },
            1 => p with { X = width - depth },
            2 => p with { Y = depth },
            _ => p with { Y = height - depth },
        };
    }

    private static float Amount(BorderSettings s) => float.IsFinite(s.Amount) ? Math.Clamp(s.Amount, BorderSettings.MinAmount, BorderSettings.MaxAmount) : 1;
    private static float Size(BorderSettings s) => float.IsFinite(s.EffectSize) ? Math.Clamp(s.EffectSize, BorderSettings.MinEffectSize, BorderSettings.MaxEffectSize) : 1;
    private static uint Seed(BorderSettings s, uint part) => Mix((uint)s.Pattern * 0x9E3779B1u ^ (uint)s.Effect * 0x85EBCA77u ^ part * 0xC2B2AE3Du);

    private static uint Mix(uint h)
    {
        h ^= h >> 16; h *= 0x7FEB352Du; h ^= h >> 15; h *= 0x846CA68Bu; h ^= h >> 16;
        return h;
    }

    private static float Hash(int x, int y, uint seed) => (Mix((uint)x * 0x8DA6B343u ^ (uint)y * 0xD8163841u ^ seed) & 0xFFFFFF) / 16777216f;

    private static float Value(float x, float y, uint seed)
    {
        float fx = MathF.Floor(x), fy = MathF.Floor(y);
        int ix = (int)fx, iy = (int)fy;
        float tx = x - fx, ty = y - fy;
        tx = tx * tx * (3 - 2 * tx); ty = ty * ty * (3 - 2 * ty);
        float a = Hash(ix, iy, seed), b = Hash(ix + 1, iy, seed), c = Hash(ix, iy + 1, seed), d = Hash(ix + 1, iy + 1, seed);
        return (a + (b - a) * tx) * (1 - ty) + (c + (d - c) * tx) * ty;
    }

    private static float Fbm(float x, float y, uint seed, int octaves)
    {
        float sum = 0, weight = .5f, total = 0;
        for(int i = 0; i < octaves; i++, x = x * 2.03f + 11.7f, y = y * 2.03f + 3.1f, weight *= .5f)
        {
            sum += Value(x, y, seed + (uint)i * 101) * weight;
            total += weight;
        }
        return sum / total;
    }

    private static float Clamp01(float v) => Math.Clamp(v, 0, 1);

    private static float Smooth(float from, float to, float v)
    {
        float t = Clamp01((v - from) / (to - from));
        return t * t * (3 - 2 * t);
    }

    private static Vector3 Rgb(uint c) => new((c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f);

    private struct Rng
    {
        private uint _s;
        public Rng(uint seed) => _s = Mix(seed) | 1;

        public float Next()
        {
            _s ^= _s << 13; _s ^= _s >> 17; _s ^= _s << 5;
            return (_s >> 8) / 16777216f;
        }
    }

    // RGBA that shapes are laid over one after another.
    private sealed class Canvas(int width, int height)
    {
        public readonly byte[] Pixels = new byte[checked(width * height * 4)];

        public void Put(int x, int y, Vector3 c, float a)
        {
            if(a <= 0 || (uint)x >= (uint)width || (uint)y >= (uint)height)
                return;
            int i = (y * width + x) * 4;
            float b = Pixels[i + 3] / 255f * (1 - a), sum = a + b;
            if(sum <= 0)
                return;
            Pixels[i] = Byte((c.X * a + Pixels[i] / 255f * b) / sum);
            Pixels[i + 1] = Byte((c.Y * a + Pixels[i + 1] / 255f * b) / sum);
            Pixels[i + 2] = Byte((c.Z * a + Pixels[i + 2] / 255f * b) / sum);
            Pixels[i + 3] = Byte(sum);
        }

        private (int X0, int Y0, int X1, int Y1) Box(Vector2 c, Vector2 r) =>
            (Math.Max(0, (int)(c.X - r.X - 1)), Math.Max(0, (int)(c.Y - r.Y - 1)), Math.Min(width - 1, (int)(c.X + r.X + 1)), Math.Min(height - 1, (int)(c.Y + r.Y + 1)));

        // The shading of a water drop on glass: a dark rim, strongest at the top, light caught along the bottom and a bright glint.
        public void Drop(in LensDrop d)
        {
            var (x0, y0, x1, y1) = Box(d.Center, d.Radius);
            float soft = Math.Min(d.Radius.X, d.Radius.Y);
            for(int y = y0; y <= y1; y++)
                for(int x = x0; x <= x1; x++)
                {
                    var q = (new Vector2(x + .5f, y + .5f) - d.Center) / d.Radius;
                    float r = q.Length(), cover = Clamp01((1 - r) * soft + .5f);
                    if(cover <= 0)
                        continue;
                    float rim = MathF.Pow(Smooth(.62f, 1, r), 1.4f);
                    float top = Clamp01(.55f - q.Y * .5f);
                    Put(x, y, new Vector3(.04f, .05f, .07f), cover * rim * (.16f + .42f * top));
                    Put(x, y, new Vector3(1), cover * .32f * Smooth(.45f, .9f, r) * Clamp01(q.Y) * (1 - .6f * rim));
                    float glint = (q - new Vector2(-.33f, -.42f)).Length() / .2f, small = (q - new Vector2(.3f, .4f)).Length() / .09f;
                    Put(x, y, new Vector3(1), cover * (.9f * (1 - Smooth(.45f, 1, glint)) + .4f * (1 - Smooth(.4f, 1, small))));
                }
        }

        public void Spot(Vector2 c, float r, Vector3 color, float a, float softness)
        {
            r = Math.Max(r, .5f);
            var (x0, y0, x1, y1) = Box(c, new Vector2(r));
            for(int y = y0; y <= y1; y++)
                for(int x = x0; x <= x1; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), c) / r;
                    float edge = Clamp01((1 - d) * r + .5f);
                    Put(x, y, color, a * edge * (1 - softness * Smooth(0, 1, d)));
                }
        }

        // An out-of-focus disc: even inside, a little brighter at its rim.
        public void Ring(Vector2 c, float r, Vector3 color, float a, float rim)
        {
            var (x0, y0, x1, y1) = Box(c, new Vector2(r));
            for(int y = y0; y <= y1; y++)
                for(int x = x0; x <= x1; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), c) / r;
                    float edge = Clamp01((1 - d) * r * .35f + .5f);
                    Put(x, y, color, a * edge * (1 - rim + rim * Smooth(.6f, .97f, d)));
                }
        }

        // A soft clump of snow with a ragged outline and a bluish shadow at its lower side.
        public void Flake(Vector2 c, float r, uint seed)
        {
            var (x0, y0, x1, y1) = Box(c, new Vector2(r * 1.4f));
            for(int y = y0; y <= y1; y++)
                for(int x = x0; x <= x1; x++)
                {
                    var q = (new Vector2(x + .5f, y + .5f) - c) / r;
                    float angle = MathF.Atan2(q.Y, q.X);
                    float outline = 1 + .28f * (Fbm(MathF.Cos(angle) * 1.6f + 5, MathF.Sin(angle) * 1.6f + 5, seed, 3) - .5f) * 2;
                    float d = q.Length() / outline;
                    float a = .93f * (1 - Smooth(.55f, 1.05f, d));
                    if(a <= 0)
                        continue;
                    float n = Fbm(q.X * 3 + 9, q.Y * 3 + 9, seed + 3, 3);
                    var color = Vector3.Lerp(new Vector3(.98f, .99f, 1), new Vector3(.78f, .84f, .95f), Clamp01(q.Y * .6f + .3f * Smooth(.3f, 1, d)) * (.6f + .4f * n));
                    Put(x, y, color, a * (.85f + .15f * n));
                }
        }

        public void Trail(LensTrail t, Vector3 color, float a)
        {
            for(int k = 1; k < t.Points.Length; k++)
            {
                var p = t.Points[k - 1]; var q = t.Points[k];
                float w = t.Width;
                int x0 = Math.Max(0, (int)(Math.Min(p.X, q.X) - w - 1)), x1 = Math.Min(width - 1, (int)(Math.Max(p.X, q.X) + w + 1));
                int y0 = Math.Max(0, (int)(Math.Min(p.Y, q.Y) - w - 1)), y1 = Math.Min(height - 1, (int)(Math.Max(p.Y, q.Y) + w + 1));
                for(int y = y0; y <= y1; y++)
                    for(int x = x0; x <= x1; x++)
                    {
                        var at = new Vector2(x + .5f, y + .5f);
                        // Only the closest segment draws a pixel, so joints are not drawn twice.
                        float d = Segment(at, p, q);
                        if(k > 1 && Segment(at, t.Points[k - 2], p) < d)
                            continue;
                        float v = Clamp01(w - d + .5f);
                        if(v <= 0)
                            continue;
                        // Brighter edges, like the rim of a wet line.
                        float side = Smooth(.2f, 1, d / Math.Max(w, 1));
                        Put(x, y, color, a * v * (.55f + .45f * side));
                    }
            }
        }

        private static byte Byte(float v) => (byte)Math.Clamp(v * 255 + .5f, 0, 255);
    }
}
