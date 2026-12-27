// Portrait Light modified version: source-integrated lighting and release notices.
// Modification dates: 2026-10-23 through 2026-12-14. See NOTICE.md; upstream notices retained.
using Brio.Config;
using Brio.Core;
using Brio.Entities;
using Brio.Files;
using Brio.Game.Actor;
using Brio.Game.Camera;
using Brio.Game.Chat;
using Brio.Game.Core;
using Brio.Game.Cutscene;
using Brio.Game.GPose;
using Brio.Game.Input;
using Brio.Game.Posing;
using Brio.Game.World;
using Brio.Game.World.Lights;
using Brio.Game.WorldObjects;
using Brio.Input;
using Brio.IPC;
using Brio.IPC.API;
using Brio.Library;
using Brio.Library.Sources;
using Brio.MCDF.Game.FileCache;
using Brio.MCDF.Game.Services;
using Brio.Resources;
using Brio.Services;
using Brio.Services.Models;
using Brio.Services.Timeline;
using Brio.UI;
using Brio.UI.Controls.Editors;
using Brio.UI.Modals;
using Brio.UI.Windows;
using Brio.UI.Windows.Specialized;
using Brio.Web;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Reflection;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using static Brio.Core.Win32;
using PluginIdentity = global::PortraitLight.Core.PluginIdentity;

namespace Brio;

public class Brio(IDalamudPluginInterface pluginInterface) : IAsyncDalamudPlugin
{
    public const int MajorAPIVersion = 3;
    public const int MinorAPIVersion = 0;

    public const string Name = "BRIO";

    private readonly IDalamudPluginInterface _pluginInterface = pluginInterface;
    private static ServiceProvider? _services = null;
    private global::Brio.PortraitLight.BrioConflictGuard? _conflictGuard;

    public static IPluginLog Log { get; private set; } = null!;
    public static IFramework Framework { get; private set; } = null!;
    public static IDataManager DataManager { get; private set; } = null!;
    public static INotificationManager NotificationManager { get; private set; } = null!;

    private DiagnosticTracker _perfTracker = new("ServiceStartup", logInterval: 1, slowFrameThresholdMs: 1, slowFrameCooldownFrames: 1, []);

    public Task LoadAsync(CancellationToken cancellationToken)
    {
        return Task.Run(() =>
        {
            var stopwatch = new Stopwatch();
            stopwatch.Start();

            // Setup dalamud services
            var dalamudServices = new DalamudPluginService(_pluginInterface);
            Log = dalamudServices.Log;
            Framework = dalamudServices.Framework;
            DataManager = dalamudServices.DataManager;
            NotificationManager = dalamudServices.NotificationManager;

            try
            {
                Log.Info($"Starting {Name}...");
                Log.Info($"Portrait Light {PluginIdentity.Release}: unofficial modified Brio build");

                // Must run before any service creates a native hook.
                _conflictGuard = new(_pluginInterface, Log, NotificationManager);
                _conflictGuard.ThrowIfBrioIsLoaded();

                using(Diagnostics.MeasureTime(ref _perfTracker.Trace, logOnDispose: true, logLabel: "StartUp"))
                {
                    // Setup plugin services
                    var serviceCollection = SetupServices(dalamudServices);

                    _services = serviceCollection.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });

                    Framework.RunOnTick(() =>
                    {
                        // Portrait Light: a hook that cannot be placed used to end this halfway, with the camera hooks already
                        // running on services that were never set up. The game then crashed on entering GPose.
                        try
                        {
                            if(_services is null)
                                return;

                            if(_conflictGuard.BlocksStartup())
                            {
                                _services.Dispose();
                                _services = null;
                                return;
                            }

                            _conflictGuard.WatchForLateConflict();

                            // Initialize the singletons
                            foreach(var service in serviceCollection)
                            {
                                var trace = new DiagnosticTrace();

                                var tick = Diagnostics.MeasureTime(ref trace, logOnDispose: false, logLabel: service.ServiceType.Name);
                                if(service.Lifetime == ServiceLifetime.Singleton)
                                {
                                    Log.Debug($"Initializing {service.ServiceType}...");
                                    _services.GetRequiredService(service.ServiceType);
                                }
                                tick.Record();

                                try
                                {
                                    _perfTracker.AddTrace($"{service.ServiceType}", ref trace);
                                }
                                catch(Exception) { }
                            }

                            // Setup default entities
                            Log.Debug($"Setting up default entitites...");
                            _services.GetRequiredService<EntityManager>().SetupDefaultEntities();
                            _services.GetRequiredService<EntityActorManager>().Initialize();

                            _services.GetRequiredService<Mediator>().StartAsync(CancellationToken.None);
                            _services.GetRequiredService<SpawnMenu>().Initialize(_services);

                            // Trigger GPose events to ensure the plugin is in the correct state
                            Log.Debug($"Triggering initial GPose state...");
                            _services.GetRequiredService<GPoseService>().TriggerGPoseChange();

                            _perfTracker.Log();
                        }
                        catch(Exception e)
                        {
                            StopAfterFailedStart(e);
                        }

                    }, delayTicks: 2); // TODO: Why do we need to wait several frames for some users?
                }

                Log.Info($"Started {Name} in {stopwatch.ElapsedMilliseconds}ms");
            }
            catch(Exception e)
            {
                Log.Fatal(e, $"Failed to start {Name} in {stopwatch.ElapsedMilliseconds}ms", e);
                throw;
            }
        }, cancellationToken);
    }

    private void StopAfterFailedStart(Exception reason)
    {
        // First of all: every hook that stays behind now passes straight through to the game.
        GPoseService.Shutdown = true;
        Log.Fatal(reason, $"{Name} could not finish starting and was stopped. Restart the game to use it.");
        if(_services is not null)
            DisposeEach(_services, (service, e) => Log.Error(e, $"Error disposing service {service.GetType().FullName}"));
        _services = null;
        _conflictGuard?.NotifyFailedStart();
    }

    // The provider's own Dispose stops at the first service that throws, and half-started ones may well throw. It has no public
    // list of what it made, so that is read from its internals; without it, its own Dispose has to do.
    internal static int DisposeEach(ServiceProvider services, Action<object, Exception> failed)
    {
        const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var scope = typeof(ServiceProvider).GetProperty("Root", any)?.GetValue(services);
        var made = (scope?.GetType().GetProperty("Disposables", any)?.GetValue(scope) as IEnumerable<object>)?.ToArray();
        if(made is null)
        {
            try { services.Dispose(); }
            catch(Exception e) { failed(services, e); }
            return -1;
        }
        foreach(var service in made.Reverse())
        {
            try { (service as IDisposable)?.Dispose(); }
            catch(Exception e) { failed(service, e); }
        }
        return made.Length;
    }

    public async ValueTask DisposeAsync()
    {
        await Framework.RunOnFrameworkThread(() =>
        {
            _conflictGuard?.Dispose();

            foreach(var service in _services?.GetServices<IDisposable>() ?? [])
            {
                try
                {
                    service.Dispose();

                    Log.Debug($"Disposed service {service.GetType().FullName}");
                }
                catch(Exception ex)
                {
                    Log.Error(ex, $"Error disposing service {service.GetType().FullName}");
                }
            }
            _services?.Dispose();
            _services = null;

            Log.Info($"Disposed {Name}!");
        });

        GC.SuppressFinalize(this);
    }

    private static ServiceCollection SetupServices(DalamudPluginService dalamudServices)
    {
        ServiceCollection serviceCollection = new();

        // Dalamud
        serviceCollection.AddSingleton(dalamudServices.PluginInterface);
        serviceCollection.AddSingleton(dalamudServices.Framework);
        serviceCollection.AddSingleton(dalamudServices.GameInteropProvider);
        serviceCollection.AddSingleton(dalamudServices.ClientState);
        serviceCollection.AddSingleton(dalamudServices.SigScanner);
        serviceCollection.AddSingleton(dalamudServices.ObjectTable);
        serviceCollection.AddSingleton(dalamudServices.DataManager);
        serviceCollection.AddSingleton(dalamudServices.SeStringEvaluator);
        serviceCollection.AddSingleton(dalamudServices.CommandManager);
        serviceCollection.AddSingleton(dalamudServices.ToastGui);
        serviceCollection.AddSingleton(dalamudServices.TargetManager);
        serviceCollection.AddSingleton(dalamudServices.TextureProvider);
        serviceCollection.AddSingleton(dalamudServices.TextureReadbackProvider);
        serviceCollection.AddSingleton(dalamudServices.Log);
        serviceCollection.AddSingleton(dalamudServices.ChatGui);
        serviceCollection.AddSingleton(dalamudServices.KeyState);
        serviceCollection.AddSingleton(dalamudServices.Conditions);
        serviceCollection.AddSingleton(dalamudServices.GameGui);
        serviceCollection.AddSingleton(dalamudServices.GameConfig);
        serviceCollection.AddSingleton(dalamudServices.NotificationManager);

        // Core / Misc
        serviceCollection.AddSingleton<SpawnMenu>();
        serviceCollection.AddSingleton<Mediator>();
        serviceCollection.AddSingleton<DalamudService>();
        serviceCollection.AddSingleton<ConfigurationService>();
        serviceCollection.AddSingleton<ResourceProvider>();
        serviceCollection.AddSingleton<GameDataProvider>();
        serviceCollection.AddSingleton<WelcomeService>();
        serviceCollection.AddSingleton<InputManagerService>();
        serviceCollection.AddSingleton<SceneService>();
        serviceCollection.AddSingleton<ProjectSystem>();
        serviceCollection.AddSingleton<PresetSystem>();
        serviceCollection.AddSingleton<AutoSaveService>();
        serviceCollection.AddSingleton<HistoryService>();
        serviceCollection.AddSingleton<FileCacheService>();
        serviceCollection.AddSingleton<MCDFService>();
        serviceCollection.AddSingleton<TransientResourceService>();
        serviceCollection.AddSingleton<ActorLookAtService>();
        serviceCollection.AddSingleton<CharacterHandlerService>();
        serviceCollection.AddSingleton<CustomLightTextureService>();
        serviceCollection.AddSingleton<LightingService>();
        serviceCollection.AddSingleton<global::Brio.PortraitLight.SceneryPacks>();
        serviceCollection.AddSingleton<global::Brio.PortraitLight.PortraitLightService>();
        serviceCollection.AddSingleton<TimelineIdentification>();
        serviceCollection.AddSingleton<WorldObjectService>();
        serviceCollection.AddSingleton<ReferenceImageService>();
        serviceCollection.AddSingleton<PathMetadataService>();
        serviceCollection.AddSingleton<QuickAccessService>();

        // API & Web
        serviceCollection.AddSingleton<BrioAPIService>();
        serviceCollection.AddSingleton<IPCProviders>();
        serviceCollection.AddSingleton<WebService>();

        serviceCollection.AddSingleton<StateAPI>();
        serviceCollection.AddSingleton<ActorAPI>();
        serviceCollection.AddSingleton<EnvironmentAPI>();
        serviceCollection.AddSingleton<PosingAPI>();
        serviceCollection.AddSingleton<AnimationAPI>();

        // IPC
        serviceCollection.AddSingleton<IPCManager>();
        serviceCollection.AddSingleton<DynamisService>();
        serviceCollection.AddSingleton<PenumbraService>();
        serviceCollection.AddSingleton<GlamourerService>();
        serviceCollection.AddSingleton<CustomizePlusService>();
        serviceCollection.AddSingleton<KtisisService>();

        // Entity
        serviceCollection.AddSingleton<EntityManager>();
        serviceCollection.AddSingleton<EntityActorManager>();

        // Game
        serviceCollection.AddSingleton<TargetService>();
        serviceCollection.AddSingleton<ActorSpawnService>();
        serviceCollection.AddSingleton<ActorRedrawService>();
        serviceCollection.AddSingleton<ActorAppearanceService>();
        serviceCollection.AddSingleton<VFXService>();
        serviceCollection.AddSingleton<SGLService>();
        serviceCollection.AddSingleton<ActionTimelineService>();
        serviceCollection.AddSingleton<GPoseService>();
        serviceCollection.AddSingleton<CommandHandlerService>();
        serviceCollection.AddSingleton<ModelTransformService>();
        serviceCollection.AddSingleton<TimeService>();
        serviceCollection.AddSingleton<EnvironmentService>();
        serviceCollection.AddSingleton<FestivalService>();
        serviceCollection.AddSingleton<WorldRenderingService>();
        serviceCollection.AddSingleton<SkeletonService>();
        serviceCollection.AddSingleton<PosingService>();
        serviceCollection.AddSingleton<IKService>();
        serviceCollection.AddSingleton<CameraService>();
        serviceCollection.AddSingleton<ObjectMonitorService>();
        serviceCollection.AddSingleton<PhysicsService>();
        serviceCollection.AddSingleton<GameInputService>();
        serviceCollection.AddSingleton<VirtualCameraManager>();
        serviceCollection.AddSingleton<CutsceneManager>();
        serviceCollection.AddSingleton<TimelineService>();

        // Library
        serviceCollection.AddSingleton<FileTypeInfoBase, AnamnesisCharaFileInfo>();
        serviceCollection.AddSingleton<FileTypeInfoBase, CMToolPoseFileInfo>();
        serviceCollection.AddSingleton<FileTypeInfoBase, PoseFileInfo>();
        serviceCollection.AddSingleton<FileTypeInfoBase, MareCharacterDataFileInfo>();
        serviceCollection.AddSingleton<FileTypeInfoBase, SceneFileInfo>();
        serviceCollection.AddSingleton<FileService>();

        serviceCollection.AddSingleton<SourceBase, GameDataNpcSource>();
        serviceCollection.AddSingleton<SourceBase, GameDataMountSource>();
        serviceCollection.AddSingleton<SourceBase, GameDataOrnamentSource>();
        serviceCollection.AddSingleton<SourceBase, GameDataCompanionSource>();

        serviceCollection.AddSingleton<LibraryManager>();

        // UI
        serviceCollection.AddSingleton<UIManager>();

        // Modals
        serviceCollection.AddSingleton<ModalManager>();
        serviceCollection.AddSingleton<RenameActorModal>();
        serviceCollection.AddSingleton<ExportSceneModal>();
        serviceCollection.AddSingleton<ImportSceneModal>();
        serviceCollection.AddSingleton<SaveProjectModal>();
        serviceCollection.AddSingleton<MetadataModal>();

        // Windows
        serviceCollection.AddSingleton<MainWindow>();
        serviceCollection.AddSingleton<SettingsWindow>();
        serviceCollection.AddSingleton<ProjectWindow>();
        serviceCollection.AddSingleton<UpdateWindow>();
        serviceCollection.AddSingleton<LibraryWindow>();
        serviceCollection.AddSingleton<ActorAppearanceWindow>();
        serviceCollection.AddSingleton<ActionTimelineWindow>();
        serviceCollection.AddSingleton<PosingOverlayWindow>();
        serviceCollection.AddSingleton<KeyBindPromptWindow>();
        serviceCollection.AddSingleton<PosingOverlayToolbarWindow>();
        serviceCollection.AddSingleton<PosingTransformWindow>();
        serviceCollection.AddSingleton<CameraWindow>();
        serviceCollection.AddSingleton<AutoSaveWindow>();
        serviceCollection.AddSingleton<MCDFWindow>();
        serviceCollection.AddSingleton<PosingGraphicalWindow>();
        serviceCollection.AddSingleton<CatalogWindow>();
        serviceCollection.AddSingleton<LightWindow>();
        serviceCollection.AddSingleton<EntitySectionWindow>();
        serviceCollection.AddSingleton<TimelineWindow>();


        return serviceCollection;
    }

    public static bool TryGetService<T>(out T Tvalue) where T : notnull
    {
        if(_services is not null)
        {
            try
            {
                Tvalue = _services.GetRequiredService<T>();
                return true;
            }
            catch
            {
            }
        }

        Tvalue = default!;
        return false;
    }

    public static void NotifyError(string message)
    {
        UIManager.Instance.NotifyError(message);
    }

    public static void NotifyInfo(string message)
    {
        NotificationManager.AddNotification(new Dalamud.Interface.ImGuiNotification.Notification
        {
            Title = "Brio Info",
            Content = message,
            Type = Dalamud.Interface.ImGuiNotification.NotificationType.Info,
            RespectUiHidden = false
        });
        UIManager.Instance.NotifyInfo(message);
    }

    public static void PopToast(string message, string title = "Brio Message", Dalamud.Interface.ImGuiNotification.NotificationType type = Dalamud.Interface.ImGuiNotification.NotificationType.Info)
    {
        NotificationManager.AddNotification(new Dalamud.Interface.ImGuiNotification.Notification
        {
            Title = title,
            Content = message,
            Type = type,
            RespectUiHidden = false
        });
    }

    public static bool GameFileExists(string filePath)
        => DataManager.FileExists(filePath);

    //
    // The following methods are inspired by similar methods in Penumbra for gathering debug info.
    public static string GetDebugInfo()
    {
        var configService = _services!.GetService<ConfigurationService>();
        var config = configService!.Configuration;

        var plugininterface = _services!.GetService<IDalamudPluginInterface>();
        var gamedata = _services!.GetService<IDataManager>();

        if(configService is null && config is null && gamedata is null && plugininterface is null)
            return "Could not retrieve debug information.";

        StringBuilder sb = new();

        sb.AppendLine("## Portrait Light Support Information");
        sb.AppendLine();
        sb.AppendLine($"> Unofficial modified Brio build {PluginIdentity.Release}. Report problems to {PluginIdentity.IssuesUrl}, not to the Brio developers.");
        sb.AppendLine();
        sb.AppendLine($"> **`Portrait Light Version:    `** {ConfigurationService.s_version}");
        sb.AppendLine($"> **`API Version:               `** {MajorAPIVersion}.{MinorAPIVersion}");
        sb.AppendLine($"> **`Dalamud Version:           `** {plugininterface!.GetDalamudVersion().ToString()}");
        sb.AppendLine($"> **`Game Data:                 `** {(gamedata!.HasModifiedGameDataFiles ? "Modified" : "Unmodified")}");
        sb.AppendLine($"> **`Operating System:          `** {(Dalamud.Utility.Util.IsWine() ? "Wine" : "Windows")}");
        sb.AppendLine($"> **`CommitHash:                `** {configService!.CommitHash}");
        sb.AppendLine($"> **`IsFromTrustedSource:       `** {configService!.IsFromTrustedSource}");
        sb.AppendLine($"> **`IsDevPlugin:               `** {plugininterface!.IsDev}");
        sb.AppendLine($"> **`IsTesting:                 `** {plugininterface!.IsTesting}");
        sb.AppendLine($"> **`IsDebug:                   `** {configService!.IsDebug}");

        sb.AppendLine("### Display");
        GatherDisplayInfo(sb);

        sb.AppendLine("### Plugins");
        GatherRelevantPlugins(sb);

        sb.AppendLine("### Configuration");
        if(config is not null)
        {
            sb.AppendLine($"> **`Version:                   `** {config!.Version}");
            sb.AppendLine($"> **`PopupKey:                  `** {config!.PopupKey}");
            sb.AppendLine($"> **`ForceDebug:                `** {config!.ForceDebug}");

            sb.AppendLine($"> **`AutoSave Enabled:          `** {config!.AutoSave.AutoSaveSystemEnabled}");

            sb.AppendLine($"> **`AllowWebAPI:               `** {config!.IPC.AllowWebAPI}");
            sb.AppendLine($"> **`IPC Enabled:               `** {config!.IPC.EnableBrioIPC}");

            sb.AppendLine($"> **`BrioStyle:                 `** {config!.Appearance.EnableBrioStyle}");
            sb.AppendLine($"> **`BrioColor:                 `** {config!.Appearance.EnableBrioColor}");
            sb.AppendLine($"> **`BrioScale:                 `** {config!.Appearance.EnableBrioScale}");

            sb.AppendLine($"> **`Saved Library:             `** {config!.Library.Files.Count}");
        }
        else
        {
            sb.AppendLine("> Could not retrieve configuration.");
        }

        return sb.ToString();
    }

    private static void GatherDisplayInfo(StringBuilder sb)
    {
        try
        {
            var screens = new List<(int Width, int Height, bool IsPrimary)>();

            EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr hMonitor, IntPtr hdcMonitor, ref RECT lprcMonitor, IntPtr dwData) =>
            {
                MONITORINFOEX info = new()
                {
                    cbSize = (uint)System.Runtime.InteropServices.Marshal.SizeOf<MONITORINFOEX>()
                };

                if(GetMonitorInfo(hMonitor, ref info))
                {
                    int width = info.rcMonitor.right - info.rcMonitor.left;
                    int height = info.rcMonitor.bottom - info.rcMonitor.top;
                    bool isPrimary = (info.dwFlags & 1) != 0;
                    screens.Add((width, height, isPrimary));
                }

                return true;
            }, IntPtr.Zero);

            sb.AppendLine($"> **`Screen Count:              `** {screens.Count}");

            for(int i = 0; i < screens.Count; i++)
            {
                var (Width, Height, IsPrimary) = screens[i];
                var isPrimary = IsPrimary ? " (Primary)" : "";
                sb.AppendLine($"> **`Screen {i + 1}:                 `** {Width}x{Height}{isPrimary}");
            }
        }
        catch(Exception ex)
        {
            sb.AppendLine($"> **`Screen Count:              `** Error retrieving display info: {ex.Message}");
        }
    }
    private static void GatherRelevantPlugins(StringBuilder sb)
    {
        ReadOnlySpan<string> relevantPlugins =
        [
            "Glamourer", "Penumbra", "CustomizePlus", "VfxEditor", "Ktisis", "PovPlus",
            "IllusioVitae", "Aetherment", "GagSpeak", "ProjectGagSpeak", "RoleplayingVoiceDalamud", "AQuestReborn",
            "LoporritSync", "HonseFarm.Client", "LightlessSync", "Snowcloak", "MareSempiterne", "Sundouleia", "Loci"
        ];

        var plugins = _services?.GetService<IDalamudPluginInterface>()?.InstalledPlugins
            .GroupBy(p => p.InternalName)
            .ToDictionary(g => g.Key, g =>
            {
                var item = g.OrderByDescending(p => p.IsLoaded).ThenByDescending(p => p.Version).First();
                return (item.IsLoaded, item.Version, item.Name);
            });

        if(plugins is not null)
        {
            foreach(var plugin in relevantPlugins)
            {
                if(plugins.TryGetValue(plugin, out var data))
                    sb.Append($"> **`{data.Name + ':',-29}`** {data.Version}{(data.IsLoaded ? string.Empty : " (Disabled)")}\n");
            }
        }
    }
}



// -------------------------------------------------------------
//
//  Brio was made by Asgard, Thank you advancement of posing tools in FFXIV!
//  Happy Third Anniversary Brio!
//
// -------------------------------------------------------------


/*                                                                                                                                                
                                                                                                                                                 
                                                                                                 +#                                              
                                                                                              ++++#                                              
                                                                      -+++++++ +           ++++++##                                              
                                              +-                  -++++--+++++#++++  +   +++++++##                                               
                                              +++++++        +++++++--+++++++++++##+++#++++++#####                                               
                                              +#+++++++++  ++-++++++##+++++++++#####+###+#########                                               
                                               +#+++++++--+++++++++###++++++++++#####+#+#########                                                
                                                +#++++++++++++++++#++++-++++++########++#++#####                                                 
                                                 ##+++++++++++++++++---++++++#+######++++##++###                                                 
                                                  ###+++++++++++++---+++++++###+#####++++#######                                                 
                                                    ##+++++++++++--++++++++##+++######++#######                                                  
                                                    -+#++##+++++-++++++++##++++####++#+#######                                                   
                                                      +++#+-+++++##+++++##+++++###++++########                                                   
                                                     +++#+-+++++###+++###++++++###++++########                                                   
                                                    -++++--+++++##++#####+++++###++++++#######                                                   
                                                   -+++++-+++++##+++##+#++++++###++++++########                                                  
                                                   ++ +++-++#++#+++#####+++#+########+++#######                                                  
                                                      +++++##++#+++#####++#++##+###+++++##### +                                                  
                                                      ++++###+##++####+#++#++++++++++++++####                                                    
                                                      ++++###+##++#++++#+#+++++++++++++++####                                                    
                                                     ++++#+#####+#++++++++++++++++++++++++###                                                    
                                                    ++++##++####+#++++++++++++++++++++++++###                                                    
                                                    +  ####+####+++++++++++++++++++++++++####                                                    
                                                       +###+####++++++++++++++++++++++++###                                                      
                                                       +#  +####++++++++++##++##++++++++###                                                      
                                                           +#####+++++++###+#+++++++++++###                                                      
                                         --...--.....-....--######++++++++++++++++++++++###                                                      
                                       -.......--.....--.......-------+++++++++++++++++++#                                                       
                                      -..---...-+--....-----..---.--..-++++++++++++++++++#                                                       
                                     -.---+--..--++--...-+-----++++----+++######+++++++++#####                                                   
                                   -..---++++---++++----+++---+++++---++++++##+++++++++++######+                                                 
                                   -.---+++++-++++++---++++---++++---+++++++++++-------..---+###++                                               
                                  -..---++++++++++++-++++++++++++++++++++++-----------...-----.......--                                          
                                  -..---++++++++++++++++++++++++++++++++++--++++++--.-----+-...----......--                                      
                                 -..----+++++++++++++++++++++++++++++++++++-+++-.---++++++-..---+--..-.------                                    
                                -...---+++++++++++++++++++++++++++++++#++#+-+++--+++++++-..---+++-.--+++---++++                                  
                              -....----+++++++++++#####++--++++++++++++##--++++--++++++-.--+++++---++++++++++++#####++                           
                             -...------+++++++++#######++++++++++++++++##+++##++-++++----++++++.--++++++++++++++###++++++                        
                           +-....-----++++++++++######+++++++++++++#++#########+++++--+++++++----++++++++++++++++#####+++++                      
                         ++-.....----++++++++++######++++++##+#++###############++++++++++++---++++++++++++++++++#######++++                     
                        ++-....-----++++++++++######+++###++######################++++++++++++++++++++++++++++++++######+++++                    
                     ++++-....-----++++++++++#######+++####################+++++########+++++#######+++++++++++++++####+++++++                   
                    ++++-....-----++++++++++################################+----+++######++#########+++++++++++++++++++++++++##                 
                   ++++-....-----++++++++++##################################+-----+########+#########++++++++++++++++++++++++#+                 
                 +++++-....------+++++++++####################################+--+++#+++++############++++++++++++++++++++++####+                
           +++-++++++-....------+++++++++######################################+-++++++###+--+#########+++++++++++++++++#########                
        -+++++++++++.....------+++++++++#######################################++--#+++++++---++#######++++++++++++++++++#######++               
      -+++++++++++-.....------+++++++++################################+++#####+++-+++++++-------++#####+++++++++++++++++########++              
    +++++++++++++-.....------++++++++++########################++#############+++++++-++###+#+---++#####+++++++++++++++++-##########             
  ++++++++++++++-.....-------+++++++++##################++######++++#+########+++++#+++#++##++---+++#####+++++++++++++++++-+#########            
 ++++++++######-.....--------+++++++++########################################++++++++#++##++-----++#####+++++++++++++++++++++++++##++           
 +++++#+++##++.....---------+++++++++##############################+###+######++++++++++##++------+++####++++++++++++++++++++++++++++++++        
 ++++++###+#+....----------+++++++++###################################+++####++++++++++++++------+++#####+++++++++++++++++++++##########+++-    
 +#+++++#+++-..-----------++++++++++####################+##############++++###+++---++++++++------++#######++++++++++++++++++++############+++   
++#++++#++++++----------+++++++++++####################+++####################+++------++++++----+++#######++++++++++++++++++++++############++  
++++++#+++++++++-------+++++++++++######################+#####################++++--------++++-++++#########++++++++++++++++++++-+###########++# 
+++++++++++++++##+++-+++++++++++++############################################++++-----------+-++++#########++++++++++++++++++++++######++###+###
 #####+++++++++#+#####+++++++++++#############################################++++--------------+++#########+++++++++++++++++++++++########++++##
  ##++++++++++#############++++###############################################+++++-------------+++######+###+++++++++++++++++++++++++######+++##
   +++++++++##################################################################+++++------------++++##########++++++++++++++++++++++++++#####+### 
    ++###++###################################################################+++++------------++++###########++++++++++++++++++++##+########### 
     ######+##################################################################+++++----------++++++###########+++++++++++++++++++#####+###+####+ 
      +#####++########################### ####################################++++++--++----+++++++#####+######+++++++++++++++########+######### 
         ######+########################  ####################################+++++--------++++-++++#############+++++++++#############+#######  
           #######+++#################    #######################################+#+---++-+++++++#+++#################################+#######   
              #####################+      +###################################++#+#+#+#-+++--#+##++#+################################++######    
                 ###############          +###################################+#+++++--------------++++#############################+######      
                                           ###################################+++++++++--+++-++++++++++++########################++#######       
                                           ###################################++++++++++++++-+++++++++++++####################++########         
                                           +##############################+###++++++++++++++--+++++++++++++###############+#########             
                                           ###################################++++++++++++++--+++++++++++++#####################                 
                                           ####################################++++++++++++++-+++++++++++++#################                     
                                           #+##################################+++++++++++++++++++++++++++++##########+                          
                                           +###################################+++++++++++++++++++++++++++++##########+                          
                                          ++###################################+++++++++++++++++++++++++++++###########                          
                                          ++###################################++++++++++++++++++++++++++++++##########+                         
                                          ++###################################++++++++++++++++++++++++++++++##########+                         
                                                                                                                                                                                                                                                                                                  

 
*/

// -------------------------------------------------------------

//
// Brio is Licensed under the AGPL-3.0 License (https://www.gnu.org/licenses/agpl-3.0)
//

// -------------------------------------------------------------
