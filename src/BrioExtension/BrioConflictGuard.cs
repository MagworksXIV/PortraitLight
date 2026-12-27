// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light modification, 2026-12-14: refuse to run beside official Brio.
using Dalamud.Interface.ImGuiNotification;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using System;
using System.Linq;
using PortraitLight.Core;

namespace Brio.PortraitLight;

/// <summary>
/// Official Brio and this build install the same native hooks, commands and IPC names. Dalamud allows both
/// to be enabled because their internal names differ, so this build has to check for itself.
/// </summary>
public sealed class BrioConflictGuard : IDisposable
{
    private readonly IDalamudPluginInterface pluginInterface;
    private readonly IPluginLog log;
    private readonly INotificationManager notifications;
    private bool warned;

    public BrioConflictGuard(IDalamudPluginInterface pluginInterface, IPluginLog log, INotificationManager notifications)
    {
        this.pluginInterface = pluginInterface;
        this.log = log;
        this.notifications = notifications;
    }

    public bool BrioIsLoaded =>
        pluginInterface.InstalledPlugins.Any(x => PluginIdentity.Conflicts(x.InternalName, x.IsLoaded));

    /// <summary>Call before any hook is created. Throwing here makes Dalamud report a load error.</summary>
    public void ThrowIfBrioIsLoaded()
    {
        if(!BrioIsLoaded) return;
        Notify("Portrait Light was not started because Brio is already loaded. Disable Brio, then enable Portrait Light.");
        throw new InvalidOperationException("Brio is already loaded. Portrait Light contains a modified copy of Brio; disable Brio, then enable Portrait Light.");
    }

    /// <summary>Last check on the framework thread, after both plugins may have loaded in parallel at startup.</summary>
    public bool BlocksStartup()
    {
        if(!BrioIsLoaded) return false;
        log.Error("Portrait Light stayed inactive: Brio finished loading first. Disable one of them and reload.");
        Notify("Portrait Light stayed inactive because Brio is also enabled. Disable one of them, then reload Portrait Light.");
        return true;
    }

    public void WatchForLateConflict() => pluginInterface.ActivePluginsChanged += OnActivePluginsChanged;

    private void OnActivePluginsChanged(IActivePluginsChangedEventArgs args)
    {
        if(!BrioIsLoaded) { warned = false; return; }
        if(warned) return;
        warned = true;
        log.Error("Brio was loaded while Portrait Light is running. Both install the same game hooks; disable one of them.");
        Notify("Brio was enabled while Portrait Light is running. They change the same parts of the game: leave GPose and disable one of them now.");
    }

    public void NotifyFailedStart() => Notify("Portrait Light could not start and has been stopped. This can happen after updating plugins while the game is running. Restart the game to use it.", "Portrait Light did not start");

    private void Notify(string message, string title = "Portrait Light / Brio conflict") => notifications.AddNotification(new Notification
    {
        Title = title,
        Content = message,
        Type = NotificationType.Error,
        InitialDuration = TimeSpan.FromSeconds(30),
        RespectUiHidden = false
    });

    public void Dispose() => pluginInterface.ActivePluginsChanged -= OnActivePluginsChanged;
}
