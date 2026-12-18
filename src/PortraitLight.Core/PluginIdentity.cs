// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light installer identity, 2026-12-14.
using System.Text.Json;

namespace PortraitLight.Core;

/// <summary>The installer identity of this fork. It must match the assembly, manifest and feed names.</summary>
public static class PluginIdentity
{
    public const string InternalName = "PortraitLight";
    public const string Release = "0.4.0-rc12";
    public const string RepositoryUrl = "https://github.com/MagworksXIV/PortraitLight";
    public const string IssuesUrl = RepositoryUrl + "/issues";

    /// <summary>Internal name shared by official Brio and by Portrait Light development builds before 0.4.0.</summary>
    public const string BrioInternalName = "Brio";

    /// <summary>Both builds install the same native hooks, commands and IPC names, so only one may be loaded.</summary>
    public static bool Conflicts(string? internalName, bool isLoaded) =>
        isLoaded && string.Equals(internalName, BrioInternalName, StringComparison.OrdinalIgnoreCase);

    /// <summary>Where builds that used the Brio identity stored Portrait Light presets.</summary>
    public static string? LegacyPresetDirectory(string configDirectory)
    {
        var parent = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(configDirectory)));
        return parent == null ? null : Path.Combine(parent, BrioInternalName, "PortraitLight", "presets");
    }
}

public static class PresetImport
{
    const long MaximumBytes = 64 * 1024;
    public readonly record struct Result(int Copied, int AlreadyPresent, int Rejected);

    /// <summary>Copies valid presets that do not exist yet. Never changes the source or overwrites a preset.</summary>
    public static Result CopyMissing(string? source, string destination)
    {
        int copied = 0, present = 0, rejected = 0;
        if(source == null || !Directory.Exists(source)) return default;
        Directory.CreateDirectory(destination);
        foreach(var file in Directory.GetFiles(source, "*.json").Order())
        {
            var target = Path.Combine(destination, Path.GetFileName(file));
            if(File.Exists(target)) { present++; continue; }
            try
            {
                if(new FileInfo(file).Length > MaximumBytes) { rejected++; continue; }
                var settings = JsonSerializer.Deserialize<Settings>(File.ReadAllText(file));
                if(settings == null) { rejected++; continue; }
                settings.Validate();
                File.Copy(file, target, overwrite: false);
                // A read-only source must not leave a preset that cannot be edited later.
                File.SetAttributes(target, FileAttributes.Normal);
                copied++;
            }
            catch(Exception ex) when(ex is JsonException or ArgumentException or IOException or UnauthorizedAccessException) { rejected++; }
        }
        return new(copied, present, rejected);
    }
}
