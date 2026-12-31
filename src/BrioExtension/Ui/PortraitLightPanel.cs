// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light, 2026-12-17: the Portrait Light tab of Brio's main window.
// It only talks to IPortraitLightModel, so it can be drawn without the game.
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Glasswork;
using Glasswork.Backend;
using PortraitLight.Core;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using Style = PortraitLight.Core.Style;

namespace Brio.PortraitLight;

/// <param name="Role">Key, Fill or Rim.</param>
/// <param name="Detail">One line about what the game is drawing for this lamp.</param>
/// <param name="Edited">It was moved or changed by hand.</param>
public readonly record struct LampRow(string Role, string Detail, Vector3 Color, bool Enabled, bool Edited);
public readonly record struct GroupRow(string Name, bool Member);

public interface IPortraitLightModel
{
    /// <summary>Reads the scene once per drawn frame. Every index below refers to the arrays it filled.</summary>
    void Refresh();

    bool InGPose { get; }
    bool HasTarget { get; }
    string Status { get; }
    Settings Settings { get; }

    string[] Subjects { get; }
    int SubjectIndex { get; }
    void SelectSubject(int index);
    void UseBrioSelection();

    bool GroupMode { get; set; }
    GroupRow[] Group { get; }
    void SetGroupMember(int index, bool member);

    string[] Cameras { get; }
    int CameraIndex { get; }
    void SelectCamera(int index);

    bool Manual { get; set; }
    Vector3 ManualTarget { get; set; }
    float ManualSize { get; set; }

    string ColorStatus { get; }
    ScenePalette? Palette { get; }
    bool ShowSampleGuides { get; set; }
    void SampleColors();
    void InvalidateColors();
    void LoadRecipe();
    /// <summary>What the surroundings to suit the style add now, and why. Empty when they are off.</summary>
    string AirStatus { get; }

    /// <summary>The settings changed. <paramref name="dragging"/> keeps one undo step for a whole slider drag.</summary>
    void SettingsChanged(bool dragging);
    void EndDrag();

    /// <summary>What the background section shows. Change it, then call <see cref="BackdropChanged"/>.</summary>
    BackdropSettings Backdrop { get; }
    /// <summary>The built-in sets, then those from scenery packs on this computer.</summary>
    BackdropSet[] BackdropSets { get; }
    string[] BackdropNames { get; }
    /// <summary>Keeps the list up to date with the scenery folder while the section is on screen.</summary>
    void WatchScenery();
    void OpenSceneryFolder();
    bool HasBackdrop { get; }
    string BackdropStatus { get; }
    /// <summary>Puts the background behind the character, filling what the camera sees now.</summary>
    /// <param name="matchLight">Also light the character in its colors.</param>
    void PlaceBackdrop(bool matchLight);
    void BackdropChanged();
    void RemoveBackdrop();

    /// <summary>The newest puddle's shape. Change it, then call <see cref="PuddleChanged"/>.</summary>
    PuddleSettings Puddle { get; }
    bool HasPuddle { get; }
    bool HasWater { get; }
    bool HasWaterEffect { get; }
    string WaterStatus { get; }
    /// <summary>Which of <see cref="Water.Effects"/> is chosen. Choosing one sets <see cref="WaterFreeze"/> to its own.</summary>
    int WaterEffect { get; set; }
    float WaterFreeze { get; set; }
    void AddPuddle();
    void PuddleChanged();
    void AddWaterEffect();
    void WaterFreezeChanged();
    void PlayWaterAgain();
    void RemoveWater();

    /// <summary>The camera angle, the picture to match and its marks.</summary>
    CameraStudio Camera { get; }
    void PlaceCamera();
    /// <summary>Places the camera angle that suits a lighting, and lights again without changing the lighting.</summary>
    void PlaceCameraFor(Style style);
    void MatchCamera();
    void UndoCamera();
    void ChooseCameraPicture();
    void CutToCameraPicture();
    /// <summary>A character's outline (by its place in <see cref="Subjects"/>), an index into <see cref="OutlineNames"/>.</summary>
    int OutlineOf(int character);
    string[] OutlineNames { get; }
    bool AnyOutline { get; }
    void SetOutline(int character, int color);
    void OutlineEveryone(int color);
    void RemoveOutlines();

    BorderSettings Border { get; }
    /// <summary>Show the border over the game while posing.</summary>
    bool ShowBorder { get; set; }
    bool PictureBusy { get; }
    string PictureStatus { get; }
    void SavePicture();
    void AddBorderToFile();
    void OpenPictureFolder();
    void AddStickerPicture();
    bool StampScreenshots { get; set; }
    bool StampOnlyPosing { get; set; }
    IReadOnlyList<string> StampFolders { get; }
    string? ExtraStampFolder { get; }
    int StampedCount { get; }
    void ChooseStampFolder();
    void ForgetStampFolder();

    bool Follow { get; set; }
    bool Hidden { get; }
    bool HasRig { get; }
    bool CanUndo { get; }
    void AutoLight();
    void ToggleHidden();
    void Undo();
    void Remove();

    LampRow[] Lamps { get; }
    void SetLampEnabled(int index, bool enabled);
    void SelectLamp(int index);
    /// <summary>Puts a lamp back where the rig wants it, with the look of this tab.</summary>
    void ResetLamp(int index);
    Rig? Rig { get; }

    string[] Presets { get; }
    void SavePreset(string name);
    void LoadPreset(int index);
    void ImportOlderPresets();

    void OpenLink(string url);
}

public sealed class PortraitLightPanel(IPortraitLightModel model)
{
    // As shown, which is not the order they are stored in.
    private static readonly Framing[] FramingOrder = [Framing.Auto, Framing.Portrait, Framing.HalfBody, Framing.FullBody];
    private static readonly string[] Framings = ["Auto", "Portrait", "Half", "Full body"];
    private static readonly string[] BrightnessSteps = [.. Settings.BrightnessLevels.Select(x => $"{x * 100:0}%")];
    private static readonly string[] BorderNames = [.. PictureBorders.Kinds.Select(x => x.Name)];
    private static readonly string[] ShapeNames = [.. PictureBorders.Shapes.Select(x => x.Name)];
    private static readonly string[] EffectNames = [.. LensEffects.Kinds.Select(x => x.Name)];
    private static readonly string[] OverlayNames = [.. PictureOverlays.Kinds.Select(x => x.Name)];
    private static readonly string[] StickerNames = ["Add a sticker…", .. PictureOverlays.Stickers.Select(x => x.Name)];
    // Where new stickers go, in turn: the corners first, then the edges, so they start away from the face.
    private static readonly (float X, float Y)[] StickerSpots = [(.16f, .2f), (.84f, .2f), (.16f, .8f), (.84f, .8f), (.5f, .14f), (.5f, .86f), (.3f, .5f), (.7f, .5f)];
    private static readonly string[] WaterNames = [.. Water.Effects.Select(x => $"{Water.KindName(x.Kind)}: {x.Name}")];
    private static readonly string[] Placements = ["Around the camera", "Around the character", "Fixed in the world"];
    private static readonly string[] ColorModes = ["Stand out from background", "Match the scene"];

    private static readonly string[] RearChoices = ["From the scene", .. RearLights.Pairs.Select(x => x.Name), "My own colors"];

    private string _presetName = "My portrait";
    private int _preset;
    private float _footerHeight;
    private float _control;
    private readonly SectionFlow _flow = new(inOrder: true);

    /// <summary>Raised after a lamp was selected for editing in Brio's own light editor.</summary>
    public event Action? SceneRequested;

    public void Draw()
    {
        model.Refresh();

        // The buttons stay in reach below the scrolling settings, and the pages above them.
        float gap = ImGui.GetStyle().ItemSpacing.Y;
        ImGui.PushStyleColor(ImGuiCol.ChildBg, 0u);
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(6, 6) * Frame.Scale);
        if(model.InGPose)
        {
            int page = (int)_page;
            ImGui.SetNextItemWidth(ImGui.GetContentRegionAvail().X);
            if(Gw.Segmented(ref page, PageNames))
                _page = (Page)page;
        }
        var region = ImGui.GetContentRegionAvail();
        if(ImGui.BeginChild("###portrait_light_body"u8, new Vector2(0, MathF.Max(80 * Frame.Scale, region.Y - _footerHeight - gap))))
            DrawBody();
        ImGui.EndChild();

        float top = ImGui.GetCursorPosY();
        DrawFooter();
        _footerHeight = ImGui.GetCursorPosY() - top;
        ImGui.PopStyleVar();
        ImGui.PopStyleColor();
    }

    private void DrawBody()
    {
        if(!model.InGPose)
        {
            Gw.BeginCard();
            Gw.Heading("Enter GPose to light a character"u8);
            Gw.TextWrapped("Portrait Light places a key, fill and rim light around your character. Open group pose and this tab fills in."u8, TextRole.Footnote, Frame.Look.SecondaryLabel);
            Gw.EndCard();
            DrawAbout();
            return;
        }

        // Scene: the camera and what is placed around the character. Light: the lights, together. Extras: the outline, the picture and the license.
        _flow.Draw(_page.ToString(), _page switch
        {
            Page.Scene => [Section("camera", DrawCamera, "Camera"), Section("backdrop", DrawBackdrop, "Background"), Section("water", DrawWater, "Water")],
            Page.Extras => [Section("outline", DrawOutline, "Character outline"), Section("picture", DrawPicture, "Picture, border and effects"), Section("about", DrawAbout)],
            _ => [Section("subject", DrawSubject, "Subject"), Section("look", DrawLook, "Lighting"), Section("adjust", DrawAdjust, "Light levels"), Section("color", DrawColor, "Color from the scene"), Section("lamps", DrawLamps, "Lights"),
                Section("presets", DrawPresets, "Presets"), Section("advanced", DrawAdvanced)],
        });
    }

    private enum Page { Scene, Light, Extras }
    private static readonly string[] PageNames = ["Scene", "Light", "Extras"];

    // Opens on the lights, the reason for the tab; the page stays as chosen for as long as the game runs.
    private Page _page = Page.Light;
    // The camera's last word is shown where the camera was last placed from.
    private bool _cameraFromLight;

    // Controls take a share of the column they are in. A section with a title folds away under it, like Advanced and the
    // license; it starts open, and ImGui keeps whether it is open for as long as the game runs.
    private FlowSection Section(string key, Action draw, string? title = null) => new(key, () =>
    {
        if(title is not null && !Gw.TreeNode(title + "##section_" + key, defaultOpen: true))
            return;
        _control = MathF.Floor(MathF.Max(140 * Frame.Scale, ImGui.GetContentRegionAvail().X * .56f));
        draw();
        if(title is not null)
            Gw.TreePop();
    });

    private void DrawSubject()
    {
        Gw.BeginSection();
        ImGui.BeginDisabled(model.Manual);

        int subject = model.SubjectIndex;
        Gw.BeginRow("Character"u8);
        ImGui.SetNextItemWidth(_control);
        if(Gw.ComboBox(ref subject, model.Subjects))
            model.SelectSubject(subject);
        Gw.EndRow();

        if(model.SubjectIndex < 0 && !model.Manual)
            Note(model.Subjects.Length == 0
                ? "No characters found yet. Wait for the scene to finish loading, or aim at a fixed point under Advanced."
                : "Choose the character to light.");

        bool group = model.GroupMode;
        Gw.BeginRow("Light a group"u8, group ? $"One shared rig for up to {GroupLighting.MaximumSubjects} characters" : default);
        if(Switch(ref group))
            model.GroupMode = group;
        Gw.EndRow();
        if(model.GroupMode)
        {
            var members = model.Group;
            int count = members.Count(x => x.Member);
            for(int i = 0; i < members.Length; i++)
            {
                bool member = members[i].Member;
                ImGui.PushID(i);
                ImGui.BeginDisabled(!member && count >= GroupLighting.MaximumSubjects);
                if(Gw.Checkbox(ref member, members[i].Name))
                    model.SetGroupMember(i, member);
                ImGui.EndDisabled();
                ImGui.PopID();
            }
        }

        if(Gw.Button("Use the character selected in Scene"u8, ButtonStyle.Default, ButtonSize.Small, width: FullWidth))
            model.UseBrioSelection();

        ImGui.EndDisabled();
        Gw.EndSection();
    }

    private void DrawLook()
    {
        var settings = model.Settings;
        Gw.BeginSection();

        int style = (int)settings.Style;
        Gw.BeginRow("Style"u8);
        ImGui.SetNextItemWidth(_control);
        if(Gw.ComboBox(ref style, Lighting.StyleNames))
        {
            Lighting.UseStyle(settings, (Style)style);
            model.SettingsChanged(false);
        }
        Gw.EndRow();
        Note(Lighting.Descriptions[(int)settings.Style]);
        if(model.InGPose)
        {
            // The camera angle that shows this lighting best, placed from here without changing the lighting.
            var suits = ShotLighting.CameraFor(settings.Style);
            var kind = CameraShots.Kinds[CameraShots.IndexOf(suits.Angle)];
            ImGui.BeginDisabled(model.Camera.Busy);
            if(Gw.Button($"Camera to suit it: {kind.Name}", ButtonStyle.Default, ButtonSize.Small, width: FullWidth))
            {
                _cameraFromLight = true;
                model.PlaceCameraFor(settings.Style);
            }
            ImGui.EndDisabled();
            Gw.Tooltip(suits.Why + " Moves Brio's free camera there and lights again; Back to the camera before, under Scene, returns it.");
            if(model.Camera.Status.Length > 0 && _cameraFromLight)
                Note(model.Camera.Status);
        }

        if(settings.Style is Style.NeonCyberpunk or Style.BlackAndAmber)
        {
            if(Gw.Button("Use this recipe's own colors and levels"u8, ButtonStyle.Tinted, ButtonSize.Small, width: FullWidth))
            {
                model.LoadRecipe();
                settings = model.Settings;
            }
        }

        if(settings.Style == Style.DoubleRim)
            DrawRearLights(settings);

        if(Lighting.IsFacePattern(settings.Style))
            Note("The key follows the face and casts character shadows, because the nose shadow draws the pattern."
                + (Lighting.PicksSide(settings.Style) ? " Auto Light picks the side facing the camera." : "")
                + " If the pattern is faint, lower Fill and the GPose ambient light.");
        else if(settings.Alignment == Alignment.Camera && settings.Style is Style.ThreePoint or Style.LowKey or Style.Cinematic)
            Note("When the head is turned, Auto Light moves the key to the side that keeps it off the nose.");

        int framing = Array.IndexOf(FramingOrder, settings.Framing);
        ImGui.SetNextItemWidth(FullWidthPixels);
        if(Gw.Segmented(ref framing, Framings))
        {
            settings.Framing = FramingOrder[framing];
            model.SettingsChanged(false);
        }
        Gw.Tooltip("How much of the character the lights cover. Auto goes by what the picture shows when you click Auto Light or Recalculate."u8);

        Toggle("Focus on the character", "Narrow beams that keep light off walls and the background", settings.Focus, v => settings.Focus = v);
        if(settings.Focus)
            Slider("Beam width", settings.BeamWidth, LampBeam.MinWidth, LampBeam.MaxWidth, "0°", v => settings.BeamWidth = v);
        Toggle("Mirror left and right", settings.Style == Style.DoubleRim ? "Moves the face light; the rear colors stay on their side" : null, settings.Mirror, v => settings.Mirror = v);
        // Short lights the cheek away from the camera; broad, the one turned toward it. Switching moves the key across.
        if(Lighting.PicksSide(settings.Style))
            Toggle("Broad lighting", settings.Broad ? "Lights the cheek turned toward the camera" : "Off: lights the far cheek (short lighting), which slims the face", settings.Broad, v => { settings.Broad = v; settings.Mirror = !settings.Mirror; });
        Toggle("Character shadows", "Experimental; depends on the game's renderer", settings.CharacterShadows, v => settings.CharacterShadows = v);
        Gw.EndSection();
        DrawSurroundings(settings);
    }

    // Haze, a breeze and a wet sheen to suit the style. Off by default: it changes the zone, not only the lights.
    private void DrawSurroundings(Settings settings)
    {
        Gw.BeginSection();
        Toggle("Surroundings to suit the style", "Haze, a breeze and a wet sheen", settings.Surroundings, v => settings.Surroundings = v);
        if(settings.Surroundings)
        {
            if(model.AirStatus.Length > 0)
                Note(model.AirStatus);
            else if(!model.InGPose)
                Note(StyleSurroundings.For(settings.Style).Why + " Added in GPose.");
            Slider("Strength", settings.SurroundingsStrength, 0, StyleSurroundings.MaxStrength, "0%", v => settings.SurroundingsStrength = v);
            Toggle("Haze", "Fog in the air behind the character", settings.Haze, v => settings.Haze = v);
            Toggle("Breeze", "Wind in the hair and clothes; less for a close-up", settings.Breeze, v => settings.Breeze = v);
            Toggle("Wet sheen", "With Neon cyberpunk, or water in the picture", settings.Wet, v => settings.Wet = v);
            Note("Worked out from the zone's own fog and wind. Switching this off puts them back, and each character's wetness; Undo, under the lights, steps back with the style.");
        }
        Gw.EndSection();
    }

    private void DrawBackdrop()
    {
        model.WatchScenery();
        var b = model.Backdrop;
        var sets = model.BackdropSets;
        Gw.BeginSection();

        int set = b.Set;
        Gw.BeginRow("Scenery"u8);
        ImGui.SetNextItemWidth(_control);
        if(Gw.ComboBox(ref set, model.BackdropNames) && set != b.Set)
        {
            b.Choose(set, sets);
            model.BackdropChanged();
        }
        Gw.EndRow();
        var chosen = sets[Math.Clamp(b.Set, 0, sets.Length - 1)];
        Note(chosen.Description);
        if(Gw.Button("Open the scenery folder"u8, ButtonStyle.Default, ButtonSize.Small, width: FullWidth))
            model.OpenSceneryFolder();
        Gw.Tooltip("Drop scenery packs in here to add them to the list. They show up after a few seconds, no restart needed"u8);

        ImGui.BeginDisabled(!model.HasTarget);
        if(Gw.Button("Place it and match the lights"u8, ButtonStyle.Tinted, width: FullWidth))
            model.PlaceBackdrop(true);
        Gw.Tooltip("Fills what the camera sees behind the character, then lights the character with Double rim in the background's colors"u8);
        if(Gw.Button(model.HasBackdrop ? "Fit to the camera again"u8 : "Place only the background"u8, ButtonStyle.Default, ButtonSize.Small, width: FullWidth))
            model.PlaceBackdrop(false);
        ImGui.EndDisabled();

        if(model.HasBackdrop)
        {
            BackdropSlider("Distance", b.Distance, BackdropSettings.MinDistance, BackdropSettings.MaxDistance, "0.0", v => b.Distance = v);
            BackdropSlider("Size", b.Size, BackdropSettings.MinSize, BackdropSettings.MaxSize, "0.00", v => b.Size = v);
            BackdropSlider("Glow", b.Glow, 0, BackdropSettings.MaxGlow, "0.00", v => b.Glow = v);
            if(chosen.Wall is not null)
                ColorRow("Wall color", b.Color, v => b.Color = v, _ => model.BackdropChanged(), () => { });
            if(Gw.Button("Remove the background"u8, ButtonStyle.Default, ButtonSize.Small, width: FullWidth))
                model.RemoveBackdrop();
        }
        if(model.BackdropStatus.Length > 0)
            Note(model.BackdropStatus);
        Note("Only you see it, and it is gone when you leave GPose. For blurred lamps, turn on depth of field in GPose.");
        Gw.EndSection();
    }

    private void DrawWater()
    {
        Gw.BeginSection();
        var p = model.Puddle;
        ImGui.BeginDisabled(!model.HasTarget);
        if(Gw.Button(model.HasPuddle ? "Add another puddle"u8 : "Place a puddle"u8, ButtonStyle.Tinted, width: FullWidth))
            model.AddPuddle();
        Gw.Tooltip("Lays the game's own water on the ground at the character's feet. Brio's Object Editor moves it"u8);
        ImGui.EndDisabled();
        if(model.HasPuddle)
        {
            WaterSlider("Size", p.Size, PuddleSettings.MinSize, PuddleSettings.MaxSize, "0.0 m", v => p.Size = v);
            WaterSlider("Stretch", p.Stretch, PuddleSettings.MinStretch, PuddleSettings.MaxStretch, "0.00", v => p.Stretch = v);
            WaterSlider("Turn", p.Turn, 0, 359, "0°", v => p.Turn = v);
            WaterSlider("Height", p.Lift, 0, PuddleSettings.MaxLift, "0.00 m", v => p.Lift = v);
            Note("The sliders change the newest puddle. Water shows most from a low camera and near lights; from above it is clear.");
        }

        int effect = model.WaterEffect;
        Gw.BeginRow("Effect"u8);
        ImGui.SetNextItemWidth(_control);
        if(Gw.ComboBox(ref effect, WaterNames))
            model.WaterEffect = effect;
        Gw.EndRow();
        Note(Water.Effects[model.WaterEffect].Description);
        float freeze = model.WaterFreeze;
        Gw.BeginRow("Freeze at"u8);
        ImGui.SetNextItemWidth(_control);
        if(KnobSlider(ref freeze, 0, 3, freeze > 0 ? "0.00 s" : "Off"))
        {
            model.WaterFreeze = freeze;
            if(model.HasWaterEffect)
                model.WaterFreezeChanged();
        }
        Gw.EndRow();
        Gw.Tooltip("How long it plays before it holds still, so ripples stop at one size and drops hang in the air. Off keeps it playing. Changing it plays the newest effect to the new moment"u8);
        ImGui.BeginDisabled(!model.HasTarget);
        if(Gw.Button("Place this effect"u8, ButtonStyle.Tinted, width: FullWidth))
            model.AddWaterEffect();
        Gw.Tooltip("At the character's feet, on the puddle if there is one. Each effect keeps its own freeze time; Brio's Object Editor changes it later"u8);
        ImGui.EndDisabled();
        if(model.HasWaterEffect && Gw.Button("Play the effects again"u8, ButtonStyle.Default, ButtonSize.Small, width: FullWidth))
            model.PlayWaterAgain();
        if(model.HasWater && Gw.Button("Remove the water"u8, ButtonStyle.Default, ButtonSize.Small, width: FullWidth))
            model.RemoveWater();
        if(model.WaterStatus.Length > 0)
            Note(model.WaterStatus);
        Note("Only you see it, and it is gone when you leave GPose.");
        Gw.EndSection();
    }

    private void WaterSlider(string title, float value, float min, float max, string format, Action<float> set)
    {
        Gw.BeginRow(title);
        ImGui.SetNextItemWidth(_control);
        if(KnobSlider(ref value, min, max, format))
        {
            set(Math.Clamp(value, min, max));
            model.PuddleChanged();
        }
        Gw.EndRow();
    }

    private static readonly string[] CameraAngleNames = CameraShots.Kinds.Select(x => x.Name).ToArray();
    private static readonly string[] MarkTools = ["Head", "Waist", "Knees", "Feet", "Horizon"];
    private static readonly string[] CameraSides = ["Where it is now", "In front"];
    // Which mark a click on the picture places: the body marks in order, then the horizon.
    private int _markTool;

    private void DrawCamera()
    {
        var c = model.Camera;
        Gw.BeginSection();
        int angle = Math.Clamp(c.Angle, 0, CameraShots.Kinds.Length - 1);
        Gw.BeginRow("Angle"u8);
        ImGui.SetNextItemWidth(_control);
        if(Gw.ComboBox(ref angle, CameraAngleNames))
            c.Angle = angle;
        Gw.EndRow();
        Note(CameraShots.Kinds[angle].Description);
        if(CameraShots.Kinds[angle].Turn != 0)
        {
            bool other = c.OtherSide;
            Gw.BeginRow("From the other side"u8);
            if(Switch(ref other))
                c.OtherSide = other;
            Gw.EndRow();
        }
        ImGui.BeginDisabled(c.Busy);
        if(Gw.Button("Place the camera"u8, ButtonStyle.Tinted, width: FullWidth))
        {
            _cameraFromLight = false;
            model.PlaceCamera();
        }
        ImGui.EndDisabled();
        bool relight = c.Relight;
        Gw.BeginRow("Light it again"u8, "Auto Light for the new view");
        if(Switch(ref relight))
            c.Relight = relight;
        Gw.EndRow();
        if(c.Relight)
        {
            var suits = ShotLighting.LightFor(CameraShots.Kinds[angle].Angle);
            bool suit = c.LightToSuit;
            Gw.BeginRow("Lighting to suit the angle"u8, Lighting.StyleNames[(int)suits.Light]);
            if(Switch(ref suit))
                c.LightToSuit = suit;
            Gw.EndRow();
            if(c.LightToSuit)
                Note(suits.Why + (model.Settings.Style == suits.Light ? "" : $" Changes the style from {Lighting.StyleNames[(int)model.Settings.Style]}; Undo, under the lights, puts it back."));
        }
        if(c.CanUndo && Gw.Button("Back to the camera before"u8, ButtonStyle.Default, ButtonSize.Small, width: FullWidth))
            model.UndoCamera();
        if(c.Status.Length > 0)
            Note(c.Status);
        Gw.EndSection();

        if(Gw.TreeNode("Match a picture##camera_match"u8))
        {
            DrawCameraMatch(c);
            Gw.TreePop();
        }
    }

    private void DrawCameraMatch(CameraStudio c)
    {
        Gw.BeginSection();
        if(c.Picture is null)
        {
            Note("Choose a drawing or photo with the camera angle you want. Mark where the character is on it, and the camera moves so yours is in the same place.");
            if(Gw.Button("Choose a picture…"u8, ButtonStyle.Tinted, width: FullWidth))
                model.ChooseCameraPicture();
            Gw.EndSection();
            return;
        }
        var texture = c.PictureTexture(out var problem);
        if(texture is null)
        {
            Note(problem ?? "Loading the picture…");
            if(Gw.Button("Choose another picture…"u8, ButtonStyle.Default, ButtonSize.Small, width: FullWidth))
                model.ChooseCameraPicture();
            Gw.EndSection();
            return;
        }

        Gw.BeginRow("Mark"u8);
        ImGui.SetNextItemWidth(_control);
        Gw.Segmented(ref _markTool, MarkTools);
        Gw.EndRow();
        Note(_markTool switch
        {
            0 => "Click the middle of the head.",
            1 => "Click the waist, where the belt would be.",
            2 => "Click between the knees.",
            3 => "Click the ground between the feet.",
            _ => "Click the horizon: where the camera's own height is. For a camera on the ground it is at the feet; for one at eye level, at the eyes.",
        });

        // The picture, as large as fits, to click on.
        float most = ImGui.GetContentRegionAvail().X;
        float tall = MathF.Min(most * texture.Height / texture.Width, 460 * Frame.Scale);
        var size = new Vector2(tall * texture.Width / texture.Height, tall);
        var at = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton("##camera_picture"u8, size);
        if(ImGui.IsItemClicked(ImGuiMouseButton.Left))
        {
            var uv = Vector2.Clamp((ImGui.GetMousePos() - at) / size, Vector2.Zero, Vector2.One);
            if(_markTool < 4)
            {
                c.Marks[(BodyMark)_markTool] = uv;
                // On to the next place that has no mark yet.
                for(int next = 1; next <= 4; next++)
                {
                    int tool = (_markTool + next) % 5;
                    if(tool == 4 ? c.Horizon is null : !c.Marks.ContainsKey((BodyMark)tool))
                    {
                        _markTool = tool;
                        break;
                    }
                }
            }
            else
                c.Horizon = uv.Y;
        }
        Gw.Tooltip("Right-click a mark to take it away."u8);
        if(ImGui.IsItemClicked(ImGuiMouseButton.Right))
        {
            var uv = (ImGui.GetMousePos() - at) / size;
            var nearest = c.Marks.OrderBy(x => Vector2.Distance(x.Value * size, uv * size)).FirstOrDefault();
            if(c.Marks.Count > 0 && Vector2.Distance(nearest.Value * size, uv * size) < 24 * Frame.Scale)
                c.Marks.Remove(nearest.Key);
            else if(c.Horizon is float h && MathF.Abs(h - uv.Y) * size.Y < 16 * Frame.Scale)
                c.Horizon = null;
        }
        var list = ImGui.GetWindowDrawList();
        list.AddImage(texture.Handle, at, at + size);
        c.DrawMarks(list, at, size, Frame.Scale);

        if(c.Horizon is not null)
        {
            float tilt = c.HorizonTilt;
            Gw.BeginRow("Horizon tilt"u8, "For a camera turned to one side");
            ImGui.SetNextItemWidth(_control);
            if(KnobSlider(ref tilt, -30, 30, "0°"))
                c.HorizonTilt = tilt;
            Gw.EndRow();
        }
        int lens = (int)c.Lens;
        Gw.BeginRow("Lens"u8);
        ImGui.SetNextItemWidth(_control);
        if(Gw.Segmented(ref lens, CameraShots.LensNames))
            c.Lens = (CameraLens)lens;
        Gw.EndRow();
        int side = c.FromFront ? 1 : 0;
        Gw.BeginRow("Camera side"u8);
        ImGui.SetNextItemWidth(_control);
        if(Gw.Segmented(ref side, CameraSides))
            c.FromFront = side == 1;
        Gw.EndRow();

        ImGui.BeginDisabled(c.Marks.Count < 1 || c.Busy);
        if(Gw.Button("Match the camera to the picture"u8, ButtonStyle.Tinted, width: FullWidth))
            model.MatchCamera();
        ImGui.EndDisabled();
        if(c.Marks.Count < 1)
            Note("Mark every part of the character you can see in the picture. The head, the feet and the horizon work best; the waist and knees help find the lens.");
        else if(c.Marks.Count == 1)
            Note("With one mark, the next part of the body is taken to be just outside the picture, as in a close shot of the feet. Mark the horizon too, so the camera's height is known.");

        bool guide = c.ShowGuide;
        Gw.BeginRow("Show it over the game"u8, "To line up the pose with it");
        if(Switch(ref guide))
            c.ShowGuide = guide;
        Gw.EndRow();
        if(c.ShowGuide)
        {
            float fade = c.GuideOpacity;
            Gw.BeginRow("How strong"u8);
            ImGui.SetNextItemWidth(_control);
            if(KnobSlider(ref fade, .05f, 1, "0.00"))
                c.GuideOpacity = fade;
            Gw.EndRow();
        }
        if(Gw.Button("Cut saved pictures to its shape"u8, ButtonStyle.Default, ButtonSize.Small, width: FullWidth))
            model.CutToCameraPicture();
        if(c.Marks.Count > 0 || c.Horizon is not null)
            if(Gw.Button("Clear the marks"u8, ButtonStyle.Default, ButtonSize.Small, width: FullWidth))
            {
                c.Marks.Clear();
                c.Horizon = null;
                _markTool = 0;
            }
        if(Gw.Button("Choose another picture…"u8, ButtonStyle.Default, ButtonSize.Small, width: FullWidth))
            model.ChooseCameraPicture();
        if(Gw.Button("Stop using this picture"u8, ButtonStyle.Default, ButtonSize.Small, width: FullWidth))
            c.ForgetPicture();
        Note("The picture is only shown here and over the game while posing. It is not copied or saved anywhere. It copies the camera, not the pose: pose the character with Brio as usual.");
        Gw.EndSection();
    }

    private void DrawOutline()
    {
        Gw.BeginSection();
        var names = model.Subjects;
        if(names.Length == 0)
            Note("No characters found yet. Wait for the scene to finish loading.");
        // One row for each character in the scene, each with its own color.
        for(int i = 0; i < names.Length; i++)
        {
            int color = model.OutlineOf(i);
            ImGui.PushID(i);
            Gw.BeginRow(names[i]);
            ImGui.SetNextItemWidth(_control);
            if(Gw.ComboBox(ref color, model.OutlineNames))
                model.SetOutline(i, color);
            Gw.EndRow();
            ImGui.PopID();
        }
        if(names.Length > 1)
        {
            // Shows a color only while everyone has the same one.
            int first = model.OutlineOf(0), everyone = first;
            for(int i = 1; i < names.Length && everyone >= 0; i++)
                if(model.OutlineOf(i) != first)
                    everyone = -1;
            Gw.BeginRow("Everyone"u8, everyone < 0 ? "Mixed colors" : default);
            ImGui.SetNextItemWidth(_control);
            int pick = Math.Max(everyone, 0);
            if(Gw.ComboBox(ref pick, model.OutlineNames))
                model.OutlineEveryone(pick);
            Gw.EndRow();
        }
        if(model.AnyOutline && Gw.Button("Remove all outlines"u8, ButtonStyle.Default, ButtonSize.Small, width: FullWidth))
            model.RemoveOutlines();
        Note("This is the game's own outline, so it has these colors and one thickness. It stays on when you hide the game's interface.");
        Gw.EndSection();
    }

    private void DrawPicture()
    {
        var b = model.Border;
        Gw.BeginSection();

        int shape = PictureBorders.IndexOf(b.Shape);
        Gw.BeginRow("Picture shape"u8);
        ImGui.SetNextItemWidth(_control);
        if(Gw.ComboBox(ref shape, ShapeNames))
            b.Shape = PictureBorders.Shapes[shape].Shape;
        Gw.Tooltip("Cuts the saved picture to this shape. While posing, the part that will be cut off is darkened."u8);
        Gw.EndRow();
        if(b.Shape == PictureShape.Custom)
        {
            float sw = b.ShapeWidth, sh = b.ShapeHeight;
            Gw.BeginRow("Shape width"u8);
            ImGui.SetNextItemWidth(_control);
            if(KnobSlider(ref sw, BorderSettings.MinShapeSide, BorderSettings.MaxShapeSide, "0.0"))
                b.ShapeWidth = Math.Clamp(sw, BorderSettings.MinShapeSide, BorderSettings.MaxShapeSide);
            Gw.EndRow();
            Gw.BeginRow("Shape height"u8);
            ImGui.SetNextItemWidth(_control);
            if(KnobSlider(ref sh, BorderSettings.MinShapeSide, BorderSettings.MaxShapeSide, "0.0"))
                b.ShapeHeight = Math.Clamp(sh, BorderSettings.MinShapeSide, BorderSettings.MaxShapeSide);
            Gw.EndRow();
            if(b.ShapeWidth != b.ShapeHeight && Gw.Button("Turn it sideways"u8, ButtonStyle.Default, ButtonSize.Small, width: FullWidth))
                (b.ShapeWidth, b.ShapeHeight) = (b.ShapeHeight, b.ShapeWidth);
        }
        if(b.Shape != PictureShape.Screen)
        {
            float at = b.Position;
            Gw.BeginRow("Crop position"u8);
            ImGui.SetNextItemWidth(_control);
            if(KnobSlider(ref at, -1, 1, "0.00"))
                b.Position = Math.Clamp(at, -1, 1);
            Gw.Tooltip("Slides the frame along the side that is cut: left to right on a wide screen, top to bottom on a tall one. 0 is the middle."u8);
            Gw.EndRow();
        }

        int kind = PictureBorders.IndexOf(b.Style);
        Gw.BeginRow("Border"u8);
        ImGui.SetNextItemWidth(_control);
        if(Gw.ComboBox(ref kind, BorderNames) && PictureBorders.Kinds[kind].Style != b.Style)
            b.Choose(kind);
        Gw.EndRow();
        var chosen = PictureBorders.Kinds[PictureBorders.IndexOf(b.Style)];
        Note(chosen.Description);

        if(b.Style != BorderStyle.None)
        {
            ColorRow(chosen.Second is null ? "Border color" : "First color", b.Color, v => b.Color = v, _ => { }, () => { });
            if(chosen.Second is not null)
                ColorRow("Second color", b.Second, v => b.Second = v, _ => { }, () => { });
            float width = b.Width;
            Gw.BeginRow("Border size"u8);
            ImGui.SetNextItemWidth(_control);
            if(KnobSlider(ref width, BorderSettings.MinWidth, BorderSettings.MaxWidth, "0.00"))
                b.Width = Math.Clamp(width, BorderSettings.MinWidth, BorderSettings.MaxWidth);
            Gw.Tooltip("Makes the whole border bigger or smaller: its distance from the edge, its length and its lines. 1 is the usual size."u8);
            Gw.EndRow();
        }
        int effect = LensEffects.IndexOf(b.Effect);
        Gw.BeginRow("Lens effect"u8);
        ImGui.SetNextItemWidth(_control);
        if(Gw.ComboBox(ref effect, EffectNames) && LensEffects.Kinds[effect].Effect != b.Effect)
            b.ChooseEffect(effect);
        Gw.Tooltip("Rain, mist, frost and other things on the lens or on a window in front of it. It lies under the border."u8);
        Gw.EndRow();
        var lens = LensEffects.Kinds[LensEffects.IndexOf(b.Effect)];
        if(b.Effect != LensEffect.None)
        {
            Note(lens.Description);
            float amount = b.Amount, size = b.EffectSize;
            Gw.BeginRow(b.Effect is LensEffect.Steam or LensEffect.Frost or LensEffect.LightLeak ? "Strength"u8 : b.Effect == LensEffect.Grain ? "Amount"u8 : "How many"u8);
            ImGui.SetNextItemWidth(_control);
            if(KnobSlider(ref amount, BorderSettings.MinAmount, BorderSettings.MaxAmount, "0.00"))
                b.Amount = Math.Clamp(amount, BorderSettings.MinAmount, BorderSettings.MaxAmount);
            Gw.EndRow();
            Gw.BeginRow(b.Effect == LensEffect.LightLeak ? "Reach"u8 : "Size"u8);
            ImGui.SetNextItemWidth(_control);
            if(KnobSlider(ref size, BorderSettings.MinEffectSize, BorderSettings.MaxEffectSize, "0.00"))
                b.EffectSize = Math.Clamp(size, BorderSettings.MinEffectSize, BorderSettings.MaxEffectSize);
            Gw.EndRow();
            if(lens.Color is not null)
                ColorRow("Effect color", b.EffectColor, v => b.EffectColor = v, _ => { }, () => { });
            if(b.Effect != LensEffect.Grain && Gw.Button("Lay it out differently"u8, ButtonStyle.Default, ButtonSize.Small, width: FullWidth))
                b.Pattern++;
        }
        DrawCameraOverlay(b);
        DrawStickers(b);
        if(b.Changes)
        {
            bool show = model.ShowBorder;
            Gw.BeginRow("Show it while posing"u8);
            if(Switch(ref show))
                model.ShowBorder = show;
            Gw.EndRow();
        }

        ImGui.BeginDisabled(model.PictureBusy);
        if(Gw.Button(b.Style != BorderStyle.None ? "Save picture with this border"u8 : b.Effect != LensEffect.None ? "Save picture with this effect"u8 : b.Shape != PictureShape.Screen ? "Save picture in this shape"u8 : "Save picture"u8, ButtonStyle.Tinted, icon: FontAwesomeIcon.Camera.ToIconString(), width: FullWidth))
            model.SavePicture();
        Gw.Tooltip("Hides the game's interface and every plugin window for a moment, so only the scene is saved"u8);
        ImGui.BeginDisabled(!b.Changes);
        if(Gw.Button(b.Style != BorderStyle.None ? "Add this border to a saved screenshot…"u8 : b.Effect != LensEffect.None ? "Add this effect to a saved screenshot…"u8 : "Cut a saved screenshot to this shape…"u8, ButtonStyle.Default, ButtonSize.Small, width: FullWidth))
            model.AddBorderToFile();
        Gw.Tooltip("Makes a copy with the border and effect. Your screenshot is not changed."u8);
        ImGui.EndDisabled();
        ImGui.EndDisabled();
        if(Gw.Button("Open the picture folder"u8, ButtonStyle.Plain, ButtonSize.Small))
            model.OpenPictureFolder();
        DrawStamping(b);
        if(model.PictureStatus.Length > 0)
            Note(model.PictureStatus);
        Note("The game's own screenshot key does not draw any of this by itself. Turn on Stamp new screenshots for a copy with it, or add it to a saved screenshot.");
        Gw.EndSection();
    }

    private void DrawCameraOverlay(BorderSettings b)
    {
        int overlay = PictureOverlays.IndexOf(b.Overlay);
        Gw.BeginRow("Camera overlay"u8);
        ImGui.SetNextItemWidth(_control);
        if(Gw.ComboBox(ref overlay, OverlayNames) && PictureOverlays.Kinds[overlay].Overlay != b.Overlay)
            b.ChooseOverlay(overlay);
        Gw.Tooltip("Marks and writing as a camera, a live stream or a magazine would show them. They lie under the border."u8);
        Gw.EndRow();
        if(b.Overlay == CameraOverlay.None)
            return;
        Note(PictureOverlays.Kinds[overlay].Description);
        if(PictureOverlays.ShowsText(b.Overlay))
            TextRow(b.Overlay == CameraOverlay.Magazine ? "Title" : "Text", b.OverlayText, v => b.OverlayText = v, PictureOverlays.MaxText);
        if(PictureOverlays.ShowsLine(b.Overlay))
            TextRow("Second line", b.OverlayLine, v => b.OverlayLine = v, PictureOverlays.MaxText);
        ColorRow("Overlay color", b.OverlayColor, v => b.OverlayColor = v, _ => { }, () => { });
        if(PictureOverlays.ShowsText(b.Overlay))
            Note("Letters are drawn as capitals. Numbers and . , : ' - / ! ? & + % # ( ) @ work too.");
    }

    private void DrawStickers(BorderSettings b)
    {
        var stickers = b.Stickers;
        int add = 0;
        Gw.BeginRow("Stickers"u8, stickers.Length > 0 ? $"{stickers.Length} of {PictureOverlays.MaxStickers}" : default);
        ImGui.SetNextItemWidth(_control);
        ImGui.BeginDisabled(stickers.Length >= PictureOverlays.MaxStickers);
        if(Gw.ComboBox(ref add, StickerNames) && add > 0)
        {
            var kind = PictureOverlays.Stickers[add - 1];
            if(kind.Shape == StickerShape.Picture)
                model.AddStickerPicture();
            else
            {
                var (x, y) = StickerSpots[stickers.Length % StickerSpots.Length];
                b.Stickers = [.. stickers, new Sticker(kind.Shape) { X = x, Y = y, Color = kind.Color, Size = kind.Shape == StickerShape.Bubble ? .28f : .18f, Text = kind.Shape == StickerShape.Bubble ? "HELLO!" : "" }];
            }
        }
        ImGui.EndDisabled();
        Gw.Tooltip("Hearts, stars, sparkles, a blossom, a speech bubble or a picture of your own, anywhere on the picture."u8);
        Gw.EndRow();

        void Replace(int i, Func<Sticker, Sticker> change)
        {
            var all = b.Stickers.ToArray();
            if(i < all.Length)
            {
                all[i] = change(all[i]);
                b.Stickers = all;
            }
        }
        for(int i = 0; i < stickers.Length; i++)
        {
            var k = stickers[i];
            int at = i;
            ImGui.PushID($"sticker{i}");
            string name = k.Shape == StickerShape.Picture ? Path.GetFileName(k.File ?? "") : PictureOverlays.Stickers[PictureOverlays.IndexOf(k.Shape)].Name;
            if(Gw.TreeNode($"{i + 1}. {name}##sticker"))
            {
                float x = k.X, y = k.Y, size = k.Size, turn = k.Turn, opacity = k.Opacity;
                Gw.BeginRow("Left to right"u8);
                ImGui.SetNextItemWidth(_control);
                if(KnobSlider(ref x, 0, 1, "0.00"))
                    Replace(at, s => s with { X = x });
                Gw.EndRow();
                Gw.BeginRow("Top to bottom"u8);
                ImGui.SetNextItemWidth(_control);
                if(KnobSlider(ref y, 0, 1, "0.00"))
                    Replace(at, s => s with { Y = y });
                Gw.EndRow();
                Gw.BeginRow("Size"u8);
                ImGui.SetNextItemWidth(_control);
                if(KnobSlider(ref size, Sticker.MinSize, Sticker.MaxSize, "0.00"))
                    Replace(at, s => s with { Size = size });
                Gw.EndRow();
                Gw.BeginRow("Turn"u8);
                ImGui.SetNextItemWidth(_control);
                if(KnobSlider(ref turn, -180, 180, "0°"))
                    Replace(at, s => s with { Turn = turn });
                Gw.EndRow();
                Gw.BeginRow("Opacity"u8);
                ImGui.SetNextItemWidth(_control);
                if(KnobSlider(ref opacity, .05f, 1, "0.00"))
                    Replace(at, s => s with { Opacity = opacity });
                Gw.EndRow();
                if(k.Shape != StickerShape.Picture)
                    ColorRow("Sticker color", k.Color, v => Replace(at, s => s with { Color = v }), _ => { }, () => { });
                if(k.Shape == StickerShape.Bubble)
                    TextRow("Words", k.Text, v => Replace(at, s => s with { Text = v }), Sticker.MaxText);
                bool over = k.OverBorder;
                Gw.BeginRow("Over the border"u8, over ? "Lies on top of the border" : "Lies under the border");
                if(Switch(ref over))
                    Replace(at, s => s with { OverBorder = over });
                Gw.EndRow();
                if(stickers.Length < PictureOverlays.MaxStickers && Gw.Button("Add one more like it"u8, ButtonStyle.Default, ButtonSize.Small, width: FullWidth))
                    b.Stickers = [.. b.Stickers, k with { X = Math.Clamp(k.X + .08f, 0, 1), Y = Math.Clamp(k.Y + .08f, 0, 1) }];
                if(Gw.Button("Remove this sticker"u8, ButtonStyle.Default, ButtonSize.Small, width: FullWidth))
                    b.Stickers = [.. b.Stickers.Where((_, j) => j != at)];
                Gw.TreePop();
            }
            ImGui.PopID();
        }
        if(stickers.Length > 1 && Gw.Button("Remove all stickers"u8, ButtonStyle.Plain, ButtonSize.Small))
            b.Stickers = [];
    }

    private void DrawStamping(BorderSettings b)
    {
        bool stamp = model.StampScreenshots;
        Gw.BeginRow("Stamp new screenshots"u8, "A copy of every screenshot the game saves, with all of this on it");
        if(Switch(ref stamp))
            model.StampScreenshots = stamp;
        Gw.EndRow();
        if(!stamp)
            return;
        bool only = model.StampOnlyPosing;
        Gw.BeginRow("Only while posing"u8);
        if(Switch(ref only))
            model.StampOnlyPosing = only;
        Gw.EndRow();
        var folders = model.StampFolders;
        Note(folders.Count == 0 ? "No screenshot folder was found to watch." : "Watching " + string.Join(" and ", folders) + ". The copies go to Pictures, PortraitLight; your screenshots are not changed.");
        if(!b.Changes)
            Note("Nothing is stamped until you choose a shape, border, effect, overlay or sticker.");
        if(Gw.Button(model.ExtraStampFolder is null ? "Also watch a ReShade or GShade folder…"u8 : "Watch a different extra folder…"u8, ButtonStyle.Default, ButtonSize.Small, width: FullWidth))
            model.ChooseStampFolder();
        if(model.ExtraStampFolder is not null && Gw.Button("Stop watching the extra folder"u8, ButtonStyle.Plain, ButtonSize.Small))
            model.ForgetStampFolder();
        if(model.StampedCount > 0)
            Note($"{model.StampedCount} stamped so far.");
    }

    private void TextRow(string title, string value, Action<string> set, int most)
    {
        Gw.BeginRow(title);
        ImGui.SetNextItemWidth(_control);
        string text = value;
        if(ImGui.InputText("##" + title, ref text, most))
            set(text);
        Gw.EndRow();
    }

    private void BackdropSlider(string title, float value, float min, float max, string format, Action<float> set)
    {
        Gw.BeginRow(title);
        ImGui.SetNextItemWidth(_control);
        if(KnobSlider(ref value, min, max, format))
        {
            set(Math.Clamp(value, min, max));
            model.BackdropChanged();
        }
        Gw.EndRow();
    }

    private void DrawRearLights(Settings s)
    {
        Slider("Color on the face", s.FaceColor, 0, 1, "0.00", v => s.FaceColor = v);
        // The last entry only shows up once the colors match none of the pairs.
        int pair = RearLights.PairOf(s), choice = s.RearFromScene ? 0 : pair < 0 ? RearChoices.Length - 1 : pair + 1;
        Gw.BeginRow("Rear colors"u8);
        ImGui.SetNextItemWidth(_control);
        if(Gw.ComboBox(ref choice, RearChoices.AsSpan(0, s.RearFromScene || pair >= 0 ? RearChoices.Length - 1 : RearChoices.Length)) && choice <= RearLights.Pairs.Length)
        {
            s.RearFromScene = choice == 0;
            if(choice > 0)
                (s.RearLeft, s.RearRight) = (RearLights.Pairs[choice - 1].Left, RearLights.Pairs[choice - 1].Right);
            model.SettingsChanged(false);
        }
        Gw.EndRow();

        if(s.RearFromScene)
        {
            if(model.Palette is { } palette)
            {
                Gw.BeginRow("Found left and right"u8);
                float line = ImGui.GetCursorScreenPos().Y;
                Swatch("Left", palette.Left); NextInRow(line);
                Swatch("Right", palette.Right);
                Gw.EndRow();
            }
            if(Gw.Button("Sample the scene again"u8, ButtonStyle.Default, ButtonSize.Small, width: FullWidth))
                model.SampleColors();
            Note("Each rear light takes the strongest glow on its side of the picture. The colors stay fixed until you sample again. " + model.ColorStatus);
            return;
        }

        RearColor("Left color", s.RearLeft, v => s.RearLeft = v);
        RearColor("Right color", s.RearRight, v => s.RearRight = v);
        if(s.RearLeft != s.RearRight && Gw.Button("Swap left and right colors"u8, ButtonStyle.Default, ButtonSize.Small, width: FullWidth))
        {
            (s.RearLeft, s.RearRight) = (s.RearRight, s.RearLeft);
            model.SettingsChanged(false);
        }
    }

    private void RearColor(string title, uint rgb, Action<uint> set) => ColorRow(title, rgb, set, model.SettingsChanged, model.EndDrag);

    private void ColorRow(string title, uint rgb, Action<uint> set, Action<bool> changed, Action committed)
    {
        ImGui.PushID(title);
        Gw.BeginRow(title);
        ImGui.SetNextItemWidth(_control);
        var color = new Vector4(RearLights.ToColor(rgb), 1);
        if(Gw.ColorField(ref color, alpha: false))
        {
            set(RearLights.ToRgb(new(color.X, color.Y, color.Z)));
            changed(true);
        }
        if(Gw.Committed)
            committed();
        Gw.EndRow();
        ImGui.PopID();
    }

    private void DrawAdjust()
    {
        var s = model.Settings;
        Gw.BeginSection();
        int level = Settings.NearestLevel(s.Brightness);
        ImGui.SetNextItemWidth(FullWidthPixels);
        if(Gw.Segmented(ref level, BrightnessSteps))
        {
            s.Brightness = Settings.BrightnessLevels[level];
            model.SettingsChanged(false);
        }
        Gw.Tooltip("Quick brightness steps, closer together at the dim end. The slider below goes in between and up to 5."u8);
        Slider("Brightness", s.Brightness, 0, 5, "0.00", v => s.Brightness = v);
        Slider("Fill", s.Fill, 0, 1, "0.00", v => s.Fill = v);
        Slider("Rim", s.Rim, 0, 2, "0.00", v => s.Rim = v);
        Slider("Distance", s.Distance, .25f, 4, "0.00", v => s.Distance = v);
        Slider("Key height", s.Elevation, -30, 80, "0°", v => s.Elevation = v);
        Slider("Warmth", s.Warmth, -1, 1, "0.00", v => s.Warmth = v);
        Slider("Tint", s.Tint, -1, 1, "0.00", v => s.Tint = v);
        Slider("Background light", s.Background, 0, Settings.MaxBackground, s.Background > 0 ? "0.00" : "Off", v => s.Background = v);
        Gw.Tooltip("A light behind the character that points away from them, at the wall or scenery behind. High key turns it on"u8);
        Gw.EndSection();
    }

    private void DrawColor()
    {
        var s = model.Settings;
        Gw.BeginSection();
        bool auto = s.AutoColor;
        Gw.BeginRow("Auto Color"u8, "Picks light colors from the character and background"u8);
        if(Switch(ref auto))
        {
            s.AutoColor = auto;
            model.InvalidateColors();
            model.SettingsChanged(false);
        }
        Gw.EndRow();

        if(s.AutoColor)
        {
            int mode = (int)s.ColorMode;
            Gw.BeginRow("Aim"u8);
            ImGui.SetNextItemWidth(_control);
            if(Gw.ComboBox(ref mode, ColorModes))
            {
                s.ColorMode = (ColorMode)mode;
                model.InvalidateColors();
                model.SettingsChanged(false);
            }
            Gw.EndRow();
            if(s.Style == Style.DoubleRim)
                Note("Colors the face light and the fill. The rear lights have their own colors under Lighting.");
            Slider("Strength", s.AutoColorStrength, 0, 1, "0.00", v => s.AutoColorStrength = v);

            if(model.Palette is { } palette)
            {
                Gw.BeginRow("Sampled colors"u8);
                float line = ImGui.GetCursorScreenPos().Y;
                Swatch("Character", palette.Character); NextInRow(line);
                Swatch("Background", palette.Background); NextInRow(line);
                Swatch("Key", palette.Key); NextInRow(line);
                Swatch("Fill", palette.Fill); NextInRow(line);
                Swatch("Rim", palette.Rim);
                Gw.EndRow();
            }

            if(Gw.Button("Sample the scene again"u8, ButtonStyle.Default, ButtonSize.Small, width: FullWidth))
                model.SampleColors();
            Note(model.ColorStatus);

            bool guides = model.ShowSampleGuides;
            Gw.BeginRow("Show where it sampled"u8);
            if(Switch(ref guides))
                model.ShowSampleGuides = guides;
            Gw.EndRow();
            Note("Native game UI and other characters in the picture can affect the colors. They stay fixed until sampled again.");
        }
        Gw.EndSection();
    }

    private void DrawLamps()
    {
        var lamps = model.Lamps;
        if(lamps.Length == 0)
            return;

        Gw.BeginSection();
        for(int i = 0; i < lamps.Length; i++)
        {
            ImGui.PushID(i);
            Gw.BeginRow(lamps[i].Role, lamps[i].Detail);
            float line = ImGui.GetCursorScreenPos().Y;
            Swatch("Color in the game", lamps[i].Color);
            NextInRow(line);
            if(lamps[i].Edited)
            {
                if(Gw.IconButton(FontAwesomeIcon.Undo.ToIconString(), ButtonStyle.Default, ButtonSize.Small, "Drop what you changed by hand: put this light back in the setup, with this tab's color and brightness"u8))
                    model.ResetLamp(i);
                NextInRow(line);
            }
            if(Gw.IconButton(FontAwesomeIcon.PencilAlt.ToIconString(), ButtonStyle.Default, ButtonSize.Small, "Edit this light in Scene: color, type, texture, shadows, position"u8))
            {
                model.SelectLamp(i);
                SceneRequested?.Invoke();
            }
            NextInRow(line);
            bool enabled = lamps[i].Enabled;
            if(Switch(ref enabled))
                model.SetLampEnabled(i, enabled);
            Gw.EndRow();
            ImGui.PopID();
        }

        if(model.Rig is { Lamps.Length: > 0 } rig)
            Diagram(rig);
        Note("You can move or change a light by hand, and it stays that way, also with Live follow. Recalculate, and settings that place the lights such as Style and Distance, put moved lights back.");
        if(!model.Settings.Focus)
            Note("Light on a wall? Much of it often comes from the rim light, which stands behind the character. Focus on the character narrows every light at once.");
        Gw.EndSection();
    }

    private void DrawPresets()
    {
        var presets = model.Presets;
        Gw.BeginSection();

        float button = 64 * Frame.Scale, gap = ImGui.GetStyle().ItemSpacing.X;
        if(presets.Length > 0)
        {
            _preset = Math.Clamp(_preset, 0, presets.Length - 1);
            ImGui.SetNextItemWidth(FullWidthPixels - button - gap);
            Gw.ComboBox(ref _preset, presets);
            ImGui.SameLine();
            if(Gw.Button("Load"u8, width: 64))
                model.LoadPreset(_preset);
        }

        ImGui.SetNextItemWidth(FullWidthPixels - button - gap);
        Gw.TextField(ref _presetName, "Preset name"u8, maxLength: 80);
        ImGui.SameLine();
        if(Gw.Button("Save"u8, width: 64))
            model.SavePreset(_presetName);

        if(Gw.Button("Import presets from 0.3 and earlier"u8, ButtonStyle.Plain, ButtonSize.Small))
            model.ImportOlderPresets();
        Gw.Tooltip("Copies them. Nothing is overwritten or removed."u8);
        Gw.EndSection();
    }

    private void DrawAdvanced()
    {
        if(!Gw.TreeNode("Advanced"u8))
            return;

        var s = model.Settings;
        Gw.BeginSection();

        int placement = (int)s.Alignment;
        Gw.BeginRow("Placement"u8);
        ImGui.SetNextItemWidth(_control);
        if(Gw.ComboBox(ref placement, Placements))
        {
            s.Alignment = (Alignment)placement;
            model.SettingsChanged(false);
        }
        Gw.EndRow();
        if(s.Alignment == Alignment.World)
            Note("World placement stays put until you recalculate.");

        int camera = model.CameraIndex;
        Gw.BeginRow("Camera"u8);
        ImGui.SetNextItemWidth(_control);
        if(Gw.ComboBox(ref camera, model.Cameras))
            model.SelectCamera(camera);
        Gw.EndRow();
        Note("Choosing a camera switches Brio's view to it.");

        bool manual = model.Manual;
        Gw.BeginRow("Aim at a fixed point"u8, "World coordinates instead of a character"u8);
        if(Switch(ref manual))
            model.Manual = manual;
        Gw.EndRow();
        if(model.Manual)
        {
            var target = model.ManualTarget;
            ImGui.SetNextItemWidth(FullWidthPixels);
            if(ImGui.InputFloat3("##manual_target"u8, ref target))
            {
                model.ManualTarget = target;
                model.SettingsChanged(false);
            }
            Slider("Subject size", model.ManualSize, .3f, 8, "0.0", v => model.ManualSize = v);
        }
        Gw.EndSection();
        Gw.TreePop();
    }

    private void DrawAbout()
    {
        if(!Gw.TreeNode("License, credits and source"u8))
            return;

        Gw.BeginCard();
        Note($"Portrait Light {PluginIdentity.Release}, an unofficial modified Brio build. Brio: Minmoose, Asgard and contributors. Portrait Light modifications: 2026.");
        Note("Interface: Glasswork, copyright 2026 XeldarAlz and contributors, MIT license.");
        Note("Free software; modification and redistribution permitted under the applicable licenses. NO WARRANTY, including MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See LICENSE, NOTICE.md, CREDITS.md and LICENSES in this plugin folder.");
        Note($"Brio declares GPLv3 and one of its source files declares AGPLv3. Both notices are kept and this build follows both; see NOTICE.md. Matching source: PortraitLight-source-{PluginIdentity.Release}.zip beside the binary download.");
        if(Gw.Button("Source and releases"u8, size: ButtonSize.Small))
            model.OpenLink(PluginIdentity.RepositoryUrl + "/releases");
        ImGui.SameLine();
        if(Gw.Button("Report a problem"u8, size: ButtonSize.Small))
            model.OpenLink(PluginIdentity.IssuesUrl);
        Gw.EndCard();
        Gw.TreePop();
    }

    private void DrawFooter()
    {
        if(!model.InGPose)
            return;

        float gap = ImGui.GetStyle().ItemSpacing.X;
        Gw.TextWrapped(model.Status, TextRole.Footnote, Frame.Look.SecondaryLabel);

        float width = ImGui.GetContentRegionAvail().X;
        ImGui.BeginDisabled(!model.HasTarget);
        if(Gw.Button(model.HasRig ? "Recalculate"u8 : "Auto Light"u8, ButtonStyle.Prominent, icon: FontAwesomeIcon.Lightbulb.ToIconString(), width: width * .56f / Frame.Scale))
            model.AutoLight();
        ImGui.SameLine();
        bool follow = model.Follow;
        if(Switch(ref follow, "Live follow"))
            model.Follow = follow;
        ImGui.EndDisabled();

        float third = (width - gap * 2) / 3 / Frame.Scale;
        ImGui.BeginDisabled(!model.HasRig);
        if(Gw.Button(model.Hidden ? "Show"u8 : "Hide"u8, size: ButtonSize.Small, width: third))
            model.ToggleHidden();
        Gw.Tooltip("Compare with and without the lights"u8);
        ImGui.EndDisabled();
        ImGui.SameLine();
        ImGui.BeginDisabled(!model.CanUndo);
        if(Gw.Button("Undo"u8, size: ButtonSize.Small, width: third))
            model.Undo();
        ImGui.EndDisabled();
        Gw.Tooltip("Goes back one change to the lights or the lighting settings, up to 30 times: Auto Light, a slider, a style, a preset, Remove. Moving a light by hand in Scene is undone with Brio's own undo"u8);
        ImGui.SameLine();
        ImGui.BeginDisabled(!model.HasRig);
        if(Gw.Button("Remove"u8, size: ButtonSize.Small, width: third))
            model.Remove();
        ImGui.EndDisabled();
    }

    private static float FullWidthPixels => MathF.Max(1, ImGui.GetContentRegionAvail().X);
    private static float FullWidth => FullWidthPixels / Frame.Scale;

    // A row starts its controls part-way down the line, which plain SameLine does not return to.
    private static void NextInRow(float line)
    {
        ImGui.SameLine();
        ImGui.SetCursorScreenPos(new Vector2(ImGui.GetCursorScreenPos().X, line));
    }

    private static void Note(string text) => Gw.TextWrapped(text, TextRole.Footnote, Frame.Look.SecondaryLabel);

    // Glasswork fills knobs with the ink for text on the accent, which is nearly black on gold and gets lost on a
    // dark panel. Dark looks use the label color for knobs instead.
    private static bool Switch(ref bool value, string label = "")
    {
        var (look, ink) = LightKnob();
        bool changed = Gw.Toggle(ref value, label);
        look.OnAccent = ink;
        return changed;
    }

    private static bool KnobSlider(ref float value, float min, float max, string format)
    {
        var (look, ink) = LightKnob();
        bool changed = Gw.Slider(ref value, min, max, format: format);
        look.OnAccent = ink;
        return changed;
    }

    private static (Look Look, Color Ink) LightKnob()
    {
        var look = Frame.Look;
        var ink = look.OnAccent;
        if(!look.IsLight)
            look.OnAccent = look.Label.WithAlpha(1f);
        return (look, ink);
    }


    private void Toggle(string title, string? detail, bool value, Action<bool> set)
    {
        Gw.BeginRow(title, detail ?? "");
        if(Switch(ref value))
        {
            set(value);
            model.SettingsChanged(false);
        }
        Gw.EndRow();
    }

    private void Slider(string title, float value, float min, float max, string format, Action<float> set)
    {
        Gw.BeginRow(title);
        ImGui.SetNextItemWidth(_control);
        if(KnobSlider(ref value, min, max, format))
        {
            set(Math.Clamp(value, min, max));
            model.SettingsChanged(true);
        }
        if(Gw.Committed)
            model.EndDrag();
        Gw.EndRow();
    }

    private static void Swatch(string name, Vector3 color)
    {
        float size = Frame.Look.ControlHeightSmall * Frame.Scale;
        ImGui.Dummy(new Vector2(size));
        var center = (ImGui.GetItemRectMin() + ImGui.GetItemRectMax()) * .5f;
        var draw = ImGui.GetWindowDrawList();
        draw.AddCircleFilled(center, size * .34f, new Color(color.X, color.Y, color.Z).ToAbgr());
        draw.AddCircle(center, size * .34f, Frame.Look.Separator.WithAlpha(1f).ToAbgr());
        Gw.Tooltip($"{name}: {MathF.Round(color.X * 255):0}, {MathF.Round(color.Y * 255):0}, {MathF.Round(color.Z * 255):0}");
    }

    // Top view with the face pointing down the page, toward where the camera usually is.
    private static void Diagram(Rig rig)
    {
        var look = Frame.Look;
        float scale = Frame.Scale, radius = 58 * scale;
        float width = FullWidthPixels;
        ImGui.Dummy(new Vector2(width, radius * 2 + 34 * scale));
        var center = (ImGui.GetItemRectMin() + ImGui.GetItemRectMax()) * .5f;
        var draw = ImGui.GetWindowDrawList();
        uint line = look.Separator.WithAlpha(1f).ToAbgr(), ink = look.Label.ToAbgr(), soft = look.SecondaryLabel.ToAbgr();

        draw.AddCircle(center, radius, line);
        draw.AddCircleFilled(center, 8 * scale, soft);
        draw.AddTriangleFilled(center + new Vector2(-5, 7) * scale, center + new Vector2(5, 7) * scale, center + new Vector2(0, 14) * scale, soft);

        var right = Vector3.Normalize(Vector3.Cross(rig.Up, rig.Front));
        float max = MathF.Max(.01f, rig.Lamps.Max(x => Vector3.Distance(x.Position, rig.Target)));
        foreach(var lamp in rig.Lamps)
        {
            var offset = (lamp.Position - rig.Target) / max * radius;
            var position = center + new Vector2(Vector3.Dot(offset, right), Vector3.Dot(offset, rig.Front));
            draw.AddLine(center, position, line, 1.5f * scale);
            var peak = MathF.Max(.01f, MathF.Max(lamp.Color.X, MathF.Max(lamp.Color.Y, lamp.Color.Z)));
            var color = lamp.Color / peak;
            draw.AddCircleFilled(position, 7 * scale, new Color(color.X, color.Y, color.Z).ToAbgr());
            draw.AddCircle(position, 7 * scale, ink);
            var size = ImGui.CalcTextSize(lamp.Role);
            bool left = position.X < center.X;
            draw.AddText(position + new Vector2(left ? -size.X - 11 * scale : 11 * scale, -size.Y * .5f), ink, lamp.Role);
        }
        Gw.Tooltip("Seen from above; the arrow is the way the rig faces. Height is not shown."u8);
    }
}
