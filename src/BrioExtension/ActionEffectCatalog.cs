// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-19: reads the effects of every spell and ability from the player's own game data.
using Brio.Resources;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using Lumina.Excel.Sheets;
using PortraitLight.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using ActionRow = Lumina.Excel.Sheets.Action;

namespace Brio.PortraitLight;

public static class ActionEffectCatalog
{
    private const int FreeTrialLevel = 80;
    private static readonly string[] PaidJobs = ["RPR", "SGE", "VPR", "PCT"];

    public static unsafe bool OnFreeTrial => Conditions.Instance()->OnFreeTrial;

    /// <summary>Reads a few thousand small files, so call it away from the game's thread.</summary>
    public static (ActionEffect[] Actions, (string Short, string Name)[] Jobs) Load(IDataManager data, bool freeTrial)
    {
        var timelines = new Dictionary<string, string[]>();
        var actions = new List<ActionEffect>();

        foreach(var row in GameDataProvider.Instance.GetExcelSheet<ActionRow>())
        {
            var name = row.Name.ExtractText();
            if(name.Length == 0)
                continue;

            var jobs = row.ClassJobCategory.ValueNullable?.Name.ExtractText() ?? "";
            // Brio keeps paid content away from free trial accounts. Only player actions say which level they need.
            if(freeTrial && (!row.IsPlayerAction || row.ClassJobLevel > FreeTrialLevel || PaidJobs.Contains(jobs)))
                continue;

            var start = row.AnimationStart.ValueNullable;
            var parts = ActionEffects.Parts(
                [Common(row.VFX.ValueNullable?.VFX.ValueNullable?.Location.ExtractText()), Common(start?.VFX.ValueNullable?.Location.ExtractText()), .. Timeline(start?.Name.ValueNullable?.Key.ExtractText())],
                Timeline(row.AnimationEnd.ValueNullable?.Key.ExtractText()),
                Timeline(row.ActionTimelineHit.ValueNullable?.Key.ExtractText()));

            if(parts.Length > 0)
                actions.Add(new(row.IsPvP ? name + ActionEffects.PvP : name, row.Icon, jobs, row.IsPlayerAction, parts));
        }

        var known = actions.Where(a => a.IsPlayer).SelectMany(a => a.Jobs.Split(' ')).ToHashSet();
        (string, string)[] jobList = [.. GameDataProvider.Instance.GetExcelSheet<ClassJob>()
            .Select(j => (Short: j.Abbreviation.ExtractText(), Name: j.NameEnglish.ExtractText(), j.UIPriority))
            .Where(j => j.Short.Length > 0 && known.Contains(j.Short))
            .OrderBy(j => j.UIPriority)
            .Select(j => (j.Short, $"{j.Name} ({j.Short})"))];
        return (ActionEffects.Tidy(actions), jobList);

        static string Common(string? key) => string.IsNullOrEmpty(key) ? "" : $"vfx/common/eff/{key}.avfx";

        string[] Timeline(string? key)
        {
            if(string.IsNullOrEmpty(key) || key.Contains('['))
                return [];
            if(!timelines.TryGetValue(key, out var found))
                timelines[key] = found = data.GetFile($"chara/action/{key}.tmb") is { } file ? ActionEffects.InTimeline(file.Data) : [];
            return found;
        }
    }
}
