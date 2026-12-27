// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-26: borders for screenshots. The same drawing is used for the preview and the saved picture.
using System.Buffers.Binary;
using System.IO.Compression;
using System.Numerics;

namespace PortraitLight.Core;

public enum BorderStyle { None, Frame, Line, DoubleLine, Polaroid, Rounded, Cinema, FilmStrip, Gradient, Glow, Neon, Corners, Hearts, Stars }

/// <param name="Second">Null when the style has only one color.</param>
public sealed record BorderKind(BorderStyle Style, string Name, string Description, uint Color, uint? Second = null);

public sealed class BorderSettings
{
    public const float MinWidth = .3f, MaxWidth = 3f;

    public BorderStyle Style { get; private set; } = BorderStyle.None;
    /// <summary>0xRRGGBB.</summary>
    public uint Color { get; set; } = 0xFFFFFF;
    public uint Second { get; set; } = 0xFFFFFF;
    public float Width { get; set; } = 1;

    /// <summary>Picks a style together with the colors that suit it.</summary>
    public void Choose(int index)
    {
        var kind = PictureBorders.Kinds[Math.Clamp(index, 0, PictureBorders.Kinds.Length - 1)];
        Style = kind.Style; Color = kind.Color; Second = kind.Second ?? kind.Color;
    }

    public BorderSettings Copy() => (BorderSettings)MemberwiseClone();
    public bool Same(BorderSettings o) => (Style, Color, Second, Width) == (o.Style, o.Color, o.Second, o.Width);
}

public static class PictureBorders
{
    public const int MaxSide = 16384;

    public static readonly BorderKind[] Kinds =
    [
        new(BorderStyle.None, "No border", "Saves the picture as it is.", 0xFFFFFF),
        new(BorderStyle.Frame, "Plain frame", "One even band around the picture.", 0xFFFFFF),
        new(BorderStyle.Line, "Thin line", "A fine line set in from the edge, like a trading card.", 0xFFFFFF),
        new(BorderStyle.DoubleLine, "Double line", "A thick and a fine line. Gold suits glamour shots.", 0xE3BF6A),
        new(BorderStyle.Polaroid, "Instant photo", "White paper with a deep lower edge.", 0xF7F4EC),
        new(BorderStyle.Rounded, "Rounded corners", "An even band with a rounded opening.", 0xFFFFFF),
        new(BorderStyle.Cinema, "Cinema bars", "Bars above and below for a wide-screen look. At width 1 the picture is 2.39 to 1.", 0x000000),
        new(BorderStyle.FilmStrip, "Film strip", "Film with holes above and below.", 0x0B0B0D),
        new(BorderStyle.Gradient, "Two-color fade", "A band that runs from one color to the other.", 0xFF7AB8, 0x6FA8FF),
        new(BorderStyle.Glow, "Soft edges", "The color fades in toward the edge. Black gives a vignette.", 0x000000),
        new(BorderStyle.Neon, "Neon", "A glowing tube that runs from one color to the other.", 0xFF3FB4, 0x35D6FF),
        new(BorderStyle.Corners, "Corner brackets", "Fine brackets in the four corners.", 0xE3BF6A),
        new(BorderStyle.Hearts, "Hearts", "A row of hearts along every edge.", 0xFF6F9F, 0xFFC2D6),
        new(BorderStyle.Stars, "Stars", "A row of stars along every edge.", 0xFFD76B, 0xFFFFFF),
    ];

    public static int IndexOf(BorderStyle style) => Math.Max(0, Array.FindIndex(Kinds, x => x.Style == style));

    /// <summary>The border alone: RGBA rows from the top, not premultiplied, clear where the picture shows.</summary>
    public static byte[] Render(int width, int height, BorderSettings settings)
    {
        CheckSize(width, height);
        var pixels = new byte[checked(width * height * 4)];
        if(settings.Style == BorderStyle.None)
            return pixels;

        var pen = new Pen(width, height, settings.Copy());
        Parallel.For(0, height, y =>
        {
            for(int x = 0, i = y * width * 4; x < width; x++, i += 4)
            {
                var c = pen.At(x + .5f, y + .5f);
                if(!(c.W > 0))
                    continue;
                pixels[i] = Byte(c.X); pixels[i + 1] = Byte(c.Y); pixels[i + 2] = Byte(c.Z); pixels[i + 3] = Byte(c.W);
            }
        });
        return pixels;
    }

    /// <summary>Lays the border over a picture and returns tightly packed, opaque RGBA.</summary>
    public static byte[] Compose(ReadOnlyMemory<byte> picture, int width, int height, int pitch, BorderSettings settings)
    {
        CheckSize(width, height);
        if(pitch < width * 4 || picture.Length < (long)pitch * (height - 1) + width * 4)
            throw new ArgumentException("The picture data is shorter than its size says.");
        var result = Render(width, height, settings);
        Parallel.For(0, height, y =>
        {
            var from = picture.Span.Slice(y * pitch, width * 4);
            var to = result.AsSpan(y * width * 4, width * 4);
            for(int i = 0; i < to.Length; i += 4)
            {
                int a = to[i + 3];
                for(int c = 0; c < 3; c++)
                    to[i + c] = (byte)((to[i + c] * a + from[i + c] * (255 - a) + 127) / 255);
                to[i + 3] = 255;
            }
        });
        return result;
    }

    /// <summary>Writes opaque RGBA as a PNG file without an alpha channel.</summary>
    public static byte[] ToPng(byte[] rgba, int width, int height)
    {
        CheckSize(width, height);
        if(rgba.Length != width * height * 4)
            throw new ArgumentException("The picture data does not match its size.");
        using var packed = new MemoryStream();
        using(var zip = new ZLibStream(packed, CompressionLevel.Fastest, true))
        {
            // Each row holds the difference to the pixel on its left, which packs far better than the plain colors.
            var row = new byte[width * 3 + 1];
            row[0] = 1;
            for(int y = 0; y < height; y++)
            {
                int from = y * width * 4;
                for(int x = 0, o = 1; x < width; x++)
                    for(int c = 0; c < 3; c++, o++)
                        row[o] = (byte)(rgba[from + x * 4 + c] - (x == 0 ? 0 : rgba[from + x * 4 - 4 + c]));
                zip.Write(row);
            }
        }

        using var file = new MemoryStream();
        file.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        var head = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(head, width);
        BinaryPrimitives.WriteInt32BigEndian(head.AsSpan(4), height);
        head[8] = 8; head[9] = 2;
        Chunk(file, "IHDR"u8, head);
        Chunk(file, "sRGB"u8, [0]);
        Chunk(file, "IDAT"u8, packed.GetBuffer().AsSpan(0, (int)packed.Length));
        Chunk(file, "IEND"u8, []);
        return file.ToArray();
    }

    /// <summary>A name that is still free in the folder.</summary>
    public static string FileName(DateTime now, Func<string, bool> taken)
    {
        string name = "PortraitLight " + now.ToString("yyyy-MM-dd HH-mm-ss", System.Globalization.CultureInfo.InvariantCulture);
        string file = name + ".png";
        for(int i = 2; taken(file); i++)
            file = $"{name} ({i}).png";
        return file;
    }

    private static void Chunk(Stream file, ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        Span<byte> number = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
        file.Write(number); file.Write(type); file.Write(data);
        BinaryPrimitives.WriteUInt32BigEndian(number, ~Crc(data, Crc(type, uint.MaxValue)));
        file.Write(number);
    }

    private static readonly uint[] CrcTable = [.. Enumerable.Range(0, 256).Select(i =>
    {
        uint c = (uint)i;
        for(int k = 0; k < 8; k++)
            c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1;
        return c;
    })];

    private static uint Crc(ReadOnlySpan<byte> data, uint crc)
    {
        foreach(byte b in data)
            crc = CrcTable[(crc ^ b) & 255] ^ (crc >> 8);
        return crc;
    }

    private static void CheckSize(int width, int height)
    {
        if(width < 1 || height < 1 || width > MaxSide || height > MaxSide || (long)width * height > 100_000_000)
            throw new ArgumentException("The picture has no usable size.");
    }

    private static byte Byte(float v) => (byte)Math.Clamp(v * 255 + .5f, 0, 255);
    private static float Clamp01(float v) => Math.Clamp(v, 0, 1);

    private sealed class Pen
    {
        private readonly float _w, _h, _unit, _px;
        private readonly BorderSettings _s;
        private readonly Vector3 _a, _b;

        public Pen(int w, int h, BorderSettings s)
        {
            (_w, _h, _s) = (w, h, s);
            float width = float.IsFinite(s.Width) ? Math.Clamp(s.Width, BorderSettings.MinWidth, BorderSettings.MaxWidth) : 1;
            _px = Math.Min(w, h) / 100f;
            _unit = _px * width;
            _a = Rgb(s.Color); _b = Rgb(s.Second);
        }

        private static Vector3 Rgb(uint c) => new((c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f);

        public Vector4 At(float x, float y)
        {
            float edge = Math.Min(Math.Min(x, _w - x), Math.Min(y, _h - y));
            float side = Math.Min(y, _h - y);
            float across = Clamp01((x / _w + y / _h) / 2);
            float u = _unit;
            switch(_s.Style)
            {
                case BorderStyle.Frame: return Ink(_a, Within(edge, 3 * u));
                case BorderStyle.Line: return Ink(_a, Band(edge, 3 * _px, 3 * _px + .35f * u));
                case BorderStyle.DoubleLine:
                    return Ink(_a, Math.Max(Band(edge, 2 * _px, 2 * _px + .7f * u), Band(edge, 2 * _px + 1.3f * u, 2 * _px + 1.55f * u)));
                case BorderStyle.Polaroid:
                {
                    float open = Math.Min(Math.Min(x, _w - x) - 4 * u, Math.Min(y - 4 * u, _h - y - 13 * u));
                    float cover = Clamp01(.5f - open);
                    // The print lies a little below the paper, so its edge is slightly darker.
                    float shade = 1 - .16f * Clamp01(1 + open / (.35f * u)) * cover;
                    return Ink(_a * shade, cover);
                }
                case BorderStyle.Rounded: return Ink(_a, Clamp01(.5f + Box(x, y, 2.5f * u, 6 * u)));
                case BorderStyle.Cinema:
                {
                    float bar = (_h - _w / 2.39f) / 2;
                    // A picture that is already that wide still gets visible bars.
                    return Ink(_a, Within(side, Math.Min(_h * .4f, Math.Max(bar, _h * .06f) * _s.Width)));
                }
                case BorderStyle.FilmStrip:
                {
                    float band = Math.Min(9 * u, _h * .3f), hole = band * .42f, step = band * .95f;
                    int count = Math.Max(1, (int)MathF.Round(_w / step));
                    step = _w / count;
                    float dx = Math.Abs(x % step - step / 2) - hole * .36f, dy = Math.Abs(side - band * .5f) - hole * .5f;
                    float r = hole * .14f;
                    float outside = new Vector2(Math.Max(dx + r, 0), Math.Max(dy + r, 0)).Length() + Math.Min(Math.Max(dx + r, dy + r), 0) - r;
                    float punched = Clamp01(.5f - outside);
                    var film = Vector3.Lerp(_a, new Vector3(.93f, .92f, .88f), punched);
                    return Ink(film, Within(side, band));
                }
                case BorderStyle.Gradient: return Ink(Vector3.Lerp(_a, _b, across), Within(edge, 3 * u));
                case BorderStyle.Glow:
                {
                    float t = Clamp01(1 + Box(x, y, 0, 24 * _px) / Math.Min(13 * u, 44 * _px));
                    return Ink(_a, t * t * (3 - 2 * t) * .92f);
                }
                case BorderStyle.Neon:
                {
                    float d = Math.Abs(Box(x, y, 4 * _px, 5 * _px));
                    float tube = Clamp01(.5f + .32f * u - d), halo = MathF.Exp(-d / (1.3f * u)) * .75f;
                    var glow = Vector3.Lerp(_a, _b, across);
                    return Ink(Vector3.Lerp(glow, Vector3.One, tube * .75f), Math.Max(tube, halo < .004f ? 0 : halo));
                }
                case BorderStyle.Corners:
                {
                    float cx = Math.Min(x, _w - x), cy = side, inset = 3 * _px, reach = inset + 13 * _px;
                    float outer = Math.Max(Arm(cx, cy, inset, .5f * u, reach), Arm(cy, cx, inset, .5f * u, reach));
                    float gap = inset + 1.3f * u;
                    float inner = Math.Max(Arm(cx, cy, gap, .22f * u, reach * .62f), Arm(cy, cx, gap, .22f * u, reach * .62f));
                    return Ink(_a, Math.Max(outer, inner));
                }
                case BorderStyle.Hearts: return Row(x, y, Heart);
                case BorderStyle.Stars: return Row(x, y, Star);
                default: return default;
            }
        }

        private static Vector4 Ink(Vector3 color, float alpha) => new(color, alpha);
        private static float Within(float distance, float width) => Clamp01(width - distance + .5f);
        private static float Band(float distance, float from, float to) => Math.Min(Clamp01(distance - from + .5f), Clamp01(to - distance + .5f));
        private static float Arm(float a, float b, float at, float thick, float reach) => Math.Min(Band(a, at, at + thick), Band(b, at, reach));

        // Distance to a rounded box set in from the edge; positive is outside it.
        private float Box(float x, float y, float inset, float radius)
        {
            var half = new Vector2(_w, _h) / 2 - new Vector2(inset);
            radius = Math.Min(radius, Math.Min(half.X, half.Y));
            float qx = Math.Abs(x - _w / 2) - half.X + radius, qy = Math.Abs(y - _h / 2) - half.Y + radius;
            return new Vector2(Math.Max(qx, 0), Math.Max(qy, 0)).Length() + Math.Min(Math.Max(qx, qy), 0) - radius;
        }

        // Shapes evenly spaced along the edges, with one in every corner, alternating size and color.
        private Vector4 Row(float x, float y, Func<Vector2, float> shape)
        {
            float size = Math.Min(2.1f * _unit, Math.Min(_w, _h) / 8), inset = size * 1.5f;
            var result = default(Vector4);
            bool sideways = Math.Min(x, _w - x) < Math.Min(y, _h - y);
            for(int pass = 0; pass < 2; pass++)
            {
                bool vertical = pass == 0 ? sideways : !sideways;
                float length = (vertical ? _h : _w) - 2 * inset, along = (vertical ? y : x) - inset;
                int steps = Math.Max(2, (int)MathF.Round(length / (size * 3.2f) / 2) * 2);
                float step = length / steps;
                int i = Math.Clamp((int)MathF.Round(along / step), 0, steps);
                var center = vertical
                    ? new Vector2(x < _w / 2 ? inset : _w - inset, inset + i * step)
                    : new Vector2(inset + i * step, y < _h / 2 ? inset : _h - inset);
                bool big = i % 2 == 0;
                float r = size * (big ? 1 : .62f);
                float cover = Clamp01(.5f - shape((new Vector2(x, y) - center) / r) * r);
                if(cover > result.W)
                    result = Ink(big ? _a : _b, cover);
            }
            return result;
        }

        private static float Heart(Vector2 p)
        {
            // Exact distance to a heart; its point is at the bottom.
            float x = Math.Abs(p.X) * .62f, y = -p.Y * .62f + .56f;
            float d;
            if(x + y > 1)
                d = MathF.Sqrt((x - .25f) * (x - .25f) + (y - .75f) * (y - .75f)) - MathF.Sqrt(2) / 4;
            else
            {
                float m = .5f * Math.Max(x + y, 0);
                float a = x * x + (y - 1) * (y - 1), b = (x - m) * (x - m) + (y - m) * (y - m);
                d = MathF.Sqrt(Math.Min(a, b)) * Math.Sign(x - y);
            }
            return d / .62f;
        }

        private static float Star(Vector2 p)
        {
            // Five points: fold into one tenth, then the distance to that edge.
            float angle = MathF.Atan2(p.X, -p.Y), sector = MathF.Tau / 5;
            angle = Math.Abs(angle - sector * MathF.Round(angle / sector));
            float r = p.Length();
            var q = new Vector2(MathF.Sin(angle), MathF.Cos(angle)) * r;
            var tip = new Vector2(0, 1); var notch = new Vector2(MathF.Sin(sector / 2), MathF.Cos(sector / 2)) * .45f;
            var e = notch - tip; var v = q - tip;
            var off = v - e * Clamp01(Vector2.Dot(v, e) / e.LengthSquared());
            return off.Length() * (e.X * v.Y - e.Y * v.X > 0 ? 1 : -1);
        }
    }
}
