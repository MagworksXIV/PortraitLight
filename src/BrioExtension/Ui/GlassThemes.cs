// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-17: turns Glasswork looks into Brio themes and Brio themes into Glasswork looks,
// so Brio's own ImGui controls and the Glasswork controls always share one set of colors.
using Glasswork;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Brio.UI.Theming;

public static class GlassThemes
{
    public const string DefaultKey = "eorzea";

    /// <summary>Every Glasswork look, Eorzea first. The key is what the configuration stores.</summary>
    public static IReadOnlyList<(string Key, string Label)> Options { get; } = BuildOptions();

    private static (string, string)[] BuildOptions() => Look.BuiltInNames.ToArray()
        .OrderBy(key => key.StartsWith(DefaultKey, StringComparison.Ordinal) ? 0 : 1)
        .Select(key => (key, Look.TryFromName(key, out var look) ? look.Name : key))
        .ToArray();

    /// <summary>A look sized for Brio's narrow windows, or null when the key is empty or unknown.</summary>
    public static Look? Create(string? key, float? tint = null)
    {
        if(string.IsNullOrEmpty(key) || !Look.TryFromName(key, out var look))
            return null;

        if(tint is float amount && float.IsFinite(amount))
        {
            amount = Math.Clamp(amount, 0f, 1f);
            look.GlassAmount = amount;
            if(look.PanelMaterial.TintAmount > 0f)
                look.PanelMaterial = look.PanelMaterial with { TintAmount = amount };
        }

        return Compact(look);
    }

    // Glasswork's defaults are sized for wide settings pages; Brio's main window is a narrow tool palette.
    private static Look Compact(Look look)
    {
        look.RowHeight = 38f;
        look.MinHit = 30f;
        look.ControlHeight = 30f;
        look.ControlHeightSmall = 24f;
        look.ControlHeightLarge = 38f;
        look.SliderThumbSize = MathF.Min(look.SliderThumbSize, 18f);
        look.SwitchSize = new(38f, 22f);
        look.SpaceLarge = 12f;
        look.SpaceMedium = 10f;
        look.RadiusLarge = MathF.Min(look.RadiusLarge, 14f);
        look.RadiusExtraLarge = MathF.Min(look.RadiusExtraLarge, 16f);
        return look;
    }

    /// <summary>The look for Glasswork controls while one of Brio's classic themes is chosen: same colors, no glass.</summary>
    public static Look FromBrio(Theme theme)
    {
        var background = Color.FromAbgr(theme.Window.WindowBg).WithAlpha(1f);
        var label = Color.FromAbgr(theme.Text.Text).WithAlpha(1f);
        var accent = Color.FromAbgr(theme.Accent.AccentColor).WithAlpha(1f);
        bool light = background.RelativeLuminance > .35f;
        var look = light ? Look.NeutralLight() : Look.NeutralDark();
        look.Name = theme.Name;
        look.Accent = look.ToggleOn = look.Link = accent;
        look.OnAccent = Color.ContrastRatio(Color.White, accent) >= Color.ContrastRatio(Color.Black, accent) ? Color.White : Color.Black;
        look.FocusRing = accent.WithAlpha(.85f);
        look.Label = label;
        look.SecondaryLabel = Color.Lerp(label, background, .28f);
        look.TertiaryLabel = Color.Lerp(label, background, .5f);
        look.Background = background;
        look.SecondaryBackground = Color.Lerp(background, label, .05f);
        look.TertiaryBackground = Color.Lerp(background, label, .10f);
        look.Separator = Color.Lerp(background, label, .22f);
        return Compact(look);
    }

    /// <summary>Brio's theme for a look.</summary>
    public static Theme ToBrio(Look look)
    {
        uint U(Color color) => color.ToAbgr();
        var accent = look.Accent;
        // Brio writes its normal text color on accent-filled buttons, so the fill must stay readable under it.
        var fill = AccentFill(look);
        var clear = Color.Transparent;
        var raised = look.TertiaryBackground;

        return new Theme
        {
            Name = look.Name,
            Accent = new ThemeAccent
            {
                AccentColor = U(fill),
                AccentColorLight = U(accent),
                AccentColorStrong = U(fill),
                AccentColorDim = U(fill.WithAlpha(.6f)),
                AccentCheckMark = U(accent),
                AccentButtonHovered = U(fill.WithAlpha(.75f)),
                AccentTabActive = U(fill),
                AccentTabUnfocusedActive = U(fill.WithAlpha(.75f)),
            },
            Text = new ThemeText
            {
                Text = U(look.Label),
                TextDisabled = U(Over(look.SecondaryLabel, look.Background)),
                TextSelectedBg = U(accent.WithAlpha(.35f)),
            },
            Window = new ThemeWindow
            {
                WindowBg = U(look.Background.WithAlpha(1f)),
                ChildBg = U(look.SecondaryBackground.WithAlpha(.32f)),
                PopupBg = U(look.Background.WithAlpha(1f)),
                Border = U(look.Separator),
                BorderShadow = U(clear),
                TitleBg = U(look.SecondaryBackground.WithAlpha(.55f)),
                TitleBgActive = U(look.SecondaryBackground.WithAlpha(.80f)),
                TitleBgCollapsed = U(look.SecondaryBackground.WithAlpha(.92f)),
                MenuBarBg = U(look.SecondaryBackground.WithAlpha(.6f)),
            },
            Frame = new ThemeFrame
            {
                FrameBg = U(raised.WithAlpha(.80f)),
                FrameBgHovered = U(Color.Lerp(raised, look.Label, .10f).WithAlpha(.90f)),
                FrameBgActive = U(Color.Lerp(raised, look.Label, .16f).WithAlpha(.95f)),
            },
            Scrollbar = new ThemeScrollbar
            {
                ScrollbarBg = U(clear),
                ScrollbarGrab = U(look.Fill),
                ScrollbarGrabHovered = U(look.TertiaryLabel),
                ScrollbarGrabActive = U(look.SecondaryLabel),
            },
            Slider = new ThemeSlider { SliderGrab = U(fill), SliderGrabActive = U(look.IsLight ? fill.Lighten(.12f) : fill.Darken(.12f)) },
            Button = new ThemeButton
            {
                Button = U(look.Fill),
                ButtonHovered = U(accent.WithAlpha(.30f)),
                ButtonActive = U(accent.WithAlpha(.45f)),
            },
            Header = new ThemeHeader
            {
                Header = U(look.Fill),
                HeaderHovered = U(accent.WithAlpha(.28f)),
                HeaderActive = U(accent.WithAlpha(.40f)),
            },
            Separator = new ThemeSeparator
            {
                Separator = U(look.Separator),
                SeparatorHovered = U(accent.WithAlpha(.7f)),
                SeparatorActive = U(accent),
            },
            Tab = new ThemeTab
            {
                Tab = U(look.SecondaryFill),
                TabHovered = U(accent.WithAlpha(.40f)),
                TabActive = U(fill),
                TabUnfocused = U(look.SecondaryFill),
                TabUnfocusedActive = U(fill.WithAlpha(.75f)),
            },
            Docking = new ThemeDocking { DockingPreview = U(accent.WithAlpha(.5f)), DockingEmptyBg = U(look.Background.WithAlpha(1f)) },
            Table = new ThemeTable
            {
                TableHeaderBg = U(look.Fill),
                TableBorderStrong = U(look.Separator),
                TableBorderLight = U(look.Separator.MultiplyAlpha(.6f)),
                TableRowBg = U(clear),
                TableRowBgAlt = U(look.Label.WithAlpha(.04f)),
            },
            Misc = new ThemeMisc
            {
                ResizeGrip = U(look.Fill),
                ResizeGripHovered = U(accent.WithAlpha(.6f)),
                ResizeGripActive = U(accent),
                PlotLines = U(accent),
                DragDropTarget = U(accent),
                NavHighlight = U(look.FocusRing),
                NavWindowingDimBg = U(Color.Black.WithAlpha(.35f)),
                NavWindowingHighlight = U(look.Label.WithAlpha(.7f)),
            },
        };
    }

    /// <summary>The accent, moved away from the label color until text on it clears 4.5:1.</summary>
    public static Color AccentFill(Look look)
    {
        var fill = look.Accent.WithAlpha(1f);
        for(int i = 0; i < 24 && Color.ContrastRatio(look.Label.WithAlpha(1f), fill) < 4.6f; i++)
            fill = look.IsLight ? fill.Lighten(.07f) : fill.Darken(.07f);
        return fill;
    }

    private static Color Over(Color top, Color bottom) => Color.Lerp(bottom.WithAlpha(1f), top.WithAlpha(1f), top.A);
}
