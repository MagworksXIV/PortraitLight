// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-19: pick a spell or ability by name and place one of its effects.
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using PortraitLight.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Brio.PortraitLight;

public interface IActionEffectHost
{
    void DrawIcon(uint icon, float size);
    /// <summary>The part's path names a whole group when the action is placed at once.</summary>
    void Place(ActionEffect action, EffectPart part);
    bool IsFavorite(string path);
    void ToggleFavorite(ActionEffect action, EffectPart part);
}

/// <param name="jobs">Abbreviation and name of each job, in the order to offer them.</param>
public sealed class ActionEffectList(IActionEffectHost host, IReadOnlyList<ActionEffect> actions, IReadOnlyList<(string Short, string Name)> jobs)
{
    public const string AllLabel = "All";

    private readonly int _playerCount = actions.Count(a => a.IsPlayer);
    private List<ActionEffect>? _shown;
    private string _search = "";
    private string _job = "";
    private bool _others;

    public string Search { get => _search; set { _search = value; _shown = null; } }

    public void Draw()
    {
        float scale = ImGuiHelpers.GlobalScale, space = ImGui.GetStyle().ItemSpacing.X;
        float width = ImGui.GetContentRegionAvail().X, jobWidth = MathF.Min(180 * scale, width * .4f);

        ImGui.SetNextItemWidth(width - jobWidth - space);
        if(ImGui.InputTextWithHint("###action_vfx_search", "Search spells and abilities...", ref _search, 128))
            _shown = null;

        ImGui.SameLine();
        ImGui.SetNextItemWidth(jobWidth);
        if(ImGui.BeginCombo("###action_vfx_job", _job.Length == 0 ? "All jobs" : jobs.First(j => j.Short == _job).Name))
        {
            if(ImGui.Selectable("All jobs", _job.Length == 0)) SetJob("");
            foreach(var (abbreviation, name) in jobs)
                if(ImGui.Selectable($"{name}###{abbreviation}", _job == abbreviation)) SetJob(abbreviation);
            ImGui.EndCombo();
        }

        if(actions.Count > _playerCount && ImGui.Checkbox("Enemies, items and other actions", ref _others))
            _shown = null;

        _shown ??= [.. actions.Where(a => (_others || a.IsPlayer) && (_job.Length == 0 || a.IsFor(_job)) && (_search.Length == 0 || a.Matches(_search.Trim())))];

        ImGui.PushTextWrapPos(0);
        ImGui.TextDisabled($"{_shown.Count:N0} actions. All places everything the action shows as one object that repeats together. Or place a single effect. They appear at your character.");
        ImGui.PopTextWrapPos();

        if(ImGui.BeginChild("###action_vfx_list", new Vector2(0, 0), true))
        {
            if(_shown.Count == 0)
                ImGui.TextUnformatted("No actions match.");
            else
                DrawRows(_shown);
        }
        ImGui.EndChild();
    }

    private void SetJob(string job)
    {
        _job = job;
        _shown = null;
    }

    private unsafe void DrawRows(List<ActionEffect> rows)
    {
        float icon = MathF.Max(ImGui.GetFrameHeight(), 28 * ImGuiHelpers.GlobalScale), space = ImGui.GetStyle().ItemSpacing.X;
        var clipper = new ImGuiListClipperPtr(ImGuiNative.ImGuiListClipper());
        clipper.Begin(rows.Count, icon + ImGui.GetStyle().ItemSpacing.Y);
        while(clipper.Step())
            for(int r = clipper.DisplayStart; r < clipper.DisplayEnd; r++)
            {
                ImGui.PushID(r);
                DrawRow(rows[r], icon, space);
                ImGui.PopID();
            }
        clipper.End();
        clipper.Destroy();
    }

    private void DrawRow(ActionEffect action, float icon, float space)
    {
        var origin = ImGui.GetCursorPos();
        float width = ImGui.GetContentRegionAvail().X, buttonY = origin.Y + (icon - ImGui.GetFrameHeight()) / 2;

        // Buttons take at most the right 60%; the ones that do not fit go into a menu.
        float more = ButtonWidth("..."), all = action.Whole is null ? 0 : ButtonWidth(AllLabel) + space, room = width * .6f - all, used = 0;
        int fit = 0;
        for(; fit < action.Parts.Length; fit++)
        {
            float next = used + ButtonWidth(action.Parts[fit].Label) + (fit > 0 ? space : 0);
            if(next + (fit + 1 < action.Parts.Length ? space + more : 0) > room && fit > 0) break;
            used = next;
        }
        bool overflow = fit < action.Parts.Length;
        if(overflow) used += space + more;
        used += all;

        host.DrawIcon(action.Icon, icon);

        float textX = origin.X + icon + space, textRoom = width - icon - used - space * 2;
        ImGui.SetCursorPos(new Vector2(textX, origin.Y + (icon - ImGui.GetTextLineHeight()) / 2));
        var corner = ImGui.GetCursorScreenPos();
        ImGui.PushClipRect(corner, corner + new Vector2(MathF.Max(1, textRoom), ImGui.GetTextLineHeightWithSpacing()), true);
        ImGui.TextUnformatted(action.Name);
        bool hovered = ImGui.IsItemHovered();
        if(action.Jobs.Length is > 0 and <= 12)
        {
            ImGui.SameLine();
            ImGui.TextDisabled(action.Jobs);
        }
        ImGui.PopClipRect();
        if(hovered)
            ImGui.SetTooltip(action.Jobs.Length > 0 ? $"{action.Name}\n{action.Jobs}" : action.Name);

        ImGui.SetCursorPos(new Vector2(origin.X + width - used, buttonY));
        if(action.Whole is { } whole)
        {
            ImGui.PushStyleColor(ImGuiCol.Button, ImGui.GetColorU32(ImGuiCol.ButtonActive));
            var everything = new EffectPart(AllLabel, whole);
            if(ImGui.Button($"{AllLabel}###all"))
                host.Place(action, everything);
            ImGui.PopStyleColor();
            if(ImGui.IsItemHovered())
                ImGui.SetTooltip($"Places as one object:\n{string.Join('\n', action.Parts.Where(p => !p.IsCasting).Select(p => p.Label))}");
            DrawMenu("menu_all", action, everything);
            ImGui.SameLine();
        }
        for(int i = 0; i < fit; i++)
        {
            if(i > 0) ImGui.SameLine();
            var part = action.Parts[i];
            if(ImGui.Button($"{part.Label}###part{i}"))
                host.Place(action, part);
            Tooltip(part);
            DrawMenu($"menu{i}", action, part);
        }

        if(overflow)
        {
            ImGui.SameLine();
            if(ImGui.Button("...###more"))
                ImGui.OpenPopup("more_parts");
            if(ImGui.BeginPopup("more_parts"))
            {
                foreach(var part in action.Parts.Skip(fit))
                {
                    if(ImGui.Selectable(part.Label))
                        host.Place(action, part);
                    Tooltip(part);
                }
                ImGui.EndPopup();
            }
        }

        // Every row is the same height, whatever was drawn in it.
        ImGui.SetCursorPos(origin);
        ImGui.Dummy(new Vector2(width, icon));
    }

    private void Tooltip(EffectPart part)
    {
        if(ImGui.IsItemHovered())
            ImGui.SetTooltip(host.IsFavorite(part.Path) ? $"Favorite\n{part.Path}" : part.Path);
    }

    private void DrawMenu(string id, ActionEffect action, EffectPart part)
    {
        if(!ImGui.BeginPopupContextItem(id))
            return;
        if(ImGui.MenuItem(host.IsFavorite(part.Path) ? "Remove Favorite" : "Add Favorite"))
            host.ToggleFavorite(action, part);
        if(ImGui.MenuItem("Copy Path"))
            ImGui.SetClipboardText(part.Path);
        ImGui.EndPopup();
    }

    private static float ButtonWidth(string label) => ImGui.CalcTextSize(label).X + ImGui.GetStyle().FramePadding.X * 2;
}
