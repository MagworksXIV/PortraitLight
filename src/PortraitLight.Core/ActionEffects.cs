// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-19: the effects a spell or ability uses, in a form people can pick from.
// Where they are listed in the game's data follows VFXEditor's action browser (MIT, (c) 2021 Michael Kaminsky).
using System.Buffers.Binary;
using System.Text;

namespace PortraitLight.Core;

/// <param name="Start">Seconds after the action begins.</param>
public readonly record struct EffectPart(string Label, string Path, float Start = 0, bool IsCasting = false);

/// <param name="Jobs">The job abbreviations that can use it, or a category such as "All Classes".</param>
public sealed record ActionEffect(string Name, uint Icon, string Jobs, bool IsPlayer, EffectPart[] Parts)
{
    /// <summary>Everything the action shows once it goes off, played together. Null when that is a single effect.</summary>
    public string? Whole { get; } = Parts.Count(p => !p.IsCasting) > 1
        ? EffectGroup.Write(Parts.Where(p => !p.IsCasting).Select(p => new TimedEffect(p.Path, p.Start)))
        : null;

    public bool IsFor(string job) => Jobs.Split(' ').Contains(job, StringComparer.OrdinalIgnoreCase);

    public bool Matches(string search) => Name.Contains(search, StringComparison.OrdinalIgnoreCase)
        || Parts.Any(p => p.Path.Contains(search, StringComparison.OrdinalIgnoreCase));
}

public static class ActionEffects
{
    /// <summary>The effect files named in an action's timeline (.tmb), in order and without repeats, and when each starts.</summary>
    public static TimedEffect[] InTimeline(ReadOnlySpan<byte> timeline)
    {
        var names = new Dictionary<int, string>();
        for(int at = 0; ;)
        {
            int dot = timeline[at..].IndexOf(".avfx"u8);
            if(dot < 0) break;
            int end = at + dot, start = end;
            while(start > at && (char.IsAsciiLetterOrDigit((char)timeline[start - 1]) || timeline[start - 1] is (byte)'_' or (byte)'/'))
                start--;
            at = end + 5;
            if(start < end) names[start] = Encoding.ASCII.GetString(timeline[start..at]);
        }

        // Entries point at their file name, counted from just after their own eight-byte header.
        var starts = new Dictionary<int, float>();
        foreach(var entry in new Entries(timeline))
            for(int field = entry.Start + 12; field + 4 <= entry.Start + entry.Length; field += 4)
            {
                long name = entry.Start + 8L + BinaryPrimitives.ReadInt32LittleEndian(timeline[field..]);
                if(name is >= 0 and < int.MaxValue && names.ContainsKey((int)name))
                    starts[(int)name] = starts.TryGetValue((int)name, out var known) ? Math.Min(known, entry.Seconds) : entry.Seconds;
            }

        return [.. names.OrderBy(n => n.Key).Select(n => new TimedEffect(n.Value, starts.GetValueOrDefault(n.Key)))
            .GroupBy(e => e.Path).Select(g => g.MinBy(e => e.Start))];
    }

    /// <summary>When the action's number pops up, which is when its effect on targets starts. Zero if it has none.</summary>
    public static float HitTime(ReadOnlySpan<byte> timeline)
    {
        foreach(var entry in new Entries(timeline))
            if(entry.Kind.SequenceEqual("C011"u8))
                return entry.Seconds;
        return 0;
    }

    private readonly ref struct Entry(ReadOnlySpan<byte> kind, int start, int length, float seconds)
    {
        public readonly ReadOnlySpan<byte> Kind = kind;
        public readonly int Start = start, Length = length;
        public readonly float Seconds = seconds;
    }

    // After a 12-byte header: four letters, the entry's length, its number and its start frame, then its own fields.
    private ref struct Entries(ReadOnlySpan<byte> data)
    {
        private readonly ReadOnlySpan<byte> _data = data;
        private int _start = 12, _length;

        public readonly Entries GetEnumerator() => this;
        public readonly Entry Current => new(_data.Slice(_start, 4), _start, _length, Math.Max((short)0, BinaryPrimitives.ReadInt16LittleEndian(_data[(_start + 10)..])) / EffectFile.FrameRate);

        public bool MoveNext()
        {
            for(_start += _length; _start + 12 <= _data.Length; _start += _length)
            {
                _length = BinaryPrimitives.ReadInt32LittleEndian(_data[(_start + 4)..]);
                if(_length < 8 || _length > _data.Length - _start) return false;
                // Only C entries happen at a moment; the others describe the actor and its tracks.
                if(_length >= 12 && _data[_start] == (byte)'C') return true;
            }
            return false;
        }
    }

    /// <summary>Labels an action's effects: the action itself, then what appears on targets, then casting.</summary>
    public static EffectPart[] Parts(IEnumerable<TimedEffect> cast, IEnumerable<TimedEffect> action, IEnumerable<TimedEffect> hit)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var parts = new List<EffectPart>();
        // The action's own effect matters more than generic ones many actions share.
        Add("Effect", action.OrderBy(e => e.Path.StartsWith("vfx/common/", StringComparison.OrdinalIgnoreCase)));
        Add("Target", hit);
        Add("Casting", cast, true);
        return [.. parts];

        void Add(string label, IEnumerable<TimedEffect> effects, bool casting = false)
        {
            var own = effects.Where(e => !string.IsNullOrWhiteSpace(e.Path) && seen.Add(e.Path)).ToArray();
            for(int i = 0; i < own.Length; i++)
                parts.Add(new(own.Length == 1 ? label : $"{label} {i + 1}", own[i].Path, own[i].Start, casting));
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
