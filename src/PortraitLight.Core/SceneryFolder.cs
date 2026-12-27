// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-26: finds the scenery packs that were dropped into the scenery folder. See docs/SCENERY-PACKS.md.
using System.Security.Cryptography;
using System.Text;

namespace PortraitLight.Core;

/// <param name="Sets">The built-in sets, then those of every pack.</param>
/// <param name="Files">Where the game path of each model, material and texture really is.</param>
/// <param name="Problem">Why something was left out. Empty when all is well.</param>
/// <param name="Busy">A file could not be opened, for example because it is still being copied.</param>
public sealed record SceneryCatalog(BackdropSet[] Sets, string[] Names, IReadOnlyDictionary<string, string> Files, string Problem, bool Busy)
{
    public static readonly SceneryCatalog BuiltIn = new(Backdrops.Sets, [.. Backdrops.Sets.Select(x => x.Name)], new Dictionary<string, string>(), "", false);
}

public static class SceneryFolder
{
    public const int MaximumPacks = 32;
    private const int MaximumWatched = 20000;
    // A pack may sit inside another folder, which is what unzipping often leaves behind.
    private static readonly EnumerationOptions Deep = new() { RecurseSubdirectories = true, MaxRecursionDepth = 4, IgnoreInaccessible = true };

    /// <summary>Changes whenever a file in the folder is added, removed or written.</summary>
    public static string Signature(string root)
    {
        var folder = new DirectoryInfo(root);
        if(!folder.Exists) return "";
        var text = new StringBuilder();
        foreach(var file in folder.EnumerateFiles("*", Deep).Take(MaximumWatched).OrderBy(x => x.FullName, StringComparer.Ordinal))
            text.Append(file.FullName).Append('|').Append(file.Length).Append('|').Append(file.LastWriteTimeUtc.Ticks).Append('\n');
        return text.Length == 0 ? "" : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())));
    }

    public static SceneryCatalog Scan(string root)
    {
        var folder = new DirectoryInfo(root);
        if(!folder.Exists) return SceneryCatalog.BuiltIn;
        var sets = new List<BackdropSet>(Backdrops.Sets);
        var files = new Dictionary<string, string>(StringComparer.Ordinal);
        var problems = new List<string>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        bool busy = false;
        foreach(var index in folder.EnumerateFiles(SceneryPack.IndexName, Deep).OrderBy(x => x.FullName, StringComparer.Ordinal).Take(MaximumPacks))
        {
            var place = index.Directory!;
            try
            {
                if(index.Length > SceneryPack.MaximumIndexBytes) throw new FormatException("scenery.json is too large");
                var found = place.EnumerateFiles().Take(SceneryPack.MaximumFiles).ToArray();
                var pack = SceneryPack.Read(place.Name, File.ReadAllText(index.FullName), found.Select(x => x.Name).ToHashSet(StringComparer.Ordinal));
                if(!ids.Add(pack.Id)) throw new FormatException("the same scenery is already there in another folder");
                foreach(var file in found)
                    if(SceneryPack.GamePath(pack.Id, file.Name) is { } path)
                        files[path] = file.FullName;
                sets.AddRange(pack.Sets.Select(x => x with { Name = $"{pack.Name}: {x.Name}" }));
            }
            catch(FormatException ex) { problems.Add($"{place.Name}: {ex.Message}."); }
            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException)
            {
                busy = true;
                problems.Add($"{place.Name}: Windows would not open the files.");
            }
        }
        foreach(var zip in folder.EnumerateFiles("*.zip").Take(3))
            problems.Add($"{zip.Name}: unzip it first.");
        // Every entry in the list needs its own name.
        BackdropSet[] all = [.. sets.DistinctBy(x => x.Name)];
        return new(all, [.. all.Select(x => x.Name)], files, string.Join(' ', problems), busy);
    }
}
