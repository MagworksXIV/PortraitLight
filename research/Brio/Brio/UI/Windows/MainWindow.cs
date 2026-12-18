using Brio.Config;
using Brio.Entities;
using Brio.Entities.Core;
using Brio.Game.Core;
using Brio.Game.GPose;
using Brio.MCDF.Game.Services;
using Brio.Services;
using Brio.UI.Controls.Core;
using Brio.UI.Controls.Editors;
using Brio.UI.Controls.Stateless;
using Brio.UI.Entitites;
using Brio.UI.Windows.Specialized;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using System;
using System.Numerics;

namespace Brio.UI.Windows;

public class MainWindow : Window, IDisposable
{
    private readonly SettingsWindow _settingsWindow;
    private readonly UpdateWindow _infoWindow;
    private readonly LibraryWindow _libraryWindow;
    private readonly ConfigurationService _configurationService;
    private readonly EntityManager _entityManager;
    private readonly EntityHierarchyView _entitySelector;
    private readonly SceneService _sceneService;
    private readonly ProjectWindow _projectWindow;
    private readonly GPoseService _gPoseService;
    private readonly AutoSaveService _autoSaveService;
    private readonly MCDFService _mCDFService;
    private readonly EntitySectionWindow _entitySectionWindow;
    private readonly ProjectSystem _projectSystem;

    private static float MaxHeight => 4000;
    private const float MinWidth = 340;

    // Portrait Light: its controls are a tab of this window.
    private readonly global::Brio.PortraitLight.PortraitLightService _portraitLight;
    private readonly global::Brio.PortraitLight.PortraitLightPanel _portraitLightPanel;
    private MainTab _tab = MainTab.Scene;
    private readonly global::Brio.PortraitLight.SectionFlow _flow = new();

    public MainWindow(
        ConfigurationService configService,
        SettingsWindow settingsWindow,
        UpdateWindow infoWindow,
        LibraryWindow libraryWindow,
        EntityManager entityManager,
        SceneService sceneService,
        GPoseService gPoseService,
        ProjectWindow projectWindow,
        AutoSaveService autoSaveService,
        MCDFService mCDFService,
        EntitySectionWindow entitySectionWindow,
        ProjectSystem projectSystem,
        global::Brio.PortraitLight.PortraitLightService portraitLight
        )
        : base($" {Brio.Name} [{configService.Version}]###brio_main_window", ImGuiWindowFlags.None)
    //: base($" {Brio.Name} [0.8.0.0]###brio_main_window", ImGuiWindowFlags.AlwaysAutoResize)
    {
        Namespace = "brio_main_namespace";

        _configurationService = configService;
        _settingsWindow = settingsWindow;
        _libraryWindow = libraryWindow;
        _infoWindow = infoWindow;
        _entityManager = entityManager;
        _gPoseService = gPoseService;
        _entitySelector = new(_entityManager, _gPoseService);
        _sceneService = sceneService;
        _projectWindow = projectWindow;
        _autoSaveService = autoSaveService;
        _mCDFService = mCDFService;
        _entitySectionWindow = entitySectionWindow;
        _projectSystem = projectSystem;
        _portraitLight = portraitLight;
        _portraitLightPanel = new(portraitLight);
        _portraitLightPanel.SceneRequested += () => _tab = MainTab.Scene;

        RespectCloseHotkey = false;
        AllowBackgroundBlur = false;

        // Portrait Light: the main window can be resized; it no longer sizes itself to its contents.
        Size = new Vector2(390, 760);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints
        {
            MaximumSize = new Vector2(MaxWidth, MaxHeight),
            MinimumSize = new Vector2(MinWidth, 200)
        };
    }

    private const float MaxWidth = 2400;

    public override void Draw()
    {
        ImBrio.BlurWindow(ImGuiWindowFlags.None);

        var minimumWidth = MinWidth + (ImGui.GetScrollMaxY() > 0 ? ImGui.GetStyle().ScrollbarSize : 0);
        SizeConstraints = new WindowSizeConstraints
        {
            MaximumSize = new Vector2(MaxWidth, MaxHeight),
            MinimumSize = new Vector2(minimumWidth, 200)
        };

        //

        switch(MainHeader.Draw(ref _tab))
        {
            case MainHeaderAction.Information:
                _infoWindow.Toggle();
                break;
            case MainHeaderAction.Settings:
                _settingsWindow.Toggle();
                break;
        }

        if(_tab == MainTab.PortraitLight)
        {
            using(var tab = ImRaii.Child("###portrait_light_tab", Vector2.Zero, false, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse))
                if(tab.Success)
                    _portraitLightPanel.Draw();
            return;
        }

        DrawHeaderButtons();

        if(_gPoseService.IsGPosing == false)
        {
            using(ImRaii.PushColor(ImGuiCol.Text, UIConstants.GizmoRed))
                ImGui.Text("Open GPose to use Brio!");
        }

        var rootEntity = _entityManager.RootEntity;
        if(rootEntity is null)
            return;

        try
        {
            // Portrait Light: the list and its buttons stay in the first column; the widgets wrap into more columns
            // as the window gets wider.
            var current = SectionEntity();
            if(current is { IsAttached: true, IsLoading: true })
                EntityHelpers.DrawSpinner();

            if(_entitySectionWindow.IsOpen)
                DrawSelectorAndButtons(rootEntity);
            else
                _flow.Draw(current?.Id.ToString() ?? "", EntityHelpers.GetSections(current), () => DrawSelectorAndButtons(rootEntity),
                    current is null ? "Select something in the list to see its controls here." : null);
        }
        catch(Exception ex)
        {
            Brio.Log.Error(ex, $"Failed to draw entity section: [ {_entityManager?.SelectedEntity?.FriendlyName ?? "Unknown"} ] ");
        }
    }

    private Entity? SectionEntity()
        => _entityManager.SelectedEntities.Count > 1 ? _entityManager.EntityManagerContainer : _entityManager.SelectedEntity;

    private void DrawSelectorAndButtons(Entity rootEntity)
    {
        DrawEntitySelector(rootEntity);

        var selected = _entityManager.SelectedEntity;
        var isUndocked = _entitySectionWindow.IsOpen;

        var pos = ImGui.GetCursorPos();

        if(ImBrio.FontIconButtonRight("undock_entity_section", isUndocked ? FontAwesomeIcon.Compress : FontAwesomeIcon.WindowRestore, 1,
            tooltip: isUndocked ? "Redock Entity Widgets" : "Undock Entity Widgets into it's own Window"))
            _entitySectionWindow.IsOpen = !_entitySectionWindow.IsOpen;

        ImGui.SetCursorPos(pos);

        using(ImRaii.Disabled(_gPoseService.IsGPosing == false || selected?.IsLoading == true))
            if(ImBrio.FontIconButton("lifetimewidget_spawnnew", FontAwesomeIcon.Plus, "Spawn New..."))
            {
                SpawnMenu.OpenUnifiedSpawnMenu();
            }

        ImBrio.VerticalSeparator(24, 1);

        EntityHelpers.DrawQuickIcons(SectionEntity());
        ImBrio.VerticalPadding(2f);
    }

    public void ShowPortraitLight(Entities.Actor.ActorEntity? actor)
    {
        if(actor is not null)
            _portraitLight.LightCharacter(actor);
        _tab = MainTab.PortraitLight;
        IsOpen = true;
    }

    public void TogglePortraitLight()
    {
        if(IsOpen && _tab == MainTab.PortraitLight)
            IsOpen = false;
        else
            ShowPortraitLight(null);
    }

    private float? _entitySelectorHeight;
    private bool _isDraggingEntitySelector = false;
    public void DrawEntitySelector(Entity rootEntity)
    {
        var containerHeight = _entitySelectorHeight ?? (ImGui.GetTextLineHeight() * 18f);

        using(ImRaii.PushStyle(ImGuiStyleVar.ChildRounding, 8f))
        using(var container = ImRaii.Child("###entity_hierarchy_container", new Vector2(-1, containerHeight), true))
        {
            if(container.Success)
            {
                _entitySelector.Draw(rootEntity, _entityManager.DebugEntity, _entityManager.TimelineEntity);
            }
        }

        // Dragging of the bottom edge of the EntitySelector
        var childMax = ImGui.GetItemRectMax();
        var childX = ImGui.GetContentRegionAvail().X;
        var dragZoneMin = new Vector2(childMax.X - childX, childMax.Y - 4);
        var dragZoneSize = new Vector2(childX, 8);

        // Invisible button to capture input
        ImGui.SetCursorScreenPos(dragZoneMin);
        ImGui.InvisibleButton("###entity_hierarchy_resize_handler", dragZoneSize);
        bool isHovered = ImGui.IsItemHovered();

        if(isHovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeNs);

            if(isHovered && ImGui.IsMouseClicked(ImGuiMouseButton.Left))
            {
                _isDraggingEntitySelector = true;
            }
        }

        if(_isDraggingEntitySelector)
        {
            if(ImGui.IsMouseDown(ImGuiMouseButton.Left))
            {
                containerHeight += ImGui.GetIO().MouseDelta.Y;
                containerHeight = Math.Clamp(containerHeight, ImGui.GetTextLineHeight() * 5f, ImGui.GetTextLineHeight() * 35f);

                _entitySelectorHeight = containerHeight;

                ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeNs);
            }
            else
            {
                _isDraggingEntitySelector = false;
            }
        }
    }

    private void DrawHeaderButtons()
    {
        float line1Width = (ImGui.GetContentRegionAvail().X - ImGui.GetStyle().ItemSpacing.X) / 2;

        using(ImRaii.Disabled(_gPoseService.IsGPosing == false))
        {
            // This fixes a bug with text scaling
            {
                Vector2 startPos = ImGui.GetCursorPos();
                ImGui.SetCursorPos(new(-100, -100));
                ImBrio.Button("0000", FontAwesomeIcon.Bug, new Vector2(0, 0));
                ImGui.SetCursorPos(startPos);
            }

            if(ImBrio.Button("Project", FontAwesomeIcon.FileAlt, new Vector2(line1Width, 0), centerTest: true))
                ImGui.OpenPopup("DrawProjectPopup");

            ImGui.SameLine();
            if(ImBrio.Button("Library", FontAwesomeIcon.BookBookmark, new Vector2(line1Width, 0), centerTest: true))
                _libraryWindow.Toggle();
        }

        //

        //if(ImBrio.Button("Open Vivacity Timeline BETA", FontAwesomeIcon.Timeline, new Vector2(-1, 0), centerTest: true))
        //{

        //}

        //

        using(ImRaii.Disabled(_mCDFService.IsApplyingMCDF))
            FileUIHelpers.DrawProjectPopup(_sceneService, _entityManager, _projectWindow, _autoSaveService, _projectSystem);
    }

    public void Dispose()
    {
        GC.SuppressFinalize(this);
    }
}
