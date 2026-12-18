// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-17: one Glasswork host for the whole plugin. UIManager opens and closes its frame.
using Brio.Config;
using Brio.UI.Theming;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Glasswork;
using Glasswork.Backend;
using Glasswork.Dalamud;
using Glasswork.Glass;
using System;

namespace Brio.UI;

public static class GlassUi
{
    // Glasswork keeps its material mapping internal; this is its Frosted blur depth.
    private const int FrostedBlurLevels = 4;

    private static GlassworkHost? _host;
    private static (string Theme, string Glass, float? Tint)? _applied;
    private static bool _glassChosen;

    public static Look Look { get; private set; } = GlassThemes.Create(GlassThemes.DefaultKey)!;

    /// <summary>True while a Glasswork look is chosen, whether or not it is drawn as glass.</summary>
    public static bool IsGlassTheme => _glassChosen;

    /// <summary>True when Brio's windows leave their background to <see cref="DrawWindowGlass"/>.</summary>
    public static bool DrawsWindows => _host != null && _glassChosen && Look.PanelMaterial.IsGlass && !Look.IncreaseContrast
        && BrioStyle.EnableStyle && BrioStyle.EnableColor && ConfigurationService.Instance.Configuration.Appearance.EnableBlur;

    /// <summary>Applies the configured theme to Brio's controls and Glasswork's. Cheap when nothing changed.</summary>
    public static void Apply(AppearanceConfiguration appearance)
    {
        var wanted = (appearance.Theme, appearance.GlassLook ?? "", appearance.GlassTint);
        if(_applied == wanted)
            return;
        _applied = wanted;

        var glass = GlassThemes.Create(appearance.GlassLook, appearance.GlassTint);
        _glassChosen = glass != null;
        if(glass != null)
        {
            Look = glass;
            ThemeManager.CurrentTheme = GlassThemes.ToBrio(glass);
        }
        else
        {
            ThemeManager.SetThemeByName(appearance.Theme);
            Look = GlassThemes.FromBrio(ThemeManager.CurrentTheme);
        }

        if(_host != null)
            _host.Look = Look;
    }

    public static void Start(IDalamudPluginInterface pluginInterface, IPluginLog log)
    {
        _host = new GlassworkHost(pluginInterface, log) { Look = Look };
        _host.Inspector.Hotkey = ImGuiKey.None; // a developer overlay; its shortcut should not surprise anyone in GPose
    }

    public static void BeginFrame() => _host?.BeginFrame();
    public static void EndFrame() => _host?.EndFrame();

    /// <summary>Call only after the draw handler is unsubscribed.</summary>
    public static void Stop()
    {
        _host?.Dispose();
        _host = null;
        _applied = null;
    }

    /// <summary>The look's glass behind the current window, under its title bar, scrollbar and border.</summary>
    public static void DrawWindowGlass()
    {
        if(_host == null || ImGuiP.GetCurrentWindowRead().Flags.HasFlag(ImGuiWindowFlags.Popup))
            return; // popups keep a solid background: menus are read at a glance

        var material = WindowMaterial(Look, ImGuiHelpers.GlobalScale);
        _host.Glass.DrawWindowBackground(in material, ImGui.GetStyle().WindowRounding);
    }

    public static GlassMaterial WindowMaterial(Look look, float scale)
    {
        var panel = look.PanelMaterial;
        var material = GlassMaterial.ForAppearance(look.IsLight, panel.Kind == MaterialKind.ClearGlass);
        if(panel.TintAmount > 0f)
        {
            material.Tint = panel.Tint with { A = 1f };
            material.TintAmount = Math.Clamp(panel.TintAmount, 0f, 1f);
        }

        material = material.WithAmount(panel.Amount ?? look.GlassAmount);
        if(panel.Kind == MaterialKind.Frosted)
        {
            material.Frost = 1f;
            material.BlurLevels = FrostedBlurLevels;
        }

        var intensity = MathF.Max(0f, panel.Intensity);
        material.Bezel *= intensity;
        material.Depth *= intensity;
        material.Dispersion *= intensity;
        return material.WithStyle(in look.Glass).Scaled(scale);
    }
}
