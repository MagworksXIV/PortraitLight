// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-26: borders for screenshots. The same drawing is used for the preview and the saved picture.
using System.Buffers.Binary;
using System.IO.Compression;
using System.Numerics;

namespace PortraitLight.Core;

public enum BorderStyle { None, Frame, Line, DoubleLine, Polaroid, Rounded, Cinema, FilmStrip, Gradient, Glow, Neon, Corners, Hearts, Stars,
    Sparkles, Moons, Petals, Scalloped, Stitched, TornPaper, WashiTape, Halftone, Viewfinder, Checker }

/// <summary>The shape the saved picture is cut to. Screen keeps the whole picture.</summary>
public enum PictureShape { Screen, Square, Portrait4x5, Portrait2x3, Phone9x16, Landscape3x2, Wide16x9, Ultrawide21x9, Custom }

/// <param name="Width">With Height, the shape's proportions; 0 for Screen and Custom.</param>
public sealed record ShapeKind(PictureShape Shape, string Name, float Width, float Height);

/// <param name="Second">Null when the style has only one color.</param>
public sealed record BorderKind(BorderStyle Style, string Name, string Description, uint Color, uint? Second = null);

public sealed class BorderSettings
{
    /// <summary>How big the whole border is: insets, lengths and line thickness grow together.</summary>
    public const float MinWidth = .4f, MaxWidth = 5f;

    public BorderStyle Style { get; private set; } = BorderStyle.None;
    /// <summary>0xRRGGBB.</summary>
    public uint Color { get; set; } = 0xFFFFFF;
    public uint Second { get; set; } = 0xFFFFFF;
    public float Width { get; set; } = 1;

    public const float MinShapeSide = 1, MaxShapeSide = 32;
    public PictureShape Shape { get; set; } = PictureShape.Screen;
    /// <summary>The custom shape's proportions, as width to height.</summary>
    public float ShapeWidth { get; set; } = 4;
    public float ShapeHeight { get; set; } = 5;
    /// <summary>Where the cut sits along the side that is shortened: -1 left or top, 0 the middle, 1 right or bottom.</summary>
    public float Position { get; set; }

    /// <summary>Rain, frost and the like on the lens; see <see cref="LensEffects"/>.</summary>
    public LensEffect Effect { get; private set; } = LensEffect.None;
    public const float MinAmount = .2f, MaxAmount = 2.5f, MinEffectSize = .4f, MaxEffectSize = 2.5f;
    /// <summary>How many drops or flakes, or how thick the mist, frost or light. 1 is the usual amount.</summary>
    public float Amount { get; set; } = 1;
    /// <summary>How big the drops, flakes, crystals or grain are. 1 is the usual size.</summary>
    public float EffectSize { get; set; } = 1;
    /// <summary>Another number gives the same effect laid out differently.</summary>
    public int Pattern { get; set; } = 1;
    /// <summary>0xRRGGBB, for the effects that have a color.</summary>
    public uint EffectColor { get; set; } = 0xFFFFFF;

    /// <summary>Picks an effect together with the color that suits it.</summary>
    public void ChooseEffect(int index)
    {
        var kind = LensEffects.Kinds[Math.Clamp(index, 0, LensEffects.Kinds.Length - 1)];
        Effect = kind.Effect;
        if(kind.Color is uint color)
            EffectColor = color;
    }

    /// <summary>Picks a style together with the colors that suit it.</summary>
    public void Choose(int index)
    {
        var kind = PictureBorders.Kinds[Math.Clamp(index, 0, PictureBorders.Kinds.Length - 1)];
        Style = kind.Style; Color = kind.Color; Second = kind.Second ?? kind.Color;
    }

    /// <summary>The camera overlay, drawn under the border; choose it with <see cref="ChooseOverlay"/>.</summary>
    public CameraOverlay Overlay { get; private set; } = CameraOverlay.None;
    public uint OverlayColor { get; set => field = value & 0xFFFFFF; } = 0xFFFFFF;
    public string OverlayText { get; set => field = PictureOverlays.Clean(value, PictureOverlays.MaxText); } = "";
    public string OverlayLine { get; set => field = PictureOverlays.Clean(value, PictureOverlays.MaxText); } = "";
    /// <summary>At most <see cref="PictureOverlays.MaxStickers"/>. The array is replaced, never changed in place.</summary>
    public Sticker[] Stickers { get; set => field = value is null ? [] : [.. value.Take(PictureOverlays.MaxStickers)]; } = [];

    public void ChooseOverlay(int index)
    {
        var kind = PictureOverlays.Kinds[Math.Clamp(index, 0, PictureOverlays.Kinds.Length - 1)];
        Overlay = kind.Overlay;
        OverlayColor = kind.Color;
        OverlayText = kind.Text ?? "";
        OverlayLine = kind.Line ?? "";
    }

    public BorderSettings Copy() => (BorderSettings)MemberwiseClone();
    public bool Same(BorderSettings o) => (Style, Color, Second, Width, Shape, ShapeWidth, ShapeHeight, Position) == (o.Style, o.Color, o.Second, o.Width, o.Shape, o.ShapeWidth, o.ShapeHeight, o.Position)
        && (Effect, Amount, EffectSize, Pattern, EffectColor) == (o.Effect, o.Amount, o.EffectSize, o.Pattern, o.EffectColor)
        && (Overlay, OverlayColor, OverlayText, OverlayLine) == (o.Overlay, o.OverlayColor, o.OverlayText, o.OverlayLine) && Stickers.SequenceEqual(o.Stickers);
    /// <summary>Whether a saved picture would differ from the screen at all.</summary>
    public bool Changes => Style != BorderStyle.None || Shape != PictureShape.Screen || Effect != LensEffect.None || Overlay != CameraOverlay.None || Stickers.Length > 0;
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
        new(BorderStyle.Sparkles, "Sparkles", "Four-pointed twinkles along every edge.", 0xFFF1A8, 0xFFFFFF),
        new(BorderStyle.Moons, "Crescent moons", "A row of small moons along every edge.", 0xF6E3A6, 0xB9C8FF),
        new(BorderStyle.Petals, "Cherry blossoms", "Five-petal flowers along every edge.", 0xFFB3CF, 0xFFE4EF),
        new(BorderStyle.Scalloped, "Scalloped edge", "A band with a row of round bumps, like a cake doily.", 0xFFFFFF),
        new(BorderStyle.Stitched, "Stitched", "A dashed sewing line set in from the edge.", 0xFFFFFF),
        new(BorderStyle.TornPaper, "Torn paper", "Paper with a ragged inner edge.", 0xF3EEE3),
        new(BorderStyle.WashiTape, "Washi tape", "Striped tape across the four corners, like a scrapbook.", 0xF6A6C3, 0xFFFFFF),
        new(BorderStyle.Halftone, "Comic dots", "Dots that grow toward the edge, like a comic page.", 0x000000),
        new(BorderStyle.Viewfinder, "Camera viewfinder", "Corner brackets, a focus box and faint thirds lines.", 0xFFFFFF),
        new(BorderStyle.Checker, "Checkerboard", "Two rows of squares in two colors.", 0x111111, 0xFFFFFF),
    ];

    public static int IndexOf(BorderStyle style) => Math.Max(0, Array.FindIndex(Kinds, x => x.Style == style));

    public static readonly ShapeKind[] Shapes =
    [
        new(PictureShape.Screen, "Whole screen", 0, 0),
        new(PictureShape.Square, "Square 1:1", 1, 1),
        new(PictureShape.Portrait4x5, "Portrait 4:5", 4, 5),
        new(PictureShape.Portrait2x3, "Portrait 2:3", 2, 3),
        new(PictureShape.Phone9x16, "Phone 9:16", 9, 16),
        new(PictureShape.Landscape3x2, "Landscape 3:2", 3, 2),
        new(PictureShape.Wide16x9, "Wide 16:9", 16, 9),
        new(PictureShape.Ultrawide21x9, "Ultrawide 21:9", 21, 9),
        new(PictureShape.Custom, "Custom", 0, 0),
    ];

    public static int IndexOf(PictureShape shape) => Math.Max(0, Array.FindIndex(Shapes, x => x.Shape == shape));

    /// <summary>Width over height of the chosen shape, or null to keep the picture as it is.</summary>
    public static float? Ratio(BorderSettings s)
    {
        if(s.Shape == PictureShape.Custom)
        {
            float w = Side(s.ShapeWidth), h = Side(s.ShapeHeight);
            return w / h;
        }
        var kind = Shapes[IndexOf(s.Shape)];
        return kind.Width > 0 ? kind.Width / kind.Height : null;

        static float Side(float v) => float.IsFinite(v) ? Math.Clamp(v, BorderSettings.MinShapeSide, BorderSettings.MaxShapeSide) : 1;
    }

    /// <summary>The largest part of the picture with the chosen shape, placed by Position along the side that is shortened.</summary>
    public static (int X, int Y, int Width, int Height) Crop(int width, int height, BorderSettings s)
    {
        CheckSize(width, height);
        if(Ratio(s) is not float ratio || Math.Abs(width / (float)height - ratio) < .002f)
            return (0, 0, width, height);
        float at = (Math.Clamp(float.IsFinite(s.Position) ? s.Position : 0, -1, 1) + 1) / 2;
        if(width > height * ratio)
        {
            int w = Math.Clamp((int)MathF.Round(height * ratio), 1, width);
            return ((int)MathF.Round((width - w) * at), 0, w, height);
        }
        int h = Math.Clamp((int)MathF.Round(width / ratio), 1, height);
        return (0, (int)MathF.Round((height - h) * at), width, h);
    }

    /// <summary>Cuts the picture to the chosen shape, puts the lens effect on it and lays the border over it: tightly packed, opaque RGBA.</summary>
    /// <param name="when">When the picture was taken, for overlays that show the date or time; now if not given.</param>
    /// <param name="images">The user's own sticker pictures by file.</param>
    public static (byte[] Pixels, int Width, int Height) Frame(ReadOnlyMemory<byte> picture, int width, int height, int pitch, BorderSettings settings,
        DateTime? when = null, Func<string, StickerImage?>? images = null)
    {
        CheckSize(width, height);
        if(pitch < width * 4 || picture.Length < (long)pitch * (height - 1) + width * 4)
            throw new ArgumentException("The picture data is shorter than its size says.");
        var (x, y, w, h) = Crop(width, height, settings);
        if((w, h) == (width, height) && settings.Effect == LensEffect.None)
            return (Compose(picture, width, height, pitch, settings, when, images), width, height);
        var cut = new byte[w * h * 4];
        for(int row = 0; row < h; row++)
            picture.Span.Slice((y + row) * pitch + x * 4, w * 4).CopyTo(cut.AsSpan(row * w * 4));
        for(int i = 3; i < cut.Length; i += 4)
            cut[i] = 255;
        LensEffects.Apply(cut, w, h, settings);
        return (Compose(cut, w, h, w * 4, settings, when, images), w, h);
    }

    /// <summary>Alpha of the shade laid over the part of the screen that will be cut off.</summary>
    public const byte OutsideShade = 150;

    /// <summary>What to show over the game while posing: the border where the picture will be, and a shade over what is cut off.</summary>
    public static byte[] RenderPreview(int width, int height, BorderSettings settings, DateTime? when = null, Func<string, StickerImage?>? images = null)
    {
        var (x, y, w, h) = Crop(width, height, settings);
        var inside = Overlay(w, h, settings, when, images);
        if((w, h) == (width, height))
            return inside;
        var pixels = new byte[checked(width * height * 4)];
        for(int i = 3; i < pixels.Length; i += 4)
            pixels[i] = OutsideShade;
        for(int row = 0; row < h; row++)
            inside.AsSpan(row * w * 4, w * 4).CopyTo(pixels.AsSpan(((y + row) * width + x) * 4));
        return pixels;
    }

    /// <summary>What lies over the picture: the lens effect's shading, then <see cref="Top"/>.</summary>
    public static byte[] Overlay(int width, int height, BorderSettings settings, DateTime? when = null, Func<string, StickerImage?>? images = null)
    {
        var top = Top(width, height, settings, when, images);
        if(settings.Effect == LensEffect.None)
            return top;
        var lens = LensEffects.Overlay(width, height, settings);
        LensEffects.Over(lens, top);
        return lens;
    }

    /// <summary>What lies over the lens effect: the camera overlay, the stickers under the border, the border and the stickers
    /// over it. With none of the first, second and last, the border alone.</summary>
    public static byte[] Top(int width, int height, BorderSettings settings, DateTime? when = null, Func<string, StickerImage?>? images = null)
    {
        var border = Render(width, height, settings);
        if(settings.Overlay == CameraOverlay.None && settings.Stickers.Length == 0)
            return border;
        var under = new byte[border.Length];
        PictureOverlays.DrawOverlay(under, width, height, settings, when ?? DateTime.Now);
        PictureOverlays.DrawStickers(under, width, height, settings, false, images);
        LensEffects.Over(under, border);
        PictureOverlays.DrawStickers(under, width, height, settings, true, images);
        return under;
    }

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
    public static byte[] Compose(ReadOnlyMemory<byte> picture, int width, int height, int pitch, BorderSettings settings,
        DateTime? when = null, Func<string, StickerImage?>? images = null)
    {
        CheckSize(width, height);
        if(pitch < width * 4 || picture.Length < (long)pitch * (height - 1) + width * 4)
            throw new ArgumentException("The picture data is shorter than its size says.");
        var result = Top(width, height, settings, when, images);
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
                case BorderStyle.Line: return Ink(_a, Band(edge, 3 * u, 3.35f * u));
                case BorderStyle.DoubleLine:
                    return Ink(_a, Math.Max(Band(edge, 2 * u, 2.7f * u), Band(edge, 3.3f * u, 3.55f * u)));
                case BorderStyle.Polaroid:
                {
                    // Kept below the size where the paper would cover the middle.
                    float p = Math.Min(u, 2.5f * _px);
                    float open = Math.Min(Math.Min(x, _w - x) - 4 * p, Math.Min(y - 4 * p, _h - y - 13 * p));
                    float cover = Clamp01(.5f - open);
                    // The print lies a little below the paper, so its edge is slightly darker.
                    float shade = 1 - .16f * Clamp01(1 + open / (.35f * p)) * cover;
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
                    float t = Clamp01(1 + Box(x, y, 0, 24 * _px) / Math.Min(13 * u, 45 * _px));
                    return Ink(_a, t * t * (3 - 2 * t) * .92f);
                }
                case BorderStyle.Neon:
                {
                    float d = Math.Abs(Box(x, y, 4 * u, 5 * u));
                    float tube = Clamp01(.5f + .32f * u - d), halo = MathF.Exp(-d / (1.3f * u)) * .75f;
                    var glow = Vector3.Lerp(_a, _b, across);
                    return Ink(Vector3.Lerp(glow, Vector3.One, tube * .75f), Math.Max(tube, halo < .012f ? 0 : halo));
                }
                case BorderStyle.Corners:
                {
                    float cx = Math.Min(x, _w - x), cy = side, inset = 3 * u, reach = inset + 13 * Math.Max(u, .5f * _px);
                    float outer = Math.Max(Arm(cx, cy, inset, .5f * u, reach), Arm(cy, cx, inset, .5f * u, reach));
                    float gap = inset + 1.3f * u;
                    float inner = Math.Max(Arm(cx, cy, gap, .22f * u, reach * .62f), Arm(cy, cx, gap, .22f * u, reach * .62f));
                    return Ink(_a, Math.Max(outer, inner));
                }
                case BorderStyle.Hearts: return Row(x, y, Heart);
                case BorderStyle.Stars: return Row(x, y, Star);
                case BorderStyle.Sparkles: return Row(x, y, Sparkle);
                case BorderStyle.Moons: return Row(x, y, Moon);
                case BorderStyle.Petals: return Row(x, y, Blossom);
                case BorderStyle.Scalloped:
                {
                    float band = 1.6f * u, r = Math.Min(1.6f * u, Math.Min(_w, _h) / 9);
                    var bumps = Row(x, y, Circle, r, band, 2, false);
                    return Ink(_a, Math.Max(Within(edge, band), bumps.W));
                }
                case BorderStyle.Stitched:
                {
                    float period = 1.6f * u, f = Along(x, y) / period % 1;
                    float dash = Clamp01((.3f - Math.Abs(f - .5f)) * period + .5f);
                    return Ink(_a, Math.Min(dash, Band(edge, 3 * u, 3.32f * u)));
                }
                case BorderStyle.TornPaper:
                {
                    float a = Along(x, y) / u;
                    float rag = .5f + .25f * MathF.Sin(a * 1.7f) + .15f * MathF.Sin(a * 4.3f + 1) + .1f * MathF.Sin(a * 9.1f + 2);
                    float depth = (2.2f + 1.4f * rag) * u;
                    // The torn edge is a little darker, as paper fibres are.
                    float shade = 1 - .14f * Clamp01(1 - (depth - edge) / (.6f * u));
                    return Ink(_a * shade, Within(edge, depth));
                }
                case BorderStyle.WashiTape:
                {
                    float cx = Math.Min(x, _w - x), cy = side;
                    float off = Math.Abs(cx + cy - 10 * u) / MathF.Sqrt(2), along = (cx - cy) / MathF.Sqrt(2);
                    float tape = Math.Min(Within(off, 2 * u), Within(Math.Abs(along), 6.5f * u));
                    bool stripe = (along / (1.1f * u) % 1 + 1) % 1 < .5f;
                    return Ink(stripe ? _b : _a, tape * .88f);
                }
                case BorderStyle.Halftone:
                {
                    float cell = 1.5f * u;
                    var c = new Vector2(_w / 2 + MathF.Round((x - _w / 2) / cell) * cell, _h / 2 + MathF.Round((y - _h / 2) / cell) * cell);
                    float e = Math.Min(Math.Min(c.X, _w - c.X), Math.Min(c.Y, _h - c.Y));
                    float r = cell * .62f * Clamp01(1 - e / (9 * u));
                    return r < .3f ? default : Ink(_a, Clamp01(.5f - (Vector2.Distance(new(x, y), c) - r)));
                }
                case BorderStyle.Viewfinder:
                {
                    float cx = Math.Min(x, _w - x), cy = side, inset = 4 * u, reach = inset + 10 * u;
                    float brackets = Math.Max(Arm(cx, cy, inset, .45f * u, reach), Arm(cy, cx, inset, .45f * u, reach));
                    float dx = Math.Abs(x - _w / 2), dy = Math.Abs(y - _h / 2), box = 4 * u;
                    float focus = Math.Min(Band(Math.Max(dx, dy), box, box + .3f * u), Clamp01(Math.Min(dx, dy) - 1.6f * u + .5f));
                    float thirds = Math.Max(Within(Math.Abs(dx - _w / 6), .09f * u), Within(Math.Abs(dy - _h / 6), .09f * u)) * .4f;
                    return Ink(_a, Math.Max(Math.Max(brackets, focus), thirds));
                }
                case BorderStyle.Checker:
                {
                    float c = 1.6f * u;
                    int i = (int)(Along(x, y) / c) + (int)(edge / c);
                    return Ink(i % 2 == 0 ? _a : _b, Within(edge, 2 * c));
                }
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
        // Distance along the nearest edge, measured from that edge's middle, so both halves mirror.
        private float Along(float x, float y) => Math.Min(x, _w - x) < Math.Min(y, _h - y) ? Math.Abs(y - _h / 2) : Math.Abs(x - _w / 2);

        private Vector4 Row(float x, float y, Func<Vector2, float> shape) => Row(x, y, shape, Math.Min(2.1f * _unit, Math.Min(_w, _h) / 8), -1, 3.2f, true);

        private Vector4 Row(float x, float y, Func<Vector2, float> shape, float size, float inset, float spacing, bool alternate)
        {
            if(inset < 0)
                inset = size * 1.5f;
            var result = default(Vector4);
            bool sideways = Math.Min(x, _w - x) < Math.Min(y, _h - y);
            for(int pass = 0; pass < 2; pass++)
            {
                bool vertical = pass == 0 ? sideways : !sideways;
                float length = (vertical ? _h : _w) - 2 * inset, along = (vertical ? y : x) - inset;
                int steps = Math.Max(2, (int)MathF.Round(length / (size * spacing) / 2) * 2);
                float step = length / steps;
                int i = Math.Clamp((int)MathF.Round(along / step), 0, steps);
                var center = vertical
                    ? new Vector2(x < _w / 2 ? inset : _w - inset, inset + i * step)
                    : new Vector2(inset + i * step, y < _h / 2 ? inset : _h - inset);
                bool big = !alternate || i % 2 == 0;
                float r = size * (big ? 1 : .62f);
                float cover = Clamp01(.5f - shape((new Vector2(x, y) - center) / r) * r);
                if(cover > result.W)
                    result = Ink(big ? _a : _b, cover);
            }
            return result;
        }

        private static float Circle(Vector2 p) => p.Length() - 1;

        private static float Sparkle(Vector2 p)
        {
            // A four-pointed twinkle: the curve where the square roots of |x| and |y| add up to one.
            float x = Math.Abs(p.X), y = Math.Abs(p.Y);
            return (MathF.Sqrt(x) + MathF.Sqrt(y) - 1) * .55f;
        }

        private static float Moon(Vector2 p)
        {
            // A crescent with its horns up: a disc with a smaller disc taken out above its middle.
            float disc = p.Length() - 1, cut = (p - new Vector2(0, -.42f)).Length() - .82f;
            return Math.Max(disc, -cut);
        }

        private static float Blossom(Vector2 p)
        {
            // Five round petals with one at the top, and a small notch at each petal's tip.
            float angle = MathF.Atan2(p.X, -p.Y), petal = MathF.Abs(MathF.Cos(angle * 2.5f));
            float reach = .5f + .5f * MathF.Sqrt(petal) - .12f * MathF.Pow(petal, 12);
            return (p.Length() - reach) * .8f;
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
