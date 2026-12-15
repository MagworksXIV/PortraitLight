using System;
using System.Collections.Generic;
using System.IO;

namespace PortraitLight.Core;

public sealed record LightTextureEntry(string Name, string Path);

// Projected light textures ("gobos"): game paths only, so saved scenes never carry local folders.
public static class LightTextures
{
    public static string? Normalize(string? path)
    {
        if(string.IsNullOrWhiteSpace(path))
            return null;

        var clean = path.Trim().Replace('\\', '/');
        if(clean.StartsWith('|'))
        {
            var end = clean.IndexOf('|', 1);
            if(end < 0)
                return null;
            clean = clean[(end + 1)..];
        }

        clean = clean.ToLowerInvariant();
        if(clean.Length > 255 || clean.Contains(':') || clean.StartsWith('/') || clean.Contains("..")
            || !clean.EndsWith(".tex", StringComparison.Ordinal) || !clean.Contains('/')
            || clean.IndexOfAny(['\0', '\r', '\n', '|']) >= 0)
            return null;

        return clean;
    }

    // Reads "path,name" lines after a two-column header; skips malformed rows.
    public static IEnumerable<LightTextureEntry> Parse(TextReader reader)
    {
        var header = reader.ReadLine();
        if(header is null || header.Split(',').Length != 2)
            yield break;

        string? line;
        while((line = reader.ReadLine()) is not null)
        {
            var split = line.Split(',');
            if(split.Length != 2)
                continue;

            var path = Normalize(split[0]);
            var name = split[1].Trim();
            if(path is null || name.Length == 0)
                continue;

            yield return new LightTextureEntry(name, path);
        }
    }
}
