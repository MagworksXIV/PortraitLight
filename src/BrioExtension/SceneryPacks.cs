// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-26: backgrounds from a folder on the user's own computer. See docs/SCENERY-PACKS.md.
using Brio.IPC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Penumbra.Api.Enums;
using Penumbra.Api.Helpers;
using Penumbra.Api.IpcSubscribers;
using PortraitLight.Core;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Brio.PortraitLight;

/// <summary>
/// Reads the packs in Documents\Portrait Light\Scenery and lets the game load their models through a Penumbra temporary mod that maps
/// made-up game paths (bgcommon/portraitlight/scenery/...) to those files. Nothing leaves the computer.
/// </summary>
public sealed class SceneryPacks : IDisposable
{
    private const string ModTag = "Portrait Light scenery";
    private const int ModPriority = 99, MostTries = 5;

    public static SceneryPacks? Instance { get; private set; }

    private readonly IFramework framework;
    private readonly PenumbraService penumbra;
    private readonly AddTemporaryModAll addMod;
    private readonly RemoveTemporaryModAll removeMod;
    private readonly EventSubscriber penumbraInitialized;
    private volatile SceneryCatalog catalog = SceneryCatalog.BuiltIn;
    private volatile IReadOnlySet<string> registered = new HashSet<string>();
    private volatile string loaded = "", seen = "";
    private volatile bool active, disposed, looking;
    private int tries;
    private DateTime nextLook;

    public SceneryCatalog Catalog => catalog;
    /// <summary>On the framework thread, with what the list was before.</summary>
    public event Action<SceneryCatalog>? Changed;

    public static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Portrait Light", "Scenery");

    public SceneryPacks(IDalamudPluginInterface pluginInterface, IFramework framework, PenumbraService penumbra)
    {
        this.framework = framework;
        this.penumbra = penumbra;
        addMod = new AddTemporaryModAll(pluginInterface);
        removeMod = new RemoveTemporaryModAll(pluginInterface);
        try
        {
            loaded = seen = SceneryFolder.Signature(Folder);
            catalog = SceneryFolder.Scan(Folder);
            Report(catalog);
        }
        catch(Exception ex)
        {
            Brio.Log.Warning(ex, "Could not look for scenery.");
        }
        penumbraInitialized = Initialized.Subscriber(pluginInterface, () => framework.RunOnFrameworkThread(Register));
        framework.RunOnFrameworkThread(Register);
        Instance = this;
    }

    public bool IsRegistered(string path) => registered.Contains(path);

    /// <summary>Framework thread. True when every model of the plan can be loaded now.</summary>
    public bool Ready(BackdropPlan plan)
    {
        var needed = plan.Pieces.Select(x => x.Path).Where(SceneryPack.IsPackPath).Distinct().ToArray();
        if(needed.All(IsRegistered)) return true;
        // Penumbra may have been switched on since.
        Register();
        return needed.All(IsRegistered);
    }

    /// <summary>Called while the panel is on screen. Looks for dropped or removed packs every two seconds, away from the game's thread.</summary>
    public void Watch()
    {
        if(disposed || looking || DateTime.UtcNow < nextLook) return;
        nextLook = DateTime.UtcNow.AddSeconds(2);
        looking = true;
        _ = Task.Run(async () =>
        {
            try
            {
                var now = SceneryFolder.Signature(Folder);
                bool still = now == seen;
                seen = now;
                // Only once nothing has changed between two looks, so a pack is not read while it is being copied.
                if(now == loaded || !still) return;
                var next = SceneryFolder.Scan(Folder);
                if(next.Busy && ++tries < MostTries) return;
                tries = 0;
                await framework.RunOnFrameworkThread(() =>
                {
                    if(disposed) return;
                    var before = catalog;
                    loaded = now;
                    catalog = next;
                    Register();
                    Report(next);
                    Changed?.Invoke(before);
                }).ConfigureAwait(false);
            }
            catch(Exception ex)
            {
                Brio.Log.Warning(ex, "Could not look for new scenery.");
            }
            finally
            {
                looking = false;
            }
        });
    }

    private static void Report(SceneryCatalog x)
    {
        if(x.Files.Count > 0) Brio.Log.Info($"Portrait Light scenery: {x.Sets.Length - Backdrops.Sets.Length} sets, {x.Files.Count} files.");
        if(x.Problem.Length > 0) Brio.Log.Warning("Portrait Light scenery: " + x.Problem);
    }

    // Framework thread. Replaces the one temporary mod.
    private void Register()
    {
        if(disposed) return;
        var files = catalog.Files;
        if(files.Count == 0 && !active) return;
        try
        {
            registered = new HashSet<string>();
            if(!penumbra.IsAvailable)
            {
                active = false;
                return;
            }
            if(active) removeMod.Invoke(ModTag, ModPriority);
            active = false;
            if(files.Count == 0) return;
            var result = addMod.Invoke(ModTag, new Dictionary<string, string>(files), string.Empty, ModPriority);
            if(result != PenumbraApiEc.Success)
            {
                Brio.Log.Warning($"Penumbra refused the scenery: {result}.");
                return;
            }
            active = true;
            registered = new HashSet<string>(files.Keys, StringComparer.Ordinal);
        }
        catch(Exception ex)
        {
            Brio.Log.Warning(ex, "Could not register the scenery with Penumbra.");
            active = false;
        }
    }

    public void Dispose()
    {
        disposed = true;
        penumbraInitialized.Dispose();
        try
        {
            if(active && penumbra.IsAvailable) removeMod.Invoke(ModTag, ModPriority);
        }
        catch(Exception ex)
        {
            Brio.Log.Warning(ex, "Could not remove the scenery mod.");
        }
        active = false;
        registered = new HashSet<string>();
        if(ReferenceEquals(Instance, this)) Instance = null;
    }
}
