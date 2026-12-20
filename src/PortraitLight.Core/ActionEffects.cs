// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-19: the effects a spell or ability uses, in a form people can pick from.
// Where they are listed in the game's data follows VFXEditor's action browser (MIT, (c) 2021 Michael Kaminsky).
using System.Text;

namespace PortraitLight.Core;

public readonly record struct EffectPart(string Label, string Path);

/// <param name="Jobs">The job abbreviations that can use it, or a category such as "All Classes".</param>
public sealed record ActionEffect(string Name, uint Icon, string Jobs, bool IsPlayer, EffectPart[] Parts)
{
    public bool IsFor(string job) => Jobs.Split(' ').Contains(job, StringComparer.OrdinalIgnoreCase);

    public bool Matches(string search) => Name.Contains(search, StringComparison.OrdinalIgnoreCase)
        || Parts.Any(p => p.Path.Contains(search, StringComparison.OrdinalIgnoreCase));
}

public static class ActionEffects
{
    /// <summary>The effect files named in an action's timeline (.tmb), in order and without repeats.</summary>
    public static string[] InTimeline(ReadOnlySpan<byte> timeline)
    {
        var found = new List<string>();
        for(int at = 0; ;)
        {
            int dot = timeline[at..].IndexOf(".avfx"u8);
            if(dot < 0) return [.. found];
            int end = at + dot, start = end;
            while(start > at && (char.IsAsciiLetterOrDigit((char)timeline[start - 1]) || timeline[start - 1] is (byte)'_' or (byte)'/'))
                start--;
            at = end + 5;
            if(start == end) continue;
            var path = Encoding.ASCII.GetString(timeline[start..at]);
            if(!found.Contains(path)) found.Add(path);
        }
    }

    /// <summary>Labels an action's effects: the action itself, then what appears on targets, then casting.</summary>
    public static EffectPart[] Parts(IEnumerable<string> cast, IEnumerable<string> action, IEnumerable<string> hit)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var parts = new List<EffectPart>();
        // The action's own effect matters more than generic ones many actions share.
        Add("Effect", action.OrderBy(p => p.StartsWith("vfx/common/", StringComparison.OrdinalIgnoreCase)));
        Add("Target", hit);
        Add("Casting", cast);
        return [.. parts];

        void Add(string label, IEnumerable<string> paths)
        {
            var own = paths.Where(p => !string.IsNullOrWhiteSpace(p) && seen.Add(p)).ToArray();
            for(int i = 0; i < own.Length; i++)
                parts.Add(new(own.Length == 1 ? label : $"{label} {i + 1}", own[i]));
        }
    }

    public const string PvP = " (PvP)";

    /// <summary>Sorts by name and drops actions that offer nothing new over another with the same name.</summary>
    public static ActionEffect[] Tidy(IEnumerable<ActionEffect> actions) => [.. actions
        // The game marks unfinished, untranslated entries with a dot in front.
        .Where(a => a.Parts.Length > 0 && !string.IsNullOrWhiteSpace(a.Name) && a.Name[0] != '\u25CF')
        .GroupBy(BaseName, StringComparer.OrdinalIgnoreCase)
        .SelectMany(Distinct)
        .OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase)];

    private static string BaseName(ActionEffect action)
        => action.Name.EndsWith(PvP, StringComparison.Ordinal) ? action.Name[..^PvP.Length] : action.Name;

    private static IEnumerable<ActionEffect> Distinct(IEnumerable<ActionEffect> sameName)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var action in sameName
            .OrderByDescending(a => a.IsPlayer)
            .ThenByDescending(a => a.Jobs.Length > 0)
            .ThenBy(a => a.Name.Length)
            .ThenByDescending(a => a.Parts.Length))
        {
            int before = seen.Count;
            seen.UnionWith(action.Parts.Select(p => p.Path));
            if(seen.Count > before)
                yield return action;
        }
    }
}
