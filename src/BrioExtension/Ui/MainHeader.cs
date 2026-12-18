// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-17: the top row of Brio's main window.
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Glasswork.Backend;

namespace Brio.UI;

public enum MainTab { Scene, PortraitLight }
public enum MainHeaderAction { None, Information, Settings }

public static class MainHeader
{
    private static readonly string[] Tabs = ["Scene", "Portrait Light"];

    public static MainHeaderAction Draw(ref MainTab tab)
    {
        var action = MainHeaderAction.None;
        float gap = ImGui.GetStyle().ItemSpacing.X;
        float button = Frame.Look.ControlHeight * Frame.Scale;

        int selected = (int)tab;
        ImGui.SetNextItemWidth(ImGui.GetContentRegionAvail().X - (button + gap) * 2);
        if(Gw.Segmented(ref selected, Tabs))
            tab = (MainTab)selected;

        ImGui.SameLine();
        if(Gw.IconButton(FontAwesomeIcon.InfoCircle.ToIconString(), ButtonStyle.Default, tooltip: "Information & Changelog"u8))
            action = MainHeaderAction.Information;
        ImGui.SameLine();
        if(Gw.IconButton(FontAwesomeIcon.Cog.ToIconString(), ButtonStyle.Default, tooltip: "Settings"u8))
            action = MainHeaderAction.Settings;
        return action;
    }
}
