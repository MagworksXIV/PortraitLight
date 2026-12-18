using Brio.Capabilities.World;
using Brio.Game.World.Interop;
using Brio.Game.World.Lights;
using Brio.Input;
using Brio.Services;
using Brio.UI.Controls.Core;
using Brio.UI.Controls.Stateless;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using System;
using System.Numerics;
using LightTextureEntry = PortraitLight.Core.LightTextureEntry;
using CustomLightTextureInfo = PortraitLight.Core.CustomLightTextureInfo;
using LightTextureImage = PortraitLight.Core.LightTextureImage;
using LightPattern = PortraitLight.Core.LightPattern;

namespace Brio.UI.Controls.Editors;

public class LightEditor
{
    // Portrait Light: the game ignores Scale on spot and point lights; on flat lights it is the size of the panel.
    public static unsafe bool UsesScale(IGameLight light)
        => light.GameLight == null || light.GameLight->RenderLight == null
            || light.GameLight->RenderLight->EmissionType is not (LightType.SpotLight or LightType.PointLight);

    public static unsafe void DrawAdvancedShadows(LightRenderingCapability Capability)
    {
        var light = Capability.GameLight.GameLight != null ? Capability.GameLight.GameLight->RenderLight : null;
        if(light == null) return;

        // Falloff Mode
        ImGui.Text("Light Falloff Mode:"u8);
        ImBrio.CenterNextElementWithPadding(15);
        if(ImGui.BeginCombo("###falloffMode"u8, $"{light->FalloffType.ToString()}"))
        {
            foreach(var value in Enum.GetValues<FalloffType>())
            {
                if(ImGui.Selectable(value.ToString(), light->FalloffType == value))
                {
                    light->FalloffType = value;
                }
            }
            ImGui.EndCombo();
        }
        ImBrio.AttachToolTip("Light Falloff Mode");

        // Shadows
        //

        ImGui.Text("Character Shadow Range:"u8);
        ImBrio.CenterNextElementWithPadding(15);
        ImGui.DragFloat("###shadowRange"u8, ref light->CharacterShadowRange, 0.1f, 0.001f, 1000.0f);

        ImGui.Text("Shadow Plane Near:"u8);
        ImBrio.CenterNextElementWithPadding(15);
        ImGui.DragFloat("###shadowNear"u8, ref light->ShadowPlaneNear, 0.01f, 0.001f, 1000.0f);

        ImGui.Text("Shadow Plane Far:"u8);
        ImBrio.CenterNextElementWithPadding(15);
        ImGui.DragFloat("###shadowFar"u8, ref light->ShadowPlaneFar, 0.01f, 0.001f, 1000.0f);
    }

    public static unsafe void DrawAdvancedSettings(LightRenderingCapability Capability)
    {
        var light = Capability.GameLight.GameLight != null ? Capability.GameLight.GameLight->RenderLight : null;
        if(light == null) return;

        ImBrio.VerticalPadding(5);
        ImGui.Text("Falloff Mode / Power & Light Range"u8);


        ImBrio.VerticalPadding(5);
    }

    public static unsafe void DrawLightProperties(LightRenderingCapability Capability)
    {

        //
        // Hedder Buttons


        //ImGui.SameLine();

        //if(ImBrio.FontIconButtonRight("reset", FontAwesomeIcon.Undo, 1, "Reset Light Properties", Capability.HasOverride))
        //{
        //    Capability.Reset();
        //}

        //
        // Body 

        var light = Capability.GameLight.GameLight != null ? Capability.GameLight.GameLight->RenderLight : null;
        if(light == null) return;

        if(Capability.SelectedLightType == -1)
        {
            switch(light->EmissionType)
            {
                case LightType.SpotLight:
                    Capability.SelectedLightType = 0;
                    break;
                case LightType.PointLight:
                    Capability.SelectedLightType = 1;
                    break;
                case LightType.FlatLight:
                    Capability.SelectedLightType = 2;
                    break;
                case LightType.WorldLight:
                    Capability.SelectedLightType = 3;
                    break;
            }
        }

        if(ImBrio.ButtonSelectorStrip("light_type", Vector2.Zero, ref Capability.SelectedLightType, ["Spot", "Point", "Flat", "World"]))
        {
            switch(Capability.SelectedLightType)
            {
                case 0:
                    light->EmissionType = LightType.SpotLight;
                    break;
                case 1:
                    light->EmissionType = LightType.PointLight;
                    break;
                case 2:
                    light->EmissionType = LightType.FlatLight;
                    break;
                case 3:
                    light->EmissionType = LightType.WorldLight;
                    break;
            }
        }

        var texturedSpot = light->EmissionType is LightType.SpotLight && Capability.TexturePath is not null;

        switch(light->EmissionType)
        {
            case LightType.SpotLight:
                ImBrio.CenterNextElementWithPadding(15);
                var coneChanged = ImGui.SliderFloat("###lightAngle"u8, ref light->SpotLightAngleDegrees, 0.0f, LightPattern.MaxAngle, "%0.0f Degrees"u8);
                ImBrio.AttachToolTip("Spot Light Angle");

                ImBrio.CenterNextElementWithPadding(15);
                coneChanged |= ImGui.SliderFloat("###lightSmothing"u8, ref light->AngularFalloffDegrees, 0.0f, LightPattern.MaxCone, "%0.0f Degrees"u8);
                ImBrio.AttachToolTip("Spot Light Smoothing: a soft edge added outside the angle.\nThe game stops at 175 degrees for both together.");

                // A wider cone throws the pattern further out, where Range would cut it off.
                if(coneChanged && texturedSpot)
                    Capability.FitRangeToPattern(growOnly: true);
                break;

            case LightType.FlatLight:
                float spacing = ImGui.GetStyle().ItemInnerSpacing.X;
                float padding = 10f;
                float full = ImGui.GetContentRegionAvail().X - ImGui.GetStyle().WindowPadding.X - padding;
                float half = (full - spacing) / 2;

                ImBrio.CenterNextElementWithPadding(15);
                using(ImRaii.ItemWidth(half))
                {
                    ImGui.SliderAngle("###lightAngle_x"u8, ref light->FlatLightSkewAngleDegrees.X, -90, 90);
                    ImBrio.AttachToolTip("Flat Light X");

                    ImGui.SameLine(0, spacing);

                    ImGui.SliderAngle("###lightAngle_y"u8, ref light->FlatLightSkewAngleDegrees.Y, -90, 90);
                    ImBrio.AttachToolTip("Flat Light Y");
                }

                ImBrio.CenterNextElementWithPadding(15);
                ImGui.SliderFloat("###lightAngleSlider"u8, ref light->AngularFalloffDegrees, 0.0f, 180.0f, "%0.0f Degrees"u8);
                ImBrio.AttachToolTip("Flat Light Falloff");
                break;
        }

        if(light->EmissionType is LightType.SpotLight or LightType.FlatLight)
            DrawLightTexture(Capability);

        if(texturedSpot)
            DrawPatternSize(Capability, light);

        // Falloff Power
        ImBrio.CenterNextElementWithPadding(15);
        ImGui.DragFloat("###falloffPower"u8, ref light->FalloffFactor, 0.01f, 0.0f, 1000.0f);
        ImBrio.AttachToolTip("Light Falloff Factor Power\n0 cuts the light off hard at its range; 1 fades it out towards the range.");

        // Range
        ImBrio.CenterNextElementWithPadding(15);
        if(ImGui.DragFloat("###lightRange"u8, ref light->Range, 0.1f, 0, 900))
            Capability.GameLight.NeedsUpdate = true;
        ImBrio.AttachToolTip("Light Range\nNothing further than this from the light is lit, so a low range cuts a texture off.");

        //

        ImBrio.VerticalPadding(5);
        ImBrio.SeparatorText("Color & Intensity");

        var color = Vector3.SquareRoot(light->Color / 6);
        ImBrio.CenterNextElementWithPadding(15);
        if(ImGui.ColorEdit3("###colorEdit3"u8, ref color, ImGuiColorEditFlags.Hdr))
        {
            light->Color = color * color * 6;
        }
        ImBrio.AttachToolTip("Light Color");

        var intensity = light->Intensity;
        ImBrio.CenterNextElementWithPadding(15);
        if(ImGui.DragFloat("###intensity"u8, ref intensity, 0.01f, 0.0f, 100.0f))
        {
            light->Intensity = intensity;
        }
        ImBrio.AttachToolTip("Intensity");

        //

        ImBrio.VerticalPadding(5);
        ImBrio.SeparatorText("Shadows & Reflections");

        var flag = light->LightFlags.HasFlag(LightFlags.Reflection);
        if(ImGui.Checkbox("Enable Material Reflections"u8, ref flag))
        {
            light->LightFlags ^= LightFlags.Reflection;
        }

        bool[] bools =
        [
            light->LightFlags.HasFlag(LightFlags.CharaShadow),
            light->LightFlags.HasFlag(LightFlags.ObjectShadow),
            light->LightFlags.HasFlag(LightFlags.Dynamic),
        ];
        if(ImBrio.ToggleSelecterStrip("shadows_enable", Vector2.Zero, ref bools, ["Character", "Object", "Dynamic"], "Shadows"))
        {
            SetFlag(light, LightFlags.CharaShadow, bools[0]);
            SetFlag(light, LightFlags.ObjectShadow, bools[1]);
            SetFlag(light, LightFlags.Dynamic, bools[2]);

            static void SetFlag(LightRenderObject* light, LightFlags flag, bool enabled)
            {
                if(enabled) light->LightFlags |= flag;
                else light->LightFlags &= ~flag;
            }
        }
    }

    // Portrait Light: the size of a spot light's pattern, and a range that reaches all of it.
    private static unsafe void DrawPatternSize(LightRenderingCapability Capability, LightRenderObject* light)
    {
        var size = LightPattern.SizeFor(light->SpotLightAngleDegrees, light->AngularFalloffDegrees);
        ImBrio.CenterNextElementWithPadding(15);
        var width = ImGui.CalcItemWidth();
        if(ImGui.SliderFloat("###light_pattern_size"u8, ref size, LightPattern.MinSize, LightPattern.MaxSize, "Pattern size: %.2f"u8))
        {
            (light->SpotLightAngleDegrees, light->AngularFalloffDegrees) = LightPattern.ForSize(size, light->AngularFalloffDegrees);
            Capability.FitRangeToPattern(growOnly: true);
        }
        ImBrio.AttachToolTip("Scales the whole texture, by changing the angle.\n1.00 makes it as wide as its distance from the light; move the light back to go larger.\nTo stretch only the width or height, use a Flat light and its Scale.");

        ImBrio.CenterNextElementWithPadding(15);
        if(ImGui.Button("Reach the whole pattern###light_pattern_fit", new Vector2(width, 0)))
            Capability.FitRangeToPattern(growOnly: false);
        ImBrio.AttachToolTip($"Sets the range so the ground and walls under the texture are lit, up to {LightPattern.MaxReach:0}.\nUse it after moving or turning the light.");
    }

    // Portrait Light: project a game texture through a spot or flat light (a "gobo").
    private static void DrawLightTexture(LightRenderingCapability Capability)
    {
        var current = Capability.TexturePath;
        var label = $"Texture: {LightTextureLibrary.DisplayName(current)}";

        ImBrio.CenterNextElementWithPadding(15);
        var width = ImGui.CalcItemWidth();
        if(ImGui.Button($"{label}###light_texture_button", new Vector2(width, 0)))
        {
            Capability.TextureError = null;
            ImGui.OpenPopup("light_texture_popup");
        }

        if(current is not null && ImGui.IsItemClicked(ImGuiMouseButton.Right))
            Capability.SetTexture(null);

        ImBrio.AttachToolTip(current is null
            ? "Shine the light through a game texture, such as a window or a leaf pattern.\nAim the light at the subject to see the pattern."
            : $"{current}\nClick to choose another texture. Right-click to remove it.");

        DrawLightTexturePopup(Capability, current);
    }

    private static void DrawLightTexturePopup(LightRenderingCapability Capability, string? current)
    {
        using var popup = ImRaii.Popup("light_texture_popup");
        if(!popup.Success)
            return;

        var scale = ImGuiHelpers.GlobalScale;
        var rowHeight = 40f * scale;
        var listWidth = 360f * scale;

        if(ImGui.IsWindowAppearing())
            ImGui.SetKeyboardFocusHere();
        ImGui.SetNextItemWidth(listWidth);
        ImGui.InputTextWithHint("###light_texture_search", "Search", ref Capability.TextureSearch, 128);

        if(ImGui.Selectable("None###light_texture_none", current is null))
        {
            Capability.SetTexture(null);
            ImGui.CloseCurrentPopup();
        }

        var search = Capability.TextureSearch.Trim();
        using(var list = ImRaii.Child("###light_texture_list", new Vector2(listWidth, rowHeight * 8.5f), true))
        {
            if(list.Success)
            {
                CustomLightTextureInfo? deleteEntry = null;
                foreach(var picture in Capability.CustomTextures.Entries)
                {
                    if(search.Length > 0 && !picture.Name.Contains(search, StringComparison.OrdinalIgnoreCase))
                        continue;

                    var clicked = DrawCustomTextureRow(Capability, picture, current, rowHeight, out var delete);
                    if(delete)
                        deleteEntry = picture;
                    else if(clicked)
                    {
                        if(!Capability.CustomTextures.IsRegistered(picture.GamePath))
                            Capability.TextureError = "Custom light textures need Penumbra to be running.";
                        else if(Capability.SetTexture(picture.GamePath))
                            ImGui.CloseCurrentPopup();
                        else
                            Capability.TextureError = "The game did not accept this texture.";
                    }
                }

                if(deleteEntry is not null)
                    Capability.CustomTextures.Delete(deleteEntry);

                foreach(var entry in LightTextureLibrary.Entries)
                {
                    if(search.Length > 0
                        && !entry.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
                        && !entry.Path.Contains(search, StringComparison.OrdinalIgnoreCase))
                        continue;

                    if(DrawLightTextureRow(Capability, entry, current, rowHeight))
                    {
                        if(Capability.SetTexture(entry.Path))
                            ImGui.CloseCurrentPopup();
                        else
                            Capability.TextureError = "The game did not accept this texture.";
                    }
                }
            }
        }

        DrawPictureControls(Capability, listWidth);

        ImGui.SetNextItemWidth(listWidth - (70 * scale));
        ImGui.InputTextWithHint("###light_texture_custom", "Game path to any .tex file", ref Capability.CustomTexturePath, 260);
        ImGui.SameLine();
        if(ImGui.Button("Apply###light_texture_apply", new Vector2(-1, 0)) || (ImGui.IsItemFocused() && ImGui.IsKeyPressed(ImGuiKey.Enter)))
        {
            var path = LightTextureLibrary.Normalize(Capability.CustomTexturePath);
            if(path is null)
                Capability.TextureError = "Enter a game path ending in .tex, not a file on disk.";
            else if(!Brio.DataManager.FileExists(path) && !Capability.CustomTextures.IsRegistered(path))
                Capability.TextureError = "That texture is not in the game data.";
            else if(Capability.SetTexture(path))
            {
                Capability.TextureError = null;
                ImGui.CloseCurrentPopup();
            }
            else
                Capability.TextureError = "The game did not accept this texture.";
        }

        if(Capability.TextureError is not null)
        {
            using(ImRaii.PushColor(ImGuiCol.Text, UIConstants.GizmoRed))
                ImGui.TextWrapped(Capability.TextureError);
        }

        using(ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
            ImGui.Text("Texture list from Ktisis (GPL-3.0)."u8);
    }

    // Portrait Light: turn a picture on disk into a light texture. The picture never leaves the computer.
    private static void DrawPictureControls(LightRenderingCapability Capability, float width)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var service = Capability.CustomTextures;

        ImGui.SetNextItemWidth(90 * scale);
        using(var combo = ImRaii.Combo("###light_picture_size", $"{LightRenderingCapability.PictureSize} px"))
        {
            if(combo.Success)
                foreach(var size in LightTextureImage.Sizes)
                    if(ImGui.Selectable($"{size} px", size == LightRenderingCapability.PictureSize))
                        LightRenderingCapability.PictureSize = size;
        }
        ImBrio.AttachToolTip("Texture size. 512 px suits most pictures; 1024 px keeps fine detail but uses about 5.5 MB.");

        ImGui.SameLine();
        ImGui.Checkbox("B&W###light_picture_grey", ref LightRenderingCapability.PictureGrayscale);
        ImBrio.AttachToolTip("Black and white: the light keeps its own colour and the picture only shapes it.");
        ImGui.SameLine();
        ImGui.Checkbox("Invert###light_picture_invert", ref LightRenderingCapability.PictureInvert);
        ImBrio.AttachToolTip("Swap light and dark, so a dark shape on a light background lets the shape through.");
        ImGui.SameLine();
        ImGui.Checkbox("Keep shape###light_picture_keep", ref LightRenderingCapability.PictureKeepProportions);
        ImBrio.AttachToolTip("On: add black bars so the picture is not stretched. Off: stretch it to a square.");

        var canConvert = service.PenumbraAvailable && !service.IsBusy;
        using(ImRaii.Disabled(!canConvert))
        {
            if(ImGui.Button(service.IsBusy ? "Converting…###light_picture_button" : "Make texture from a picture…###light_picture_button", new Vector2(width, 0)))
            {
                Capability.TextureError = null;
                UIManager.Instance.FileDialogManager.OpenFileDialog("Choose a picture for the light###light_picture_dialog",
                    "Pictures{.png,.jpg,.jpeg,.bmp,.gif,.tif,.tiff,.webp}",
                    (success, paths) =>
                    {
                        if(success && paths.Count == 1)
                            Capability.CreateTextureFromPicture(paths[0]);
                    }, 1, LightRenderingCapability.LastPictureFolder, true);
            }
        }
        if(ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip(service.PenumbraAvailable
            ? "White lets light through, black blocks it and colours tint it. Transparent parts count as black.\nThe converted texture is kept in Portrait Light's settings folder; right-click it in the list to delete it."
            : "Needs Penumbra, with Penumbra integration switched on in Brio's settings.\nThe game loads your picture through a temporary Penumbra redirect.");

        if(Capability.PictureStatus is not null && Capability.TextureError is null)
        {
            using(ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
                ImGui.TextWrapped(Capability.PictureStatus);
        }
    }

    private static bool DrawCustomTextureRow(LightRenderingCapability Capability, CustomLightTextureInfo picture, string? current, float rowHeight, out bool delete)
    {
        delete = false;
        var start = ImGui.GetCursorPos();
        var clicked = ImGui.Selectable($"###light_picture_{picture.FileName}", picture.GamePath == current, ImGuiSelectableFlags.None, new Vector2(0, rowHeight));
        var visible = ImGui.IsItemVisible();
        ImBrio.AttachToolTip($"{picture.GamePath}\nYour picture. Right-click to delete it.");

        using(var menu = ImRaii.ContextPopupItem($"light_picture_menu_{picture.FileName}"))
        {
            if(menu.Success && ImGui.MenuItem($"Delete \"{picture.Name}\""))
                delete = true;
        }

        if(visible)
        {
            var thumb = new Vector2(rowHeight - 4, rowHeight - 4);
            ImGui.SetCursorPos(start + new Vector2(2, 2));
            try
            {
                var texture = Capability.CustomTextures.Thumbnail(picture);
                if(texture is null)
                    ImGui.Dummy(thumb);
                else
                    ImGui.Image(texture.GetWrapOrEmpty().Handle, thumb);
            }
            catch
            {
                ImGui.Dummy(thumb);
            }

            var textX = start.X + rowHeight + ImGui.GetStyle().ItemSpacing.X;
            ImGui.SetCursorPos(new Vector2(textX, start.Y + 2));
            ImGui.Text(picture.Name);
            ImGui.SetCursorPos(new Vector2(textX, start.Y + 2 + ImGui.GetTextLineHeight()));
            using(ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
                ImGui.Text("Your picture");
        }

        ImGui.SetCursorPos(start + new Vector2(0, rowHeight + ImGui.GetStyle().ItemSpacing.Y));
        return clicked;
    }

    private static bool DrawLightTextureRow(LightRenderingCapability Capability, LightTextureEntry entry, string? current, float rowHeight)
    {
        var start = ImGui.GetCursorPos();
        var clicked = ImGui.Selectable($"###light_texture_{entry.Path}", entry.Path == current, ImGuiSelectableFlags.None, new Vector2(0, rowHeight));
        var visible = ImGui.IsItemVisible();
        ImBrio.AttachToolTip(entry.Path);

        if(visible)
        {
            var thumb = new Vector2(rowHeight - 4, rowHeight - 4);
            ImGui.SetCursorPos(start + new Vector2(2, 2));
            try
            {
                var wrap = Capability.TextureProvider.GetFromGame(entry.Path).GetWrapOrEmpty();
                ImGui.Image(wrap.Handle, thumb);
            }
            catch
            {
                ImGui.Dummy(thumb);
            }

            var textX = start.X + rowHeight + ImGui.GetStyle().ItemSpacing.X;
            ImGui.SetCursorPos(new Vector2(textX, start.Y + 2));
            ImGui.Text(entry.Name);
            ImGui.SetCursorPos(new Vector2(textX, start.Y + 2 + ImGui.GetTextLineHeight()));
            using(ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
                ImGui.Text(entry.Path);
        }

        ImGui.SetCursorPos(start + new Vector2(0, rowHeight + ImGui.GetStyle().ItemSpacing.Y));
        return clicked;
    }

    public static unsafe void DrawLightTransformHeader(LightTransformCapability Capability)
    {
        var overlayOpen = Capability.OverlayOpen;
        if(ImBrio.FontIconButton($"overlay_{Capability.Entity.Id}", overlayOpen ? FontAwesomeIcon.EyeSlash : FontAwesomeIcon.Eye, overlayOpen ? "Close Overlay" : "Open Overlay"))
        {
            Capability.OverlayOpen = !overlayOpen;
        }

        ImBrio.VerticalSeparator(24);

        if(ImBrio.ToggelFontIconButton($"save_{Capability.Entity.Id}", FontAwesomeIcon.BookBookmark, new Vector2(25, 0), false, tooltip: "Light Presets"))
        {
            ImGui.OpenPopup($"DrawPresetPopup");
        }

        FileUIHelpers.DrawPresetPopup(PresetType.Light, Capability.Entity);

        ImBrio.VerticalSeparator(24);

        if(ImBrio.FontIconButton($"undo_{Capability.Entity.Id}", FontAwesomeIcon.Reply, "Undo", Capability.CanUndo) || (InputManagerService.ActionKeysPressedLastFrame(InputAction.Posing_Undo) && Capability.CanUndo))
        {
            Capability.Undo();
        }

        ImGui.SameLine();

        if(ImBrio.FontIconButton($"redo_{Capability.Entity.Id}", FontAwesomeIcon.Share, "Redo", Capability.CanRedo) || (InputManagerService.ActionKeysPressedLastFrame(InputAction.Posing_Redo) && Capability.CanRedo))
        {
            Capability.Redo();
        }

        ImBrio.VerticalSeparator(24);

        if(ImBrio.ToggelFontIconButton($"###togglegizmo_{Capability.Entity.Id}", FontAwesomeIcon.CompressArrowsAlt, Vector2.Zero, Capability.IsAdvancedGismoVisible, tooltip: Capability.IsAdvancedGismoVisible ? "Disable Advanced Gizmo" : "Enable Advanced Gizmo"))
        {
            Capability.IsAdvancedGismoVisible = !Capability.IsAdvancedGismoVisible;
        }

        ImGui.SameLine();

        if(ImBrio.ToggelFontIconButton("togglelight", FontAwesomeIcon.Lightbulb, Vector2.Zero, Capability.GameLight.IsVisible, tooltip: Capability.GameLight.IsVisible ? "Turn Light Off" : "Turn Light On"))
        {
            Capability.GameLight.ToggleLight();
        }

        ImGui.SameLine();

        if(ImBrio.FontIconButtonRight($"reset_{Capability.Entity.Id}", FontAwesomeIcon.Undo, 1, "Reset Light Transform", Capability.HasOverride))
        {
            Capability.Reset();
        }
    }
}
