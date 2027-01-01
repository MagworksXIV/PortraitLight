// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2027-01-01: the Frontier themes, one for each kind of place: a colony ship, a forest, caves and so on.
// Plain colors here, so the checks can measure them; Ui/GlassThemes.cs turns them into Glasswork looks.
namespace PortraitLight.Core;

/// <summary>A color from 0 to 1 per channel, with its opacity.</summary>
public readonly record struct Rgba(float R, float G, float B, float A = 1)
{
    public static Rgba Hex(uint rgb, float a = 1) => new(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);
    public Rgba WithAlpha(float a) => this with { A = a };
    public static Rgba Lerp(Rgba x, Rgba y, float t) => new(x.R + (y.R - x.R) * t, x.G + (y.G - x.G) * t, x.B + (y.B - x.B) * t, x.A + (y.A - x.A) * t);
    /// <summary>This color blended over an opaque one by its opacity, as a draw list blends it. The result is opaque.</summary>
    public Rgba Over(Rgba behind)
    {
        float a = Math.Clamp(A, 0, 1);
        return new(R * a + behind.R * (1 - a), G * a + behind.G * (1 - a), B * a + behind.B * (1 - a));
    }
    static float Linear(float c) => c <= .04045f ? c / 12.92f : MathF.Pow((c + .055f) / 1.055f, 2.4f);
    public float Luminance => .2126f * Linear(R) + .7152f * Linear(G) + .0722f * Linear(B);
    /// <summary>The WCAG 2 contrast ratio, 1 to 21.</summary>
    public static float Contrast(Rgba x, Rgba y)
    {
        float a = x.Luminance, b = y.Luminance;
        return a > b ? (a + .05f) / (b + .05f) : (b + .05f) / (a + .05f);
    }
}

/// <summary>
/// One theme: the window behind, the cards on it and the inputs, the frame lines, the accent, the text and the links,
/// as 0xRRGGBB. Everything else is worked out from these.
/// </summary>
public sealed record ZoneLook(string Key, string Name, bool Light, uint Background, uint Card, uint Input, uint Frame,
    uint Accent, uint Label, uint Link, string About);

/// <summary>Every color a Glasswork look needs.</summary>
public sealed record ZoneTokens(Rgba Background, Rgba Card, Rgba Input, Rgba Label, Rgba SecondaryLabel, Rgba TertiaryLabel,
    Rgba Accent, Rgba OnAccent, Rgba Link, Rgba Destructive, Rgba Success, Rgba Warning, Rgba Info, Rgba FocusRing,
    Rgba ToggleOn, Rgba ToggleOff, Rgba Fill, Rgba SecondaryFill, Rgba Separator, Rgba Border, Rgba Shadow);

/// <summary>A pair of colors one over the other, how far apart they are, and how far apart they must be.</summary>
public readonly record struct ZoneContrast(string Pair, float Ratio, float Required)
{
    public bool Passes => Ratio >= Required;
}

public static class ZoneLooks
{
    public const string Family = "Frontier";
    /// <summary>Theme keys start with this, so they never meet a Glasswork look's name.</summary>
    public const string KeyPrefix = "frontier-";
    /// <summary>How see-through the cards are: the glass shows the game behind.</summary>
    public const float CardOpacity = .88f;

    public static readonly ZoneLook[] All =
    [
        new("frontier-city", "Frontier City", false, 0x0B1630, 0x12224A, 0x0A1228, 0x3FA9E0, 0x4FD3FF, 0xEAF6FF, 0x8FD8FF,
            "Deep navy glass with cyan frames, like the consoles of a colony ship."),
        new("frontier-forest", "Frontier Forest", false, 0x0C1A12, 0x13271A, 0x0A150E, 0x4F8F4A, 0x9BE06A, 0xEEF6E6, 0xB6E89A,
            "Deep green glass and leaf green, like sunlight through tall trees."),
        new("frontier-caves", "Frontier Caves", false, 0x1C0E0A, 0x2A1510, 0x160A07, 0xA8502A, 0xFF8A3D, 0xFBEDE4, 0xFFB58A,
            "Dark rock and a glowing orange, like lava in a cave."),
        new("frontier-mines", "Frontier Mines", false, 0x10161A, 0x182228, 0x0C1114, 0x3C8C88, 0x3FE0C5, 0xE6F2F0, 0x8CEBDD,
            "Gunmetal and teal signal lights, like a mine run by machines."),
        new("frontier-ruins", "Frontier Ruins", false, 0x150A18, 0x221027, 0x100713, 0x7E2E6A, 0xE8508A, 0xF5E8F2, 0xF29CC0,
            "Shadowed violet and a crimson glow, like ancient ruins far below."),
        new("frontier-temple", "Frontier Temple", true, 0xE8E4DA, 0xF4F1EA, 0xDCD6C8, 0x9C8A5C, 0x2B7A86, 0x2A2720, 0x1F5F8A,
            "Pale marble, gold trim and teal, like a temple in the sun."),
        new("frontier-spaceship", "Frontier Spaceship", false, 0x121519, 0x1B2027, 0x0D1014, 0x5A6E8C, 0x6FB2FF, 0xECEFF4, 0x9CC8FF,
            "Brushed steel and blue running lights, like a ship's corridors."),
        new("frontier-jungle", "Frontier Jungle", false, 0x0A1A17, 0x10271F, 0x07140F, 0x2E8A5E, 0xFFB547, 0xEAF7EE, 0xFFD08A,
            "Dense teal green and a flash of orange, like flowers in a jungle."),
        new("frontier-mountain", "Frontier Mountain", false, 0x141B24, 0x1D2733, 0x0F151C, 0x7C93AD, 0xA9D6FF, 0xF2F6FA, 0xC4E2FF,
            "Cold slate and snow blue, like a high mountain pass."),
        new("frontier-seaside", "Frontier Seaside", true, 0xF2EAD7, 0xFBF6EA, 0xE6DCC4, 0x7DB7C9, 0x1B7FA8, 0x24313A, 0x145E84,
            "Warm sand and ocean blue, like a sunny shore."),
        new("frontier-seabed", "Frontier Seabed", false, 0x04141C, 0x08202B, 0x030E14, 0x1E7F8A, 0x48F2E3, 0xE4FAFA, 0x9AF5EE,
            "Deep-sea navy and a glowing aqua, like lights on the ocean floor."),
        new("frontier-tower", "Frontier Tower", false, 0x140C0E, 0x211316, 0x0F0809, 0x8A2F33, 0xFF5A5A, 0xF8EAEA, 0xFF9C9C,
            "Dark steel and red alert lights, like a control tower on lockdown."),
        new("frontier-crater", "Frontier Crater", false, 0x1C120C, 0x2A1C13, 0x150D08, 0x9C6A3E, 0xE8A25C, 0xF8EEE4, 0xF3C590,
            "Dusty red earth and sandstone, like the floor of a great crater."),
        new("frontier-desert", "Frontier Desert", false, 0x1A160C, 0x272113, 0x130F07, 0x9A8444, 0x42D3C3, 0xF8F2E0, 0x8FE6DA,
            "Dark ochre and turquoise, like an oasis in a desert deep underground."),
    ];

    public static ZoneLook? Find(string? key) => key is null ? null : Array.Find(All, x => string.Equals(x.Key, key, StringComparison.OrdinalIgnoreCase));

    // The status colors: red, green, amber and blue, one set for dark themes and one for light ones.
    static readonly uint[] DarkStatus = [0xFF7A6E, 0x8FD16A, 0xF0B54A, 0x7FC4FF];
    static readonly uint[] LightStatus = [0xB8322C, 0x3A7D1E, 0x94600E, 0x2A63A3];

    /// <summary>Every color of the theme. Secondary and tertiary text are the text blended toward the window.</summary>
    public static ZoneTokens Tokens(ZoneLook z)
    {
        var bg = Rgba.Hex(z.Background); var label = Rgba.Hex(z.Label); var accent = Rgba.Hex(z.Accent); var frame = Rgba.Hex(z.Frame);
        var onAccent = Rgba.Contrast(Rgba.Hex(0xFFFFFF), accent) >= Rgba.Contrast(Rgba.Hex(0x101010), accent) ? Rgba.Hex(0xFFFFFF) : Rgba.Hex(0x101010);
        var status = z.Light ? LightStatus : DarkStatus;
        return new(bg, Rgba.Hex(z.Card, CardOpacity), Rgba.Hex(z.Input), label,
            Rgba.Lerp(label, bg, z.Light ? .16f : .2f), Rgba.Lerp(label, bg, z.Light ? .34f : .42f),
            accent, onAccent, Rgba.Hex(z.Link),
            Rgba.Hex(status[0]), Rgba.Hex(status[1]), Rgba.Hex(status[2]), Rgba.Hex(status[3]),
            accent.WithAlpha(.9f), accent, frame.WithAlpha(.55f), frame.WithAlpha(.35f), frame.WithAlpha(.18f), frame.WithAlpha(.75f), frame,
            Rgba.Hex(0x000000, z.Light ? .22f : .5f));
    }

    /// <summary>
    /// The pairs Glasswork's own audit (LookAudit) measures, with its bars: text 4.5:1 and tertiary text 3:1 on the
    /// window, the cards and the inputs; 3:1 for the ink on the accent, the statuses, the focus ring and the switch.
    /// </summary>
    public static ZoneContrast[] Audit(ZoneTokens t)
    {
        var bg = t.Background.WithAlpha(1); var card = t.Card.Over(bg); var input = t.Input.Over(card);
        var list = new List<ZoneContrast>();
        void Add(string pair, Rgba ink, Rgba behind, float need) => list.Add(new(pair, Rgba.Contrast(ink.Over(behind), behind), need));
        foreach(var (name, behind) in new[] { ("window", bg), ("card", card), ("input", input) })
        {
            Add("text on " + name, t.Label, behind, 4.5f);
            Add("secondary text on " + name, t.SecondaryLabel, behind, 4.5f);
            Add("tertiary text on " + name, t.TertiaryLabel, behind, 3);
        }
        Add("ink on the accent", t.OnAccent, t.Accent.Over(bg), 3);
        Add("links", t.Link, bg, 4.5f);
        Add("red", t.Destructive, bg, 3); Add("green", t.Success, bg, 3); Add("amber", t.Warning, bg, 3); Add("blue", t.Info, bg, 3);
        Add("focus ring", t.FocusRing, bg, 3); Add("switch on", t.ToggleOn, bg, 3);
        return [.. list];
    }
}
