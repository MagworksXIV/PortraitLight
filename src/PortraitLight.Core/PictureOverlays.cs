// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-30: camera overlays and stickers for pictures. Everything here is drawn from code; there are no
// picture files. See docs/OVERLAYS-AND-STICKERS-0.4.0-rc33.md.
using System.Globalization;
using System.Numerics;

namespace PortraitLight.Core;

public enum CameraOverlay { None, Viewfinder, Recording, Live, DateStamp, Rangefinder, Cinema, Magazine, Grid }

/// <param name="Text">The usual first line of text, for overlays that show one.</param>
/// <param name="Line">The usual second line, for overlays that show one.</param>
public sealed record OverlayKind(CameraOverlay Overlay, string Name, string Description, uint Color, string? Text = null, string? Line = null);

public enum StickerShape { Heart, Hearts, Star, Sparkles, Blossom, Bubble, Picture }

public sealed record StickerKind(StickerShape Shape, string Name, string Description, uint Color);

/// <summary>One sticker on the picture. X and Y are its middle as a share of the picture's width and height, Size a share
/// of the picture's shorter side, Turn degrees clockwise. Stickers never change: a new one replaces the old.</summary>
public sealed record Sticker(StickerShape Shape)
{
    public const float MinSize = .03f, MaxSize = 1.2f;
    public const int MaxText = 24;
    public float X { get; init => field = Math.Clamp(float.IsFinite(value) ? value : .5f, 0, 1); } = .5f;
    public float Y { get; init => field = Math.Clamp(float.IsFinite(value) ? value : .5f, 0, 1); } = .5f;
    public float Size { get; init => field = Math.Clamp(float.IsFinite(value) ? value : .2f, MinSize, MaxSize); } = .2f;
    public float Turn { get; init => field = Math.Clamp(float.IsFinite(value) ? value : 0, -180, 180); }
    public float Opacity { get; init => field = Math.Clamp(float.IsFinite(value) ? value : 1, .05f, 1); } = 1;
    public uint Color { get; init => field = value & 0xFFFFFF; } = 0xFF5C8A;
    public string Text { get; init => field = PictureOverlays.Clean(value, MaxText); } = "";
    /// <summary>The user's own picture, for <see cref="StickerShape.Picture"/>.</summary>
    public string? File { get; init; }
    /// <summary>Lies over the border instead of under it.</summary>
    public bool OverBorder { get; init; }
}

/// <summary>A picture for a sticker, as straight-alpha RGBA.</summary>
public sealed record StickerImage(int Width, int Height, byte[] Pixels)
{
    public const int MaxSide = 1024;

    /// <summary>Copies a decoded picture, made smaller by averaging if a side is longer than <see cref="MaxSide"/>.</summary>
    public static StickerImage From(ReadOnlySpan<byte> rgba, int width, int height, int pitch)
    {
        if(width < 1 || height < 1 || width > 16384 || height > 16384 || pitch < width * 4 || rgba.Length < (long)pitch * (height - 1) + width * 4)
            throw new ArgumentException("The sticker picture has no usable size.");
        int step = (Math.Max(width, height) + MaxSide - 1) / MaxSide;
        int w = Math.Max(1, width / step), h = Math.Max(1, height / step);
        var pixels = new byte[w * h * 4];
        for(int y = 0; y < h; y++)
            for(int x = 0; x < w; x++)
            {
                // Averaged with alpha, so the color of see-through pixels does not bleed into the edge.
                float r = 0, g = 0, b = 0, a = 0;
                for(int sy = 0; sy < step; sy++)
                    for(int sx = 0; sx < step; sx++)
                    {
                        int i = (y * step + sy) * pitch + (x * step + sx) * 4;
                        float al = rgba[i + 3];
                        r += rgba[i] * al; g += rgba[i + 1] * al; b += rgba[i + 2] * al; a += al;
                    }
                int o = (y * w + x) * 4;
                if(a > 0)
                {
                    pixels[o] = (byte)(r / a + .5f); pixels[o + 1] = (byte)(g / a + .5f); pixels[o + 2] = (byte)(b / a + .5f);
                }
                pixels[o + 3] = (byte)(a / (step * step) + .5f);
            }
        return new(w, h, pixels);
    }
}

public static class PictureOverlays
{
    public const int MaxStickers = 8, MaxText = 24;

    public static readonly OverlayKind[] Kinds =
    [
        new(CameraOverlay.None, "No camera overlay", "", 0xFFFFFF),
        new(CameraOverlay.Viewfinder, "Camera viewfinder", "Corner marks, a green focus box where a face usually is, and the camera's settings along the bottom.", 0xFFFFFF),
        new(CameraOverlay.Recording, "Recording", "A red REC light, the time and the battery, like a video camera.", 0xFFFFFF, "CLIP 01"),
        new(CameraOverlay.Live, "Live stream", "A red LIVE badge, a viewer count and a caption of your own.", 0xFFFFFF, "LIVE FROM GPOSE"),
        new(CameraOverlay.DateStamp, "Date stamp", "The date in glowing orange numbers in the corner, like an old film camera.", 0xFF9A3C),
        new(CameraOverlay.Rangefinder, "Rangefinder", "Bright frame lines and a focus patch in the middle, like looking through an old rangefinder.", 0xFFF2D8),
        new(CameraOverlay.Cinema, "Cinema camera", "Guides for a 2.39:1 cut and the safe areas, with the camera's settings in the corners.", 0xFFFFFF, "A001C007"),
        new(CameraOverlay.Magazine, "Magazine cover", "A big title across the top, a line under it, the month and a barcode.", 0xFFFFFF, "PORTRAIT", "THE NEW YEAR ISSUE"),
        new(CameraOverlay.Grid, "Thirds grid", "Lines that split the picture in thirds, for placing eyes and horizons. It is saved too.", 0xFFFFFF),
    ];

    public static readonly StickerKind[] Stickers =
    [
        new(StickerShape.Heart, "Heart", "A heart with a white edge, like a sticker.", 0xFF4F7D),
        new(StickerShape.Hearts, "Hearts", "Three hearts of different sizes.", 0xFF6FA0),
        new(StickerShape.Star, "Star", "A five-pointed star with a white edge.", 0xFFD34F),
        new(StickerShape.Sparkles, "Sparkles", "A big twinkle and two small ones.", 0xFFF4C2),
        new(StickerShape.Blossom, "Blossom", "A cherry blossom with notched petals.", 0xFFB7D0),
        new(StickerShape.Bubble, "Speech bubble", "A rounded bubble with your own words in it.", 0xFFFFFF),
        new(StickerShape.Picture, "Your own picture…", "Any PNG, JPG or WebP picture; see-through parts stay see-through.", 0xFFFFFF),
    ];

    public static int IndexOf(CameraOverlay overlay) => Math.Max(0, Array.FindIndex(Kinds, x => x.Overlay == overlay));
    public static int IndexOf(StickerShape shape) => Math.Max(0, Array.FindIndex(Stickers, x => x.Shape == shape));
    public static bool ShowsText(CameraOverlay o) => o is CameraOverlay.Recording or CameraOverlay.Live or CameraOverlay.Cinema or CameraOverlay.Magazine;
    public static bool ShowsLine(CameraOverlay o) => o == CameraOverlay.Magazine;
    /// <summary>Whether the overlay shows the time (to the minute) or the date, so a preview has to be drawn again as it changes.</summary>
    public static bool ShowsTime(CameraOverlay o) => o is CameraOverlay.Recording or CameraOverlay.Live or CameraOverlay.DateStamp or CameraOverlay.Magazine;

    /// <summary>Text the font can draw: capitals, digits, spaces and a few marks, at most <paramref name="most"/> long.</summary>
    public static string Clean(string? text, int most)
    {
        if(string.IsNullOrEmpty(text))
            return "";
        var keep = new System.Text.StringBuilder(Math.Min(text.Length, most));
        foreach(char raw in text)
        {
            char c = char.ToUpperInvariant(raw);
            if(c == ' ' || Glyphs.ContainsKey(c))
                keep.Append(c);
            if(keep.Length == most)
                break;
        }
        return keep.ToString();
    }

    /// <summary>Draws the camera overlay onto straight-alpha RGBA of the picture's size.</summary>
    public static void DrawOverlay(byte[] rgba, int width, int height, BorderSettings s, DateTime when)
    {
        if(s.Overlay == CameraOverlay.None)
            return;
        var c = new Canvas(rgba, width, height);
        float u = Math.Min(width, height), m = .055f * u, small = .022f * u, mid = .03f * u;
        var ink = Rgb(s.OverlayColor);
        var red = new Vector3(.93f, .13f, .12f);
        var green = new Vector3(.24f, 1f, .43f);
        float line = Math.Max(1, .0032f * u);
        Vector2 tl = new(m, m), tr = new(width - m, m), bl = new(m, height - m), br = new(width - m, height - m);
        string time = when.ToString("HH:mm:ss", CultureInfo.InvariantCulture);

        switch(s.Overlay)
        {
            case CameraOverlay.Viewfinder:
            {
                Corners(c, tl, br, .07f * u, line, ink, .9f);
                var f = new Vector2(width * .5f, height * .38f);
                float box = .09f * u;
                Corners(c, f - new Vector2(box), f + new Vector2(box), .035f * u, line, green, 1);
                c.Text("AF-C", tl + new Vector2(.03f * u, .035f * u), small, ink, .95f);
                Battery(c, tr + new Vector2(-.03f * u - .05f * u, .035f * u), .05f * u, small, ink);
                c.Text("1/250   F2.8   ISO 200   +0.3", new(width * .5f, br.Y - .035f * u - small), small, ink, .95f, .5f);
                c.Text("[999]", new(br.X - .03f * u, br.Y - .035f * u - small), small, ink, .95f, 1);
                break;
            }
            case CameraOverlay.Recording:
            {
                Corners(c, tl, br, .06f * u, line, ink, .85f);
                var dot = tl + new Vector2(.045f * u, .035f * u + small * .5f);
                c.Disc(dot, small * .55f, red, 1);
                c.Text("REC", dot + new Vector2(small * 1.1f, -small * .5f), small, ink, .95f);
                c.Text(time, new(tr.X - .03f * u, tr.Y + .035f * u), small, ink, .95f, 1);
                Battery(c, new(tr.X - .03f * u - .05f * u, tr.Y + .035f * u + small * 1.8f), .05f * u, small, ink);
                Cross(c, new(width * .5f, height * .5f), .025f * u, line, ink, .7f);
                c.Text("4K UHD  24P", new(bl.X + .03f * u, bl.Y - .035f * u - small), small, ink, .9f);
                c.Text(s.OverlayText, new(br.X - .03f * u, br.Y - .035f * u - small), small, ink, .9f, 1);
                break;
            }
            case CameraOverlay.Live:
            {
                float h = mid * 1.7f, pad = mid * .45f;
                var at = tl + new Vector2(0, 0);
                float live = c.Measure("LIVE", mid);
                c.Box(at, at + new Vector2(live + pad * 2, h), h * .22f, red, 1);
                c.Text("LIVE", at + new Vector2(pad, (h - mid) / 2), mid, Vector3.One, 1, shadow: false);
                // A viewer count beside it, on a dark see-through pill with an eye.
                var at2 = at + new Vector2(live + pad * 2 + mid * .4f, 0);
                float count = c.Measure("2.4K", mid);
                c.Box(at2, at2 + new Vector2(count + pad * 2 + mid * 1.6f, h), h * .22f, Vector3.Zero, .45f);
                var eye = at2 + new Vector2(pad + mid * .6f, h / 2);
                c.Ellipse(eye, new(mid * .62f, mid * .36f), Math.Max(1, mid * .09f), ink, .95f);
                c.Disc(eye, mid * .17f, ink, .95f);
                c.Text("2.4K", at2 + new Vector2(pad + mid * 1.45f, (h - mid) / 2), mid, ink, .95f, shadow: false);
                // The caption and how long it has been live.
                if(s.OverlayText.Length > 0)
                {
                    float wide = c.Measure(s.OverlayText, mid);
                    var cap = new Vector2(bl.X, bl.Y - h);
                    c.Box(cap, cap + new Vector2(wide + pad * 2, h), h * .22f, Vector3.Zero, .45f);
                    c.Text(s.OverlayText, cap + new Vector2(pad, (h - mid) / 2), mid, ink, .95f, shadow: false);
                }
                string clock = when.ToString("HH:mm", CultureInfo.InvariantCulture);
                float cw = c.Measure(clock, mid);
                var tp = new Vector2(tr.X - cw - pad * 2, tr.Y);
                c.Box(tp, tp + new Vector2(cw + pad * 2, h), h * .22f, Vector3.Zero, .45f);
                c.Text(clock, tp + new Vector2(pad, (h - mid) / 2), mid, ink, .95f, shadow: false);
                break;
            }
            case CameraOverlay.DateStamp:
            {
                string date = when.ToString("yy MM dd", CultureInfo.InvariantCulture);
                float digit = .045f * u;
                c.Segments("'" + date, new(br.X, br.Y - digit * 1.7f), digit, ink);
                break;
            }
            case CameraOverlay.Rangefinder:
            {
                var a = new Vector2(width * .1f, height * .1f);
                var b = new Vector2(width * .9f, height * .9f);
                c.Strokes([(a, new(b.X, a.Y)), (new(b.X, a.Y), b), (b, new(a.X, b.Y)), (new(a.X, b.Y), a)], line * .6f, 1, ink, .8f);
                Corners(c, a, b, .05f * u, line * 1.2f, ink, .95f);
                var a2 = new Vector2(width * .5f - (width * .4f) * .62f, height * .5f - (height * .4f) * .62f);
                var b2 = new Vector2(width - a2.X, height - a2.Y);
                Corners(c, a2, b2, .035f * u, line * .8f, ink, .55f);
                var center = new Vector2(width * .5f, height * .5f);
                var patch = new Vector2(.055f * u, .038f * u);
                c.Box(center - patch, center + patch, .006f * u, new(1f, .86f, .55f), .22f);
                c.Frame(center - patch, center + patch, .006f * u, line * .7f, ink, .8f);
                c.Text("50", new(a.X + .02f * u, b.Y - .02f * u - small), small, ink, .7f);
                break;
            }
            case CameraOverlay.Cinema:
            {
                // Where a 2.39:1 cut would be, if the picture is taller than that.
                float cut = width / 2.39f;
                if(cut < height * .97f)
                {
                    float y0 = (height - cut) / 2, y1 = height - y0;
                    c.Strokes([(new(0, y0), new(width, y0)), (new(0, y1), new(width, y1))], line * .55f, 1, ink, .6f);
                    c.Text("2.39:1", new(width - m, y0 + .012f * u), small * .85f, ink, .75f, 1);
                }
                foreach(float share in new[] { .93f, .9f })
                {
                    var a = new Vector2(width * (1 - share) / 2, height * (1 - share) / 2);
                    Dashed(c, a, new(width - a.X, height - a.Y), .012f * u, line * .45f, ink, share == .93f ? .45f : .3f);
                }
                Cross(c, new(width * .5f, height * .5f), .02f * u, line * .7f, ink, .75f);
                c.Text(s.OverlayText, tl + new Vector2(.02f * u, .02f * u), small, ink, .9f);
                c.Text("24.00 FPS  180", tr + new Vector2(-.02f * u, .02f * u), small, ink, .9f, 1);
                c.Text("ISO 800  5600K", bl + new Vector2(.02f * u, -.02f * u - small), small, ink, .9f);
                c.Text("T2.8  50MM", br + new Vector2(-.02f * u, -.02f * u - small), small, ink, .9f, 1);
                break;
            }
            case CameraOverlay.Magazine:
            {
                // The title fills the width, but no more than a fifth of the height.
                if(s.OverlayText.Length > 0)
                {
                    float want = width * .9f / Math.Max(1, c.Measure(s.OverlayText, 1, .16f));
                    float cap = Math.Min(want, height * .16f);
                    c.Text(s.OverlayText, new(width * .5f, height * .045f), cap, ink, 1, .5f, weight: .16f);
                    float under = height * .045f + cap * 1.2f;
                    c.Strokes([(new(width * .05f, under), new(width * .95f, under))], line * .6f, 1, ink, .9f);
                    c.Text(s.OverlayLine, new(width * .05f, under + small * .6f), small * 1.1f, ink, .95f);
                    c.Text(when.ToString("MMMM yyyy", CultureInfo.InvariantCulture).ToUpperInvariant(), new(width * .95f, under + small * .6f), small * 1.1f, ink, .95f, 1);
                }
                else
                    c.Text(s.OverlayLine, new(width * .05f, height * .05f), small * 1.1f, ink, .95f);
                Barcode(c, new(width - m - .16f * u, height - m - .11f * u), new(.16f * u, .11f * u), s.OverlayText + s.OverlayLine, small * .6f);
                break;
            }
            case CameraOverlay.Grid:
            {
                var lines = new List<(Vector2, Vector2)>();
                for(int i = 1; i < 3; i++)
                {
                    lines.Add((new(width * i / 3f, 0), new(width * i / 3f, height)));
                    lines.Add((new(0, height * i / 3f), new(width, height * i / 3f)));
                }
                c.Strokes([.. lines], Math.Max(.6f, line * .4f), 1, ink, .45f);
                Cross(c, new(width * .5f, height * .5f), .015f * u, line * .5f, ink, .5f);
                break;
            }
        }
    }

    /// <summary>Draws the stickers that lie under the border, or the ones over it, onto straight-alpha RGBA of the picture's size.</summary>
    /// <param name="images">The user's own pictures by file, or null where one could not be read (it is left out).</param>
    public static void DrawStickers(byte[] rgba, int width, int height, BorderSettings s, bool overBorder, Func<string, StickerImage?>? images = null)
    {
        var c = new Canvas(rgba, width, height);
        float u = Math.Min(width, height);
        foreach(var k in s.Stickers)
        {
            if(k.OverBorder != overBorder)
                continue;
            var at = new Vector2(k.X * width, k.Y * height);
            float size = k.Size * u, turn = k.Turn * MathF.PI / 180;
            var color = Rgb(k.Color);
            switch(k.Shape)
            {
                case StickerShape.Heart:
                    Edged(c, at, size, turn, k.Opacity, color, Heart);
                    c.Shape(at + Rotate(new(-.2f, -.22f), turn) * size, new(size * .1f, size * .065f), turn - .6f, Vector3.One, .45f * k.Opacity, Ellipse);
                    break;
                case StickerShape.Hearts:
                    foreach(var (dx, dy, sc, tw) in new[] { (-.2f, .1f, .62f, -.25f), (.26f, -.16f, .45f, .3f), (.18f, .3f, .3f, .15f) })
                        Edged(c, at + Rotate(new(dx, dy), turn) * size, size * sc, turn + tw, k.Opacity, color, Heart);
                    break;
                case StickerShape.Star:
                    Edged(c, at, size, turn, k.Opacity, color, Star);
                    break;
                case StickerShape.Sparkles:
                    foreach(var (dx, dy, sc) in new[] { (0f, 0f, .5f), (.34f, -.3f, .2f), (-.3f, .28f, .16f) })
                    {
                        var p = at + Rotate(new(dx, dy), turn) * size;
                        c.Shape(p, new(size * sc * 1.25f), turn, color, .3f * k.Opacity, Twinkle);
                        c.Shape(p, new(size * sc), turn, color, k.Opacity, Twinkle);
                        c.Shape(p, new(size * sc * .4f), turn, Vector3.One, .8f * k.Opacity, Twinkle);
                    }
                    break;
                case StickerShape.Blossom:
                    Edged(c, at, size, turn, k.Opacity, color, Blossom);
                    c.Shape(at, new(size * .11f), turn, new(1f, .86f, .42f), k.Opacity, Disc);
                    break;
                case StickerShape.Bubble:
                {
                    // Wider for longer words.
                    string text = k.Text.Length > 0 ? k.Text : "HELLO!";
                    float letter = size * .2f, wide = Math.Max(size * .9f, c.Measure(text, letter) + letter * 1.6f) / 2, high = letter * 1.4f;
                    var half = new Vector2(wide, high);
                    var dark = new Vector3(.12f, .12f, .14f);
                    c.Shape(at, half + new Vector2(size * .025f), turn, dark, k.Opacity, (p, r) => Bubble(p, r, size * .025f));
                    c.Shape(at, half, turn, color, k.Opacity, (p, r) => Bubble(p, r, 0));
                    if(turn == 0)
                        c.Text(text, at - new Vector2(0, letter / 2), letter, dark, k.Opacity, .5f, shadow: false);
                    else
                        c.Text(text, at - new Vector2(0, letter / 2), letter, dark, k.Opacity, .5f, shadow: false, turn: turn, around: at);
                    break;
                }
                case StickerShape.Picture:
                    if(k.File is { } file && images?.Invoke(file) is { } image)
                        c.Image(image, at, size, turn, k.Opacity);
                    break;
            }
        }
    }

    // ---- Shapes, in coordinates where the shape fills -1 to 1 (y down). ----

    private static bool Heart(Vector2 p, Vector2 r)
    {
        float x = p.X * 1.25f, y = -p.Y * 1.25f + .25f, a = x * x + y * y - 1;
        return a * a * a - x * x * y * y * y <= 0;
    }

    // Ten corners, the points and the inner corners in turn, from the top.
    private static readonly Vector2[] StarCorners = [.. Enumerable.Range(0, 10).Select(i =>
    {
        float a = i * MathF.PI / 5, r = i % 2 == 0 ? 1 : .45f;
        return new Vector2(MathF.Sin(a) * r, -MathF.Cos(a) * r + .08f);
    })];

    private static bool Star(Vector2 p, Vector2 r)
    {
        bool inside = false;
        for(int i = 0, j = StarCorners.Length - 1; i < StarCorners.Length; j = i++)
        {
            var a = StarCorners[i]; var b = StarCorners[j];
            if((a.Y > p.Y) != (b.Y > p.Y) && p.X < (b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y) + a.X)
                inside = !inside;
        }
        return inside;
    }

    private static bool Twinkle(Vector2 p, Vector2 r) => MathF.Sqrt(MathF.Abs(p.X)) + MathF.Sqrt(MathF.Abs(p.Y)) <= 1;
    private static bool Disc(Vector2 p, Vector2 r) => p.LengthSquared() <= 1;
    private static bool Ellipse(Vector2 p, Vector2 r) => p.LengthSquared() <= 1;

    private static bool Blossom(Vector2 p, Vector2 r)
    {
        for(int i = 0; i < 5; i++)
        {
            float a = i * MathF.Tau / 5;
            // Into the petal's own frame: along it from the middle, and across it.
            float along = p.X * MathF.Sin(a) - p.Y * MathF.Cos(a), across = p.X * MathF.Cos(a) + p.Y * MathF.Sin(a);
            float dx = (along - .5f) / .5f, dy = across / .36f;
            // A small notch at the tip, as cherry blossoms have.
            bool notch = (along - 1.02f) * (along - 1.02f) + across * across * 1.6f < .028f;
            if(dx * dx + dy * dy <= 1 && !notch)
                return true;
        }
        return false;
    }

    // A rounded box with a tail at the bottom left. r is its half size in pixels; grow makes it larger all round.
    private static bool Bubble(Vector2 p, Vector2 r, float grow)
    {
        var q = p * r;
        float round = MathF.Min(r.X, r.Y) * .6f;
        var d = Vector2.Abs(q) - (r - new Vector2(round));
        bool box = (Vector2.Max(d, Vector2.Zero).Length() + MathF.Min(MathF.Max(d.X, d.Y), 0)) <= round;
        // The tail: a triangle under the box, a little left of the middle.
        float tx = q.X + r.X * .35f, ty = q.Y - (r.Y - grow * 2);
        float tail = r.Y * .8f + grow * 2.4f;
        bool point = ty >= 0 && ty <= tail && tx >= -grow * 1.4f - ty * .35f && tx <= r.X * .32f + grow * 1.4f - ty * .7f;
        return box || point;
    }

    // A shape with a white edge around it, like a cut-out sticker, and a faint shadow under it.
    private static void Edged(Canvas c, Vector2 at, float size, float turn, float opacity, Vector3 color, Func<Vector2, Vector2, bool> inside)
    {
        var half = new Vector2(size / 2);
        c.Shape(at + new Vector2(size * .02f, size * .035f), half * 1.12f, turn, Vector3.Zero, .22f * opacity, inside);
        c.Shape(at, half * 1.12f, turn, Vector3.One, opacity, inside);
        c.Shape(at, half, turn, color, opacity, inside);
    }

    // ---- Overlay parts ----

    private static void Corners(Canvas c, Vector2 a, Vector2 b, float length, float width, Vector3 color, float alpha) =>
        c.Strokes([
            (a, a + new Vector2(length, 0)), (a, a + new Vector2(0, length)),
            (new(b.X, a.Y), new(b.X - length, a.Y)), (new(b.X, a.Y), new(b.X, a.Y + length)),
            (new(a.X, b.Y), new(a.X + length, b.Y)), (new(a.X, b.Y), new(a.X, b.Y - length)),
            (b, b - new Vector2(length, 0)), (b, b - new Vector2(0, length))], width / 2, 1, color, alpha, shadow: true);

    private static void Cross(Canvas c, Vector2 at, float size, float width, Vector3 color, float alpha) =>
        c.Strokes([(at - new Vector2(size, 0), at + new Vector2(size, 0)), (at - new Vector2(0, size), at + new Vector2(0, size))], width / 2, 1, color, alpha, shadow: true);

    private static void Dashed(Canvas c, Vector2 a, Vector2 b, float dash, float width, Vector3 color, float alpha)
    {
        var lines = new List<(Vector2, Vector2)>();
        void Side(Vector2 from, Vector2 to)
        {
            float length = Vector2.Distance(from, to);
            int count = Math.Max(1, (int)(length / (dash * 2)));
            for(int i = 0; i < count; i++)
                lines.Add((Vector2.Lerp(from, to, i / (float)count), Vector2.Lerp(from, to, (i + .5f) / count)));
        }
        Side(a, new(b.X, a.Y)); Side(new(b.X, a.Y), b); Side(b, new(a.X, b.Y)); Side(new(a.X, b.Y), a);
        c.Strokes([.. lines], width / 2, 1, color, alpha);
    }

    private static void Battery(Canvas c, Vector2 at, float wide, float high, Vector3 color)
    {
        float line = Math.Max(1, high * .1f);
        var b = at + new Vector2(wide, high * .9f);
        c.Frame(at, b, high * .12f, line, color, .95f);
        c.Box(new(b.X + line * .5f, at.Y + high * .27f), new(b.X + line * 2.2f, at.Y + high * .63f), line * .4f, color, .95f);
        float gap = line * 1.3f, bar = (wide - gap * 5) / 3;
        for(int i = 0; i < 3; i++)
            c.Box(at + new Vector2(gap * (i + 1.5f) + bar * i, gap * 1.5f), at + new Vector2(gap * (i + 1.5f) + bar * (i + 1), high * .9f - gap * 1.5f), 0, color, .95f);
    }

    private static void Barcode(Canvas c, Vector2 at, Vector2 size, string seed, float digits)
    {
        c.Box(at, at + size, 0, Vector3.One, 1);
        uint h = 2166136261;
        foreach(char ch in seed)
            h = (h ^ ch) * 16777619;
        var dark = new Vector3(.05f);
        float x = at.X + size.X * .08f, end = at.X + size.X * .92f, unit = size.X / 95;
        float bottom = at.Y + size.Y * .72f;
        bool bar = true;
        while(x < end)
        {
            h = h * 1664525 + 1013904223;
            float wide = unit * (1 + (h >> 29) % 3);
            if(bar)
                c.Box(new(x, at.Y + size.Y * .1f), new(MathF.Min(x + wide, end), bottom), 0, dark, 1);
            x += wide;
            bar = !bar;
        }
        string number = (h % 1_000_000_000u).ToString("D9", CultureInfo.InvariantCulture);
        c.Text(number, new(at.X + size.X / 2, bottom + (at.Y + size.Y - bottom - digits) / 2), digits, dark, 1, .5f, shadow: false);
    }

    private static Vector2 Rotate(Vector2 p, float turn) => new(p.X * MathF.Cos(turn) - p.Y * MathF.Sin(turn), p.X * MathF.Sin(turn) + p.Y * MathF.Cos(turn));
    private static Vector3 Rgb(uint c) => new(((c >> 16) & 255) / 255f, ((c >> 8) & 255) / 255f, (c & 255) / 255f);

    // ---- A stroke font on a grid 4 wide and 6 high, y down. Each stroke is a line through its points. ----

    private static readonly Dictionary<char, Vector2[][]> Glyphs = Font(new()
    {
        ['A'] = "0,6 2,0 4,6|0.7,4 3.3,4", ['B'] = "0,0 0,6 3,6 4,5 4,4 3,3 0,3|0,0 3,0 3.8,0.8 3.8,2.2 3,3",
        ['C'] = "4,1 3,0 1,0 0,1 0,5 1,6 3,6 4,5", ['D'] = "0,0 0,6 2.4,6 4,4.4 4,1.6 2.4,0 0,0",
        ['E'] = "4,0 0,0 0,6 4,6|0,3 3,3", ['F'] = "4,0 0,0 0,6|0,3 3,3",
        ['G'] = "4,1 3,0 1,0 0,1 0,5 1,6 3,6 4,5 4,3.5 2.4,3.5", ['H'] = "0,0 0,6|4,0 4,6|0,3 4,3",
        ['I'] = "0.6,0 0.6,6", ['J'] = "1,0 4,0|3,0 3,5 2,6 1,6 0,5",
        ['K'] = "0,0 0,6|4,0 0,3.6|1.4,2.6 4,6", ['L'] = "0,0 0,6 4,6",
        ['M'] = "0,6 0,0 2,3.6 4,0 4,6", ['N'] = "0,6 0,0 4,6 4,0",
        ['O'] = "1,0 3,0 4,1 4,5 3,6 1,6 0,5 0,1 1,0", ['P'] = "0,6 0,0 3,0 4,1 4,2 3,3 0,3",
        ['Q'] = "1,0 3,0 4,1 4,5 3,6 1,6 0,5 0,1 1,0|2.5,4.5 4,6", ['R'] = "0,6 0,0 3,0 4,1 4,2 3,3 0,3|2,3 4,6",
        ['S'] = "4,1 3,0 1,0 0,1 0,2 1,3 3,3 4,4 4,5 3,6 1,6 0,5", ['T'] = "0,0 4,0|2,0 2,6",
        ['U'] = "0,0 0,5 1,6 3,6 4,5 4,0", ['V'] = "0,0 2,6 4,0", ['W'] = "0,0 1,6 2,2.4 3,6 4,0",
        ['X'] = "0,0 4,6|4,0 0,6", ['Y'] = "0,0 2,3 4,0|2,3 2,6", ['Z'] = "0,0 4,0 0,6 4,6",
        ['0'] = "1,0 3,0 4,1 4,5 3,6 1,6 0,5 0,1 1,0", ['1'] = "1,1 2,0 2,6|1,6 3,6",
        ['2'] = "0,1 1,0 3,0 4,1 4,2 0,6 4,6", ['3'] = "0,1 1,0 3,0 4,1 4,2 3,3 1.6,3|3,3 4,4 4,5 3,6 1,6 0,5",
        ['4'] = "3,6 3,0 0,4 4,4", ['5'] = "4,0 0,0 0,3 3,3 4,4 4,5 3,6 1,6 0,5",
        ['6'] = "3.4,0 2,0 0,2 0,5 1,6 3,6 4,5 4,4 3,3 1,3 0,4", ['7'] = "0,0 4,0 1.5,6",
        ['8'] = "1,3 0,2 0,1 1,0 3,0 4,1 4,2 3,3 1,3 0,4 0,5 1,6 3,6 4,5 4,4 3,3",
        ['9'] = "0.6,6 2,6 4,4 4,1 3,0 1,0 0,1 0,2 1,3 3,3 4,2",
        ['.'] = "0.6,5.9 0.6,6", [','] = "0.6,5.6 0.1,7", [':'] = "0.6,1.9 0.6,2|0.6,4.9 0.6,5", ['\''] = "0.6,0 0.6,1.5",
        ['"'] = "1.3,0 1.3,1.5|2.7,0 2.7,1.5", ['-'] = "0.8,3.2 3.2,3.2", ['/'] = "4,0 0,6",
        ['!'] = "0.6,0 0.6,4|0.6,5.9 0.6,6", ['?'] = "0,1 1,0 3,0 4,1 4,2 2,3.2 2,4|2,5.9 2,6",
        ['&'] = "4,6 1,2 1,1 2,0 3,1 3,2 0,4 0,5 1,6 2,6 4,4", ['+'] = "2,1.5 2,4.5|0.5,3 3.5,3",
        ['%'] = "4,0 0,6|0.6,0.4 1.2,0.4 1.2,1.4 0.6,1.4 0.6,0.4|2.8,4.6 3.4,4.6 3.4,5.6 2.8,5.6 2.8,4.6",
        ['#'] = "1.3,0.5 0.8,5.5|3.2,0.5 2.7,5.5|0,2 4,2|0,4 4,4", ['('] = "2.5,0 1.2,1.5 1.2,4.5 2.5,6",
        [')'] = "1.5,0 2.8,1.5 2.8,4.5 1.5,6", ['['] = "2.6,0 1.4,0 1.4,6 2.6,6", [']'] = "1.4,0 2.6,0 2.6,6 1.4,6",
        ['@'] = "3,4 3,2 1.5,2 1,3 1.5,4 3,4 4,3.4 4,1 3,0 1,0 0,1 0,5 1,6 3.4,6",
    });

    private static Dictionary<char, Vector2[][]> Font(Dictionary<char, string> source) => source.ToDictionary(x => x.Key, x => x.Value.Split('|')
        .Select(stroke => stroke.Split(' ').Select(p => p.Split(',')).Select(p => new Vector2(float.Parse(p[0], CultureInfo.InvariantCulture), float.Parse(p[1], CultureInfo.InvariantCulture))).ToArray()).ToArray());

    // Seven-segment digits as on a film camera's date back: a, b, c, d, e, f, g.
    private static readonly Dictionary<char, int> SevenSegments = new()
    {
        ['0'] = 0b1111110, ['1'] = 0b0110000, ['2'] = 0b1101101, ['3'] = 0b1111001, ['4'] = 0b0110011,
        ['5'] = 0b1011011, ['6'] = 0b1011111, ['7'] = 0b1110000, ['8'] = 0b1111111, ['9'] = 0b1111011,
    };

    private sealed class Canvas(byte[] rgba, int width, int height)
    {
        public const float Advance = 5.2f, Narrow = 2.4f, Space = 3.4f;
        // Letters one line wide take less room, so a title does not gap around them.
        private static float Width(char ch) => ch == ' ' ? Space : ch is 'I' or '.' or ',' or ':' or '\'' or '!' ? Narrow : Advance;

        private void Put(int x, int y, Vector3 c, float a)
        {
            if(a <= 0)
                return;
            a = MathF.Min(a, 1);
            int i = (y * width + x) * 4;
            float under = rgba[i + 3] / 255f, out_ = a + under * (1 - a);
            for(int k = 0; k < 3; k++)
                rgba[i + k] = (byte)Math.Clamp((c[k] * 255 * a + rgba[i + k] * under * (1 - a)) / out_ + .5f, 0, 255);
            rgba[i + 3] = (byte)Math.Clamp(out_ * 255 + .5f, 0, 255);
        }

        private (int X0, int Y0, int X1, int Y1) Bounds(Vector2 min, Vector2 max) =>
            (Math.Max(0, (int)MathF.Floor(min.X)), Math.Max(0, (int)MathF.Floor(min.Y)), Math.Min(width - 1, (int)MathF.Ceiling(max.X)), Math.Min(height - 1, (int)MathF.Ceiling(max.Y)));

        public void Disc(Vector2 at, float r, Vector3 c, float alpha)
        {
            var (x0, y0, x1, y1) = Bounds(at - new Vector2(r + 1), at + new Vector2(r + 1));
            for(int y = y0; y <= y1; y++)
                for(int x = x0; x <= x1; x++)
                    Put(x, y, c, alpha * Math.Clamp(r - Vector2.Distance(new(x + .5f, y + .5f), at) + .5f, 0, 1));
        }

        public void Ellipse(Vector2 at, Vector2 r, float width, Vector3 c, float alpha)
        {
            var (x0, y0, x1, y1) = Bounds(at - r - new Vector2(width + 1), at + r + new Vector2(width + 1));
            for(int y = y0; y <= y1; y++)
                for(int x = x0; x <= x1; x++)
                {
                    var q = (new Vector2(x + .5f, y + .5f) - at) / r;
                    float len = q.Length();
                    // Distance to the ellipse, near enough for a thin line.
                    float d = MathF.Abs(len - 1) * MathF.Min(r.X, r.Y);
                    Put(x, y, c, alpha * Math.Clamp(width / 2 - d + .5f, 0, 1));
                }
        }

        private static float RoundBox(Vector2 p, Vector2 center, Vector2 half, float round)
        {
            var d = Vector2.Abs(p - center) - (half - new Vector2(round));
            return Vector2.Max(d, Vector2.Zero).Length() + MathF.Min(MathF.Max(d.X, d.Y), 0) - round;
        }

        public void Box(Vector2 a, Vector2 b, float round, Vector3 c, float alpha)
        {
            var center = (a + b) / 2;
            var half = (b - a) / 2;
            round = MathF.Min(round, MathF.Min(half.X, half.Y));
            var (x0, y0, x1, y1) = Bounds(a - Vector2.One, b + Vector2.One);
            for(int y = y0; y <= y1; y++)
                for(int x = x0; x <= x1; x++)
                    Put(x, y, c, alpha * Math.Clamp(.5f - RoundBox(new(x + .5f, y + .5f), center, half, round), 0, 1));
        }

        public void Frame(Vector2 a, Vector2 b, float round, float line, Vector3 c, float alpha)
        {
            var center = (a + b) / 2;
            var half = (b - a) / 2;
            round = MathF.Min(round, MathF.Min(half.X, half.Y));
            var (x0, y0, x1, y1) = Bounds(a - new Vector2(line + 1), b + new Vector2(line + 1));
            for(int y = y0; y <= y1; y++)
                for(int x = x0; x <= x1; x++)
                    Put(x, y, c, alpha * Math.Clamp(line / 2 - MathF.Abs(RoundBox(new(x + .5f, y + .5f), center, half, round)) + .5f, 0, 1));
        }

        /// <summary>Lines with round ends, all in one go, so where they cross is no darker. A soft edge of
        /// <paramref name="feather"/> pixels; with a shadow, a faint dark copy lies under them for light backgrounds.</summary>
        public void Strokes((Vector2 A, Vector2 B)[] lines, float r, float feather, Vector3 c, float alpha, bool shadow = false)
        {
            if(lines.Length == 0)
                return;
            if(shadow)
            {
                var off = new Vector2(MathF.Max(1, r * .8f));
                Strokes([.. lines.Select(l => (l.A + off, l.B + off))], r * 1.15f, feather + r * .6f, Vector3.Zero, alpha * .35f);
            }
            var min = new Vector2(float.MaxValue); var max = new Vector2(float.MinValue);
            foreach(var (a, b) in lines)
            {
                min = Vector2.Min(min, Vector2.Min(a, b)); max = Vector2.Max(max, Vector2.Max(a, b));
            }
            float reach = r + feather + 1;
            var (x0, y0, x1, y1) = Bounds(min - new Vector2(reach), max + new Vector2(reach));
            if(x1 < x0 || y1 < y0)
                return;
            int w = x1 - x0 + 1;
            var cover = new float[w * (y1 - y0 + 1)];
            foreach(var (a, b) in lines)
            {
                var (lx0, ly0, lx1, ly1) = Bounds(Vector2.Min(a, b) - new Vector2(reach), Vector2.Max(a, b) + new Vector2(reach));
                var ab = b - a;
                float len2 = MathF.Max(ab.LengthSquared(), 1e-6f);
                for(int y = ly0; y <= ly1; y++)
                    for(int x = lx0; x <= lx1; x++)
                    {
                        var p = new Vector2(x + .5f, y + .5f);
                        float t = Math.Clamp(Vector2.Dot(p - a, ab) / len2, 0, 1);
                        float d = Vector2.Distance(p, a + ab * t);
                        float v = Math.Clamp((r - d) / feather + .5f, 0, 1);
                        ref float at = ref cover[(y - y0) * w + x - x0];
                        if(v > at)
                            at = v;
                    }
            }
            for(int y = y0; y <= y1; y++)
                for(int x = x0; x <= x1; x++)
                    Put(x, y, c, alpha * cover[(y - y0) * w + x - x0]);
        }

        public float Measure(string text, float cap, float weight = .11f)
        {
            float units = 0;
            foreach(char ch in text)
                units += Width(ch);
            if(text.Length > 0 && text[^1] != ' ')
                units -= Width(text[^1]) - (Width(text[^1]) == Narrow ? 1.2f : 4);
            return units * cap / 6 + weight * cap;
        }

        /// <summary>Text with its top at <paramref name="at"/>; align 0 puts its left there, .5 its middle, 1 its right.</summary>
        public void Text(string text, Vector2 at, float cap, Vector3 c, float alpha, float align = 0, bool shadow = true, float weight = .11f, float turn = 0, Vector2 around = default)
        {
            if(text.Length == 0 || cap < 2)
                return;
            float unit = cap / 6, r = MathF.Max(.6f, weight * cap / 2);
            float x = at.X - Measure(text, cap, weight) * align + r;
            var lines = new List<(Vector2, Vector2)>();
            foreach(char ch in text)
            {
                if(ch == ' ')
                {
                    x += Space * unit;
                    continue;
                }
                if(Glyphs.TryGetValue(ch, out var strokes))
                    foreach(var s in strokes)
                        for(int i = 1; i < s.Length; i++)
                            lines.Add((new Vector2(x, at.Y + r) + s[i - 1] * unit * new Vector2(1, (cap - 2 * r) / cap), new Vector2(x, at.Y + r) + s[i] * unit * new Vector2(1, (cap - 2 * r) / cap)));
                x += Width(ch) * unit;
            }
            if(turn != 0)
                lines = [.. lines.Select(l => (around + Rotate(l.Item1 - around, turn), around + Rotate(l.Item2 - around, turn)))];
            Strokes([.. lines], r, 1, c, alpha, shadow);
        }

        /// <summary>Glowing seven-segment digits, ending at the right of <paramref name="right"/>.</summary>
        public void Segments(string text, Vector2 right, float digit, Vector3 c)
        {
            float w = digit * .55f, gap = digit * .3f, slant = digit * .1f, r = MathF.Max(.8f, digit * .055f);
            float total = 0;
            foreach(char ch in text)
                total += ch == ' ' ? w * .7f : ch == '\'' ? w * .45f : w + gap;
            float x = right.X - total, top = right.Y;
            var lines = new List<(Vector2, Vector2)>();
            // A slanted grid point: column 0 or 1, row 0, 1 or 2.
            Vector2 P(float left, float col, float row) => new(left + col * w + (2 - row) * slant, top + row * digit / 2);
            foreach(char ch in text)
            {
                if(ch == ' ')
                {
                    x += w * .7f;
                    continue;
                }
                if(ch == '\'')
                {
                    lines.Add((P(x, .2f, 0), P(x, .1f, .35f)));
                    x += w * .45f;
                    continue;
                }
                if(SevenSegments.TryGetValue(ch, out int bits))
                {
                    float e = .12f; // gaps between segments
                    (Vector2, Vector2)[] seg =
                    [
                        (P(x, e, 0), P(x, 1 - e, 0)), (P(x, 1, e), P(x, 1, 1 - e)), (P(x, 1, 1 + e), P(x, 1, 2 - e)),
                        (P(x, e, 2), P(x, 1 - e, 2)), (P(x, 0, 1 + e), P(x, 0, 2 - e)), (P(x, 0, e), P(x, 0, 1 - e)), (P(x, e, 1), P(x, 1 - e, 1)),
                    ];
                    for(int k = 0; k < 7; k++)
                        if((bits & (1 << (6 - k))) != 0)
                            lines.Add(seg[k]);
                }
                x += w + gap;
            }
            (Vector2, Vector2)[] all = [.. lines];
            Strokes(all, r * 3.2f, r * 3.2f, c, .28f);
            Strokes(all, r * 1.4f, r * .8f, c, .9f);
            Strokes(all, r * .55f, 1, Vector3.Lerp(c, Vector3.One, .55f), .8f);
        }

        /// <summary>Fills a shape given by an inside test in its own coordinates (-1 to 1 across its half size), turned.
        /// The corners of each pixel are tested first; only a pixel on the edge is sampled 4 by 4 for a smooth edge.</summary>
        public void Shape(Vector2 at, Vector2 half, float turn, Vector3 c, float alpha, Func<Vector2, Vector2, bool> inside)
        {
            // The shapes fit in 1.3 of their half size; the box around that, turned.
            float cos = MathF.Cos(-turn), sin = MathF.Sin(-turn);
            var box = half * 1.3f;
            float ex = MathF.Abs(box.X * cos) + MathF.Abs(box.Y * sin), ey = MathF.Abs(box.X * sin) + MathF.Abs(box.Y * cos);
            var (x0, y0, x1, y1) = Bounds(at - new Vector2(ex + 1, ey + 1), at + new Vector2(ex + 1, ey + 1));
            if(x1 < x0 || y1 < y0)
                return;
            bool In(float x, float y)
            {
                var p = new Vector2(x, y) - at;
                var q = new Vector2(p.X * cos - p.Y * sin, p.X * sin + p.Y * cos) / half;
                return MathF.Abs(q.X) <= 1.3f && MathF.Abs(q.Y) <= 1.3f && inside(q, half);
            }
            int n = x1 - x0 + 2;
            var above = new bool[n];
            var below = new bool[n];
            for(int i = 0; i < n; i++)
                above[i] = In(x0 + i, y0);
            for(int y = y0; y <= y1; y++)
            {
                for(int i = 0; i < n; i++)
                    below[i] = In(x0 + i, y + 1);
                for(int x = x0; x <= x1; x++)
                {
                    int i = x - x0;
                    bool a = above[i], b = above[i + 1], d = below[i], e = below[i + 1];
                    if(a && b && d && e)
                    {
                        Put(x, y, c, alpha);
                        continue;
                    }
                    if(!a && !b && !d && !e && !In(x + .5f, y + .5f))
                        continue;
                    int hits = 0;
                    for(int sy = 0; sy < 4; sy++)
                        for(int sx = 0; sx < 4; sx++)
                            if(In(x + (sx + .5f) / 4, y + (sy + .5f) / 4))
                                hits++;
                    if(hits > 0)
                        Put(x, y, c, alpha * hits / 16f);
                }
                (above, below) = (below, above);
            }
        }

        /// <summary>Lays a picture on, its longer side <paramref name="size"/> pixels, turned, sampled smoothly.</summary>
        public void Image(StickerImage image, Vector2 at, float size, float turn, float opacity)
        {
            float scale = size / Math.Max(image.Width, image.Height);
            var half = new Vector2(image.Width, image.Height) * scale / 2;
            float reach = half.Length() + 1;
            var (x0, y0, x1, y1) = Bounds(at - new Vector2(reach), at + new Vector2(reach));
            float cos = MathF.Cos(-turn), sin = MathF.Sin(-turn);
            var px = image.Pixels;
            for(int y = y0; y <= y1; y++)
                for(int x = x0; x <= x1; x++)
                {
                    var p = new Vector2(x + .5f, y + .5f) - at;
                    var q = new Vector2(p.X * cos - p.Y * sin, p.X * sin + p.Y * cos);
                    float sx = (q.X + half.X) / scale - .5f, sy = (q.Y + half.Y) / scale - .5f;
                    if(sx < -.5f || sy < -.5f || sx > image.Width - .5f || sy > image.Height - .5f)
                        continue;
                    int ix = (int)MathF.Floor(sx), iy = (int)MathF.Floor(sy);
                    float fx = sx - ix, fy = sy - iy;
                    Vector4 sum = Vector4.Zero;
                    float weight = 0;
                    for(int k = 0; k < 4; k++)
                    {
                        int cx = Math.Clamp(ix + (k & 1), 0, image.Width - 1), cy = Math.Clamp(iy + (k >> 1), 0, image.Height - 1);
                        float wgt = ((k & 1) == 1 ? fx : 1 - fx) * ((k >> 1) == 1 ? fy : 1 - fy);
                        int i = (cy * image.Width + cx) * 4;
                        float a = px[i + 3] / 255f * wgt;
                        sum += new Vector4(px[i] * a, px[i + 1] * a, px[i + 2] * a, a);
                        weight += wgt;
                    }
                    if(sum.W <= 0)
                        continue;
                    Put(x, y, new Vector3(sum.X, sum.Y, sum.Z) / (sum.W * 255), opacity * sum.W / weight);
                }
        }
    }
}
