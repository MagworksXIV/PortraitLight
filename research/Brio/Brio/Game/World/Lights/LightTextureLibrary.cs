using Brio.Resources;
using PortraitLight.Core;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Brio.Game.World.Lights;

// Portrait Light: named game textures that a spot or flat light can project (a "gobo").
// Resources/Embedded/Data/LightTextures.csv is copied unchanged from Ktisis
// (https://github.com/ktisis-tools/ktisis, GPL-3.0, Ktisis/Data/Library/gobos.csv). See CREDITS.md.
public static class LightTextureLibrary
{
    private static IReadOnlyList<LightTextureEntry>? _entries;

    public static IReadOnlyList<LightTextureEntry> Entries => _entries ??= Load();

    public static string? Normalize(string? path) => LightTextures.Normalize(path);

    public static string DisplayName(string? path)
    {
        if(string.IsNullOrEmpty(path))
            return "None";

        if(LightTextureImage.IsCustomGamePath(path))
            return CustomLightTextureService.Instance?.NameFor(path) ?? "Missing picture";

        var entry = Entries.FirstOrDefault(x => string.Equals(x.Path, path, StringComparison.OrdinalIgnoreCase));
        return entry?.Name ?? Path.GetFileName(path);
    }

    private static IReadOnlyList<LightTextureEntry> Load()
    {
        try
        {
            using var stream = ResourceProvider.Instance.GetRawResourceStream("Data.LightTextures.csv");
            using var reader = new StreamReader(stream);
            return LightTextures.Parse(reader)
                .DistinctBy(x => x.Path)
                .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        catch(Exception ex)
        {
            Brio.Log.Error(ex, "Could not load the light texture list.");
            return [];
        }
    }
}
