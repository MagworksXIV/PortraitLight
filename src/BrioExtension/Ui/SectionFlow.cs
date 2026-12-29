// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-18: wraps a window's sections into more columns as the window gets wider.
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using PortraitLight.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Brio.PortraitLight;

/// <param name="Key">Names the kind of section, so its height is remembered between selections.</param>
public readonly record struct FlowSection(string Key, Action Draw);

/// <summary>
/// One column draws exactly like plain ImGui. With more, sections stay in the column they were given until the
/// column count or the set of sections changes, so opening or closing one never moves another to a different column.
/// </summary>
/// <param name="inOrder">Keep the sections in their order, down one column and then the next, instead of giving each the shortest column.</param>
public sealed class SectionFlow(float minimumWidth = 320, bool inOrder = false)
{
    private const int MaximumColumns = 6;

    private readonly Dictionary<string, float> _heights = [];
    private string _layoutKey = "";
    private int[] _columns = [];
    private bool _settled;

    /// <param name="key">What the sections belong to. A new key lays them out again.</param>
    /// <param name="lead">Always drawn first, at the top of the first column, which then keeps its width.</param>
    public void Draw(string key, IReadOnlyList<FlowSection> sections, Action? lead = null, string? emptyHint = null)
    {
        float gap = ImGui.GetStyle().ItemSpacing.X * 2;
        int fit = ColumnFlow.Count(StableWidth(), minimumWidth * ImGuiHelpers.GlobalScale, gap, MaximumColumns);

        // The first column keeps its share of the window whatever is selected; the others share the rest.
        int columns = lead is null ? Math.Min(fit, Math.Max(1, sections.Count)) : Math.Min(fit, 1 + Math.Max(1, sections.Count));
        if(columns == 1)
        {
            lead?.Invoke();
            foreach(var section in sections)
                Measure(section);
            return;
        }

        Place(key, sections, columns, lead is not null);

        // Contents keep the ids they have in a single column, so open sections and popups survive a resize.
        uint id = ImGui.GetID(""u8);
        ImGui.PushStyleVar(ImGuiStyleVar.CellPadding, new Vector2(gap / 2, 0));
        bool open = ImGui.BeginTable($"###section_flow_{fit}_{columns}", columns, ImGuiTableFlags.SizingStretchProp | ImGuiTableFlags.NoSavedSettings | ImGuiTableFlags.NoPadOuterX);
        ImGui.PopStyleVar();
        if(!open)
            return;

        try
        {
            float first = lead is null ? 1f / columns : 1f / fit;
            for(int c = 0; c < columns; c++)
                ImGui.TableSetupColumn($"###{c}", ImGuiTableColumnFlags.WidthStretch, c == 0 ? first : (1 - first) / (columns - 1));
            ImGui.TableNextRow();
            ImGuiP.PushOverrideID(id);
            try
            {
                for(int c = 0; c < columns; c++)
                {
                    ImGui.TableSetColumnIndex(c);
                    if(c == 0 && lead is not null)
                    {
                        float top = ImGui.GetCursorPosY();
                        lead();
                        _heights[LeadKey] = ImGui.GetCursorPosY() - top;
                    }
                    if(c == 1 && sections.Count == 0 && emptyHint is not null)
                    {
                        ImGui.PushStyleColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled));
                        ImGui.TextWrapped(emptyHint);
                        ImGui.PopStyleColor();
                    }
                    for(int i = 0; i < sections.Count; i++)
                    {
                        if(_columns[i] != c)
                            continue;
                        // A group gives the section its own extent; otherwise cards grow to the tallest column.
                        ImGui.BeginGroup();
                        try { Measure(sections[i]); }
                        finally { ImGui.EndGroup(); }
                    }
                }
            }
            finally
            {
                ImGui.PopID();
            }
        }
        finally
        {
            ImGui.EndTable();
        }
    }

    private const string LeadKey = "\0lead";

    // Assumes the scrollbar is there, or wrapping could hide it, unwrap again and flicker.
    private static float StableWidth()
    {
        var style = ImGui.GetStyle();
        return ImGui.GetWindowWidth() - style.WindowPadding.X * 2 - style.ScrollbarSize;
    }

    private void Measure(FlowSection section)
    {
        float top = ImGui.GetCursorPosY();
        section.Draw();
        _heights[section.Key] = ImGui.GetCursorPosY() - top;
    }

    private void Place(string key, IReadOnlyList<FlowSection> sections, int columns, bool hasLead)
    {
        string layout = $"{key}|{columns}|{string.Join('|', sections.Select(s => s.Key))}";
        if(layout == _layoutKey && _settled)
            return;

        _layoutKey = layout;
        _settled = sections.All(s => _heights.ContainsKey(s.Key)) && (!hasLead || _heights.ContainsKey(LeadKey));
        float guess = 120 * ImGuiHelpers.GlobalScale;
        if(inOrder && !hasLead)
        {
            _columns = ColumnFlow.InOrder([.. sections.Select(s => _heights.GetValueOrDefault(s.Key, guess))], columns);
            return;
        }
        _columns = ColumnFlow.Place(hasLead ? _heights.GetValueOrDefault(LeadKey, guess * 3) : 0,
            [.. sections.Select(s => _heights.GetValueOrDefault(s.Key, guess))], columns);
    }
}
