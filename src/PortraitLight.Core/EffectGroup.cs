// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-20: several game effects that play as one, each starting at its own moment.
// See docs/ACTION-VFX-0.4.0-rc14.md.
using System.Globalization;

namespace PortraitLight.Core;

/// <param name="Start">Seconds after the group starts.</param>
public readonly record struct TimedEffect(string Path, float Start);

/// <summary>
/// Writes a group as one line of text, so it can stand wherever a single game path can: "a.avfx;b.avfx@0.17".
/// A single effect is just its path.
/// </summary>
public static class EffectGroup
{
    public const int MaxEffects = 16;
    private const float MaxStart = 60;

    /// <summary>Earliest first, starting at zero, without repeats.</summary>
    public static TimedEffect[] Arrange(IEnumerable<TimedEffect> effects)
    {
        var ordered = effects.Where(e => !string.IsNullOrWhiteSpace(e.Path))
            .Select(e => e with { Path = e.Path.Trim(), Start = float.IsFinite(e.Start) ? Math.Clamp(e.Start, 0, MaxStart) : 0 })
            .OrderBy(e => e.Start).DistinctBy(e => e.Path.ToLowerInvariant()).Take(MaxEffects).ToArray();
        return [.. ordered.Select(e => e with { Start = e.Start - ordered[0].Start })];
    }

    public static string Write(IEnumerable<TimedEffect> effects)
        => string.Join(';', Arrange(effects).Select(e => e.Start < .005f ? e.Path : $"{e.Path}@{e.Start.ToString("0.##", CultureInfo.InvariantCulture)}"));

    public static TimedEffect[] Read(string? text) => Arrange((text ?? "").Split(';').Select(part =>
    {
        int at = part.LastIndexOf('@');
        return at > 0 && float.TryParse(part[(at + 1)..], NumberStyles.Float, CultureInfo.InvariantCulture, out var start)
            ? new TimedEffect(part[..at], start)
            : new TimedEffect(part, 0);
    }));
}

/// <summary>Keeps a group in step: says which effects start now, and when the whole group starts over.</summary>
public sealed class EffectCycle(IReadOnlyList<float> starts)
{
    private readonly bool[] _started = new bool[starts.Count];

    /// <summary>Seconds into the group, at normal speed.</summary>
    public float Time { get; private set; }

    public bool HasStarted(int effect) => _started[effect];

    public void Restart()
    {
        Time = 0;
        Array.Clear(_started);
    }

    /// <summary>Moves on and returns the effects that start now. Call with zero right after restarting.</summary>
    public List<int> Advance(float seconds)
    {
        Time += float.IsFinite(seconds) ? Math.Max(0, seconds) : 0;
        var due = new List<int>();
        for(int i = 0; i < _started.Length; i++)
            if(!_started[i] && Time >= starts[i])
            {
                _started[i] = true;
                due.Add(i);
            }
        return due;
    }
}
