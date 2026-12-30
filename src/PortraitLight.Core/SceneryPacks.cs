// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-26: backgrounds from a folder on the user's own computer. See docs/SCENERY-PACKS.md.
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace PortraitLight.Core;

/// <summary>One line of a scenery recipe. Sizes are in meters, as the model is before it is scaled.</summary>
/// <param name="Do">wall, picture, floor, plants, pair, one or bulbs.</param>
/// <param name="Use">Models of the pack, or groups of the game itself. A wall repeats them outward from its middle.</param>
public sealed record SceneryItem(string Do, string[] Use, string Name)
{
    /// <summary>Width of one piece without its overlap, its height, where it starts, and how high the surface of a floor is.</summary>
    public float Step { get; init; } = 4;
    public float Height { get; init; } = 4;
    public float Bottom { get; init; }
    public float Top { get; init; }
    public float Scale { get; init; } = 1;
    public float Smallest { get; init; } = .7f;
    /// <summary>Toward the camera from the wall, up from the ground, and how far a plant stands behind the wall.</summary>
    public float Front { get; init; }
    public float Up { get; init; }
    public float Behind { get; init; }
    /// <summary>Share of half the picture's width; for a picture, how far its middle moves aside.</summary>
    public float Aside { get; init; }
    /// <summary>1 keeps the top of a picture that is cut off, 0 keeps the bottom.</summary>
    public float High { get; init; } = .5f;
    public float Shift { get; init; }
    public float Most { get; init; } = 3;
    public float Turn { get; init; }
    /// <summary>How far the piece moves along its own width, before it is turned, so one piece can join another
    /// (a dinosaur's body behind its head). The second of a pair moves the mirrored way.</summary>
    public float Along { get; init; }
    /// <summary>The model faces to the side instead of toward the camera, so the second of a pair is turned to mirror
    /// it across the middle (180 minus the turn) instead of the other way round.</summary>
    public bool Sideways { get; init; }
}
public sealed record SceneryGlow(float Front, float Up, int Count, float Strength);

/// <summary>What a pack's scenery.json says. Everything it can name is either a file next to it or part of the game.</summary>
public sealed record SceneryPack(string Id, string Name, BackdropSet[] Sets)
{
    public const string Prefix = "bgcommon/portraitlight/scenery/", IndexName = "scenery.json";
    public const int MaximumSets = 64, MaximumItems = 24, MaximumFiles = 4096;
    public const long MaximumIndexBytes = 1 << 20;
    private static readonly string[] Actions = ["wall", "picture", "floor", "plants", "pair", "one", "bulbs"];
    private static readonly Regex Id_ = new("^[a-z0-9][a-z0-9_]{0,39}$", RegexOptions.CultureInvariant);
    private static readonly Regex File_ = new(@"^[a-z0-9][a-z0-9_]{0,79}\.(mdl|mtrl|tex)$", RegexOptions.CultureInvariant);
    private static readonly Regex Game = new(@"^bg(common)?/[a-z0-9_/]{1,160}\.sgb$", RegexOptions.CultureInvariant);

    public static bool IsPackPath(string? path) => path is not null && path.StartsWith(Prefix, StringComparison.Ordinal);
    public static bool IsPackId(string name) => Id_.IsMatch(name);
    /// <summary>The path the game loads a file of the pack under, or null when it is not a file the game could use.</summary>
    public static string? GamePath(string pack, string file) => Id_.IsMatch(pack) && File_.IsMatch(file) ? Prefix + pack + "/" + file : null;
    public static bool IsModel(string path) => path.EndsWith(".mdl", StringComparison.Ordinal);

    /// <summary>Reads a recipe. Throws <see cref="FormatException"/> with a reason a person can act on.</summary>
    /// <param name="folder">The name of its folder, which is its id unless the recipe has an "id" of its own.</param>
    public static SceneryPack Read(string folder, string json, IReadOnlySet<string> files)
    {
        try
        {
            using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip, MaxDepth = 8 });
            var root = doc.RootElement;
            var id = root.TryGetProperty("id", out _) ? Text(root, "id", 40) : folder;
            if(!Id_.IsMatch(id)) throw new FormatException("its id, or else its folder name, may only have small letters, numbers and _");
            var name = Text(root, "name", 40);
            var sets = List(root, "sets", MaximumSets).Select(x => Set(id, x, files)).ToArray();
            if(sets.Length == 0) throw new FormatException("it has no sets");
            if(sets.Select(x => x.Name).Distinct().Count() != sets.Length) throw new FormatException("two sets have the same name");
            return new(id, name, sets);
        }
        catch(Exception ex) when(ex is JsonException or InvalidOperationException or OverflowException) { throw new FormatException("scenery.json is not written correctly: " + ex.Message); }
    }

    private static BackdropSet Set(string pack, JsonElement x, IReadOnlySet<string> files)
    {
        var name = Text(x, "name", 40);
        var items = List(x, "items", MaximumItems).Select(i => Item(pack, name, i, files)).ToArray();
        if(items.Length == 0) throw new FormatException($"{name} has no items");
        SceneryGlow? glow = null;
        if(x.TryGetProperty("glow", out var g))
            glow = new(Number(g, "front", 1.4f, -10, 10), Number(g, "up", 2.3f, 0, 10), (int)Number(g, "count", 3, 0, 5), Number(g, "strength", .5f, 0, 3));
        return new(name, Text(x, "about", 160), null, Color(x, "left"), Color(x, "right")) { Items = items, Glows = glow };
    }

    private static SceneryItem Item(string pack, string set, JsonElement x, IReadOnlySet<string> files)
    {
        var what = Text(x, "do", 10);
        if(!Actions.Contains(what)) throw new FormatException($"{set}: \"{what}\" is not something to do");
        var use = what == "bulbs" ? [] : List(x, "use", 8).Select(u => u.GetString() ?? "").Select(u =>
            Game.IsMatch(u) ? u : files.Contains(u + ".mdl") && GamePath(pack, u + ".mdl") is { } path ? path : throw new FormatException($"{set}: the model \"{(u.Length > 60 ? u[..60] : u)}\" is missing")).ToArray();
        if(use.Length == 0 && what != "bulbs") throw new FormatException($"{set}: nothing to use for \"{what}\"");
        return new(what, use, what == "bulbs" ? "String lights" : Text(x, "name", 40))
        {
            Step = Number(x, "step", 4, .2f, 60), Height = Number(x, "height", 4, .2f, 60), Bottom = Number(x, "bottom", 0, -30, 30), Top = Number(x, "top", 0, 0, 10),
            Scale = Number(x, "scale", 1, .05f, 5), Smallest = Number(x, "smallest", .7f, .1f, 3), Front = Number(x, "front", 0, -10, 10),
            Up = Number(x, "up", 0, -10, 10), Behind = Number(x, "behind", 0, -5, 20), Aside = Number(x, "aside", 0, -2, 2),
            High = Number(x, "high", .5f, 0, 1), Shift = Number(x, "shift", 0, -1, 1), Most = Number(x, "most", 3, .5f, 10), Turn = Number(x, "turn", 0, -180, 180),
            Along = Number(x, "along", 0, -10, 10), Sideways = Flag(x, "sideways")
        };
    }

    private static IEnumerable<JsonElement> List(JsonElement x, string name, int most) =>
        !x.TryGetProperty(name, out var list) ? [] : list.GetArrayLength() <= most ? list.EnumerateArray() : throw new FormatException($"\"{name}\" has more than {most} entries");
    private static string Text(JsonElement x, string name, int most)
    {
        var text = x.TryGetProperty(name, out var v) ? v.GetString()?.Trim() : null;
        if(string.IsNullOrEmpty(text) || text.Length > most || text.Any(char.IsControl)) throw new FormatException($"\"{name}\" is missing or longer than {most} letters");
        return text;
    }
    private static float Number(JsonElement x, string name, float usual, float low, float high)
    {
        if(!x.TryGetProperty(name, out var v)) return usual;
        float value = v.GetSingle();
        return value >= low && value <= high ? value : throw new FormatException(string.Create(CultureInfo.InvariantCulture, $"\"{name}\" has to be from {low} to {high}"));
    }
    private static bool Flag(JsonElement x, string name) =>
        !x.TryGetProperty(name, out var v) ? false : v.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => throw new FormatException($"\"{name}\" has to be true or false"),
        };
    private static uint Color(JsonElement x, string name)
    {
        var text = Text(x, name, 7);
        return text.Length == 7 && text[0] == '#' && uint.TryParse(text.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var rgb) ? rgb
            : throw new FormatException($"\"{name}\" has to be a color such as #FFB347");
    }
}
