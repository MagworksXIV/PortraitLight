// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-17: turn a picture into a projected light texture.
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace PortraitLight.Core;

public sealed record LightTextureImageOptions(int Size = 512, bool Grayscale = false, bool Invert = false, bool KeepProportions = true);

public sealed record CustomLightTextureInfo(string GamePath, string FileName, string Name);

public enum SingleChannelSource { None, Red, Alpha }

// Writes an uncompressed .tex in the same layout as the game's own light textures: a 2D texture with a
// full mip chain. White lets light through, black blocks it, colours tint it.
public static partial class LightTextureImage
{
    public const int HeaderSize = 80;
    public const uint TextureType2D = 0x0080_0000;
    public const uint FormatB8G8R8A8 = 0x1450;
    public const int MaxSourceDimension = 8192;
    public const long MaxSourceBytes = 64L * 1024 * 1024;
    public const string GamePathPrefix = "bgcommon/portraitlight/light_";
    public static readonly int[] Sizes = [256, 512, 1024];
    public static readonly string[] ImageExtensions = [".png", ".jpg", ".jpeg", ".bmp", ".gif", ".tif", ".tiff", ".webp"];

    [GeneratedRegex("^bgcommon/portraitlight/light_[0-9a-f]{16}\\.tex$", RegexOptions.CultureInvariant)]
    private static partial Regex CustomPathPattern();

    [GeneratedRegex("^light_[0-9a-f]{16}\\.tex$", RegexOptions.CultureInvariant)]
    private static partial Regex CustomFilePattern();

    public static bool IsCustomGamePath(string? path) => path is not null && CustomPathPattern().IsMatch(path);

    // The local file name that belongs to a custom game path, or null. Never a folder.
    public static string? FileNameFor(string? gamePath)
        => IsCustomGamePath(gamePath) ? gamePath!["bgcommon/portraitlight/".Length..] : null;

    public static string? GamePathForFile(string? fileName)
        => fileName is not null && CustomFilePattern().IsMatch(fileName) ? "bgcommon/portraitlight/" + fileName : null;

    // Content-addressed, so a changed picture always gets a new path and the game never shows a cached old one.
    public static string GamePathFor(ReadOnlySpan<byte> texFile)
        => GamePathPrefix + Convert.ToHexString(SHA256.HashData(texFile))[..16].ToLowerInvariant() + ".tex";

    public static string DisplayName(string? sourceFileName)
    {
        var name = System.IO.Path.GetFileNameWithoutExtension(sourceFileName ?? string.Empty);
        var chars = new List<char>(name.Length);
        foreach(var c in name)
            chars.Add(char.IsControl(c) || c is '|' or '\\' or '/' or ':' ? ' ' : c);
        var clean = new string(chars.ToArray()).Trim();
        if(clean.Length > 40)
            clean = clean[..40].TrimEnd();
        return clean.Length == 0 ? "Custom image" : clean;
    }

    public static bool IsSupportedImage(string? fileName)
    {
        var ext = System.IO.Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant();
        return Array.IndexOf(ImageExtensions, ext) >= 0;
    }

    public static int MipCount(int size)
    {
        int count = 1;
        while(size > 1) { size >>= 1; count++; }
        return count;
    }

    /// <summary>
    /// Single-channel GPU formats a picture can be decoded into. Converting them to RGBA keeps the value in one
    /// channel only, so an 8-bit grayscale PNG (decoded as R8_UNORM) would otherwise become a red light.
    /// </summary>
    public static SingleChannelSource SingleChannelKindForDxgi(int dxgiFormat) => dxgiFormat switch
    {
        // R32_FLOAT/UINT/SINT, R16_FLOAT/UNORM/UINT/SNORM/SINT, R8_UNORM/UINT/SNORM/SINT
        41 or 42 or 43 or 54 or 56 or 57 or 58 or 59 or 61 or 62 or 63 or 64 => SingleChannelSource.Red,
        65 => SingleChannelSource.Alpha, // A8_UNORM
        _ => SingleChannelSource.None,
    };

    /// <summary>True when no pixel has any green or blue, which is how a single-channel picture looks after RGBA conversion.</summary>
    public static bool MayBeSingleChannel(ReadOnlySpan<byte> rgba, int width, int height, int pitch)
    {
        if(width <= 0 || height <= 0 || pitch < width * 4 || rgba.Length < (long)pitch * (height - 1) + width * 4)
            return false;
        for(int y = 0; y < height; y++)
        {
            var row = rgba.Slice(y * pitch, width * 4);
            for(int i = 0; i < row.Length; i += 4)
                if(row[i + 1] != 0 || row[i + 2] != 0)
                    return false;
        }
        return true;
    }

    /// <summary>Turns a single-channel picture's RGBA copy back into an opaque gray picture, in place.</summary>
    public static void ExpandSingleChannel(Span<byte> rgba, int width, int height, int pitch, SingleChannelSource kind)
    {
        if(kind == SingleChannelSource.None)
            return;
        for(int y = 0; y < height; y++)
        {
            var row = rgba.Slice(y * pitch, width * 4);
            for(int i = 0; i < row.Length; i += 4)
            {
                byte v = kind == SingleChannelSource.Red ? row[i] : row[i + 3];
                row[i] = v; row[i + 1] = v; row[i + 2] = v; row[i + 3] = 255;
            }
        }
    }

    // Where the picture lands inside the square, leaving a one-pixel black frame so the edge never smears.
    public static (int X, int Y, int Width, int Height) Fit(int sourceWidth, int sourceHeight, int size, bool keepProportions)
    {
        int inner = size - 2;
        if(!keepProportions)
            return (1, 1, inner, inner);

        double scale = (double)inner / Math.Max(sourceWidth, sourceHeight);
        int w = Math.Clamp((int)Math.Round(sourceWidth * scale), 1, inner);
        int h = Math.Clamp((int)Math.Round(sourceHeight * scale), 1, inner);
        return (1 + (inner - w) / 2, 1 + (inner - h) / 2, w, h);
    }

    /// <param name="rgba">R8G8B8A8 pixels, <paramref name="pitch"/> bytes per row.</param>
    public static byte[] Build(ReadOnlySpan<byte> rgba, int width, int height, int pitch, LightTextureImageOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if(Array.IndexOf(Sizes, options.Size) < 0)
            throw new ArgumentException("Texture size must be 256, 512 or 1024.", nameof(options));
        if(width < 1 || height < 1 || width > MaxSourceDimension || height > MaxSourceDimension)
            throw new ArgumentException($"Pictures must be between 1 and {MaxSourceDimension} pixels on each side.");
        if(pitch < width * 4 || (long)pitch * (height - 1) + width * 4L > rgba.Length)
            throw new ArgumentException("The picture data is shorter than its size says.");

        int size = options.Size;
        var (ox, oy, fw, fh) = Fit(width, height, size, options.KeepProportions);
        var picture = Resample(rgba, width, height, pitch, fw, fh);

        // Level 0 as premultiplied RGB over black; transparent parts count as black.
        var level = new float[size * size * 3];
        for(int y = 0; y < fh; y++)
        {
            for(int x = 0; x < fw; x++)
            {
                int s = (y * fw + x) * 3;
                float r = picture[s], g = picture[s + 1], b = picture[s + 2];
                if(options.Grayscale)
                    r = g = b = 0.2126f * r + 0.7152f * g + 0.0722f * b;
                if(options.Invert)
                { r = 255f - r; g = 255f - g; b = 255f - b; }
                int d = ((oy + y) * size + ox + x) * 3;
                level[d] = r; level[d + 1] = g; level[d + 2] = b;
            }
        }

        int mips = MipCount(size);
        long total = HeaderSize;
        for(int i = 0, s = size; i < mips; i++, s = Math.Max(1, s >> 1))
            total += (long)s * s * 4;

        var file = new byte[total];
        WriteHeader(file, size, mips);

        int offset = HeaderSize, current = size;
        for(int i = 0; i < mips; i++)
        {
            WriteLevel(file.AsSpan(offset), level, current);
            offset += current * current * 4;
            if(current > 1)
            {
                level = HalfSize(level, current);
                current >>= 1;
            }
        }

        return file;
    }

    private static void WriteHeader(Span<byte> file, int size, int mips)
    {
        BinaryPrimitives.WriteUInt32LittleEndian(file[0..], TextureType2D);
        BinaryPrimitives.WriteUInt32LittleEndian(file[4..], FormatB8G8R8A8);
        BinaryPrimitives.WriteUInt16LittleEndian(file[8..], (ushort)size);
        BinaryPrimitives.WriteUInt16LittleEndian(file[10..], (ushort)size);
        BinaryPrimitives.WriteUInt16LittleEndian(file[12..], 1);
        file[14] = (byte)mips;
        file[15] = 0;
        for(int i = 0; i < 3; i++) // same LOD table as the game's own light textures
            BinaryPrimitives.WriteUInt32LittleEndian(file[(16 + i * 4)..], (uint)Math.Min(i, mips - 1));

        uint surface = HeaderSize;
        for(int i = 0, s = size; i < mips; i++, s = Math.Max(1, s >> 1))
        {
            BinaryPrimitives.WriteUInt32LittleEndian(file[(28 + i * 4)..], surface);
            surface += (uint)(s * s * 4);
        }
    }

    private static void WriteLevel(Span<byte> target, float[] level, int size)
    {
        for(int y = 0; y < size; y++)
        {
            for(int x = 0; x < size; x++)
            {
                int s = (y * size + x) * 3, d = (y * size + x) * 4;
                bool edge = x == 0 || y == 0 || x == size - 1 || y == size - 1;
                target[d] = edge && size > 2 ? (byte)0 : ToByte(level[s + 2]);
                target[d + 1] = edge && size > 2 ? (byte)0 : ToByte(level[s + 1]);
                target[d + 2] = edge && size > 2 ? (byte)0 : ToByte(level[s]);
                target[d + 3] = 255;
            }
        }
    }

    private static byte ToByte(float v) => (byte)Math.Clamp((int)MathF.Round(v), 0, 255);

    private static float[] HalfSize(float[] level, int size)
    {
        int half = size >> 1;
        var result = new float[half * half * 3];
        for(int y = 0; y < half; y++)
            for(int x = 0; x < half; x++)
                for(int c = 0; c < 3; c++)
                {
                    int a = ((2 * y) * size + 2 * x) * 3 + c, b = ((2 * y + 1) * size + 2 * x) * 3 + c;
                    result[(y * half + x) * 3 + c] = (level[a] + level[a + 3] + level[b] + level[b + 3]) * 0.25f;
                }
        return result;
    }

    // Separable resampling: area average when shrinking, linear when enlarging. Colour is premultiplied by alpha.
    private static float[] Resample(ReadOnlySpan<byte> rgba, int width, int height, int pitch, int targetWidth, int targetHeight)
    {
        var columns = Weights(width, targetWidth);
        var rows = Weights(height, targetHeight);

        var horizontal = new float[height * targetWidth * 3];
        for(int y = 0; y < height; y++)
        {
            var row = rgba.Slice(y * pitch, width * 4);
            for(int x = 0; x < targetWidth; x++)
            {
                float r = 0, g = 0, b = 0;
                foreach(var (index, weight) in columns[x])
                {
                    int p = index * 4;
                    float a = row[p + 3] / 255f * weight;
                    r += row[p] * a; g += row[p + 1] * a; b += row[p + 2] * a;
                }
                int d = (y * targetWidth + x) * 3;
                horizontal[d] = r; horizontal[d + 1] = g; horizontal[d + 2] = b;
            }
        }

        var result = new float[targetWidth * targetHeight * 3];
        for(int y = 0; y < targetHeight; y++)
            foreach(var (index, weight) in rows[y])
                for(int x = 0; x < targetWidth * 3; x++)
                    result[y * targetWidth * 3 + x] += horizontal[index * targetWidth * 3 + x] * weight;

        return result;
    }

    private static List<(int Index, float Weight)>[] Weights(int source, int target)
    {
        var result = new List<(int, float)>[target];
        double scale = (double)source / target;
        for(int i = 0; i < target; i++)
        {
            var list = new List<(int, float)>();
            if(scale >= 1)
            {
                double start = i * scale, end = (i + 1) * scale;
                for(int j = (int)Math.Floor(start); j < Math.Min(source, (int)Math.Ceiling(end)); j++)
                {
                    double overlap = Math.Min(end, j + 1) - Math.Max(start, j);
                    if(overlap > 0)
                        list.Add((j, (float)(overlap / scale)));
                }
            }
            else
            {
                double centre = (i + 0.5) * scale - 0.5;
                int j0 = (int)Math.Floor(centre);
                float t = (float)(centre - j0);
                list.Add((Math.Clamp(j0, 0, source - 1), 1 - t));
                list.Add((Math.Clamp(j0 + 1, 0, source - 1), t));
            }
            result[i] = list;
        }
        return result;
    }
}
