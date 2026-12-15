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

namespace Brio.UI.Controls.Editors;

public class LightEditor
{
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

        switch(light->EmissionType)
        {
            case LightType.SpotLight:
                ImBrio.CenterNextElementWithPadding(15);
                ImGui.SliderFloat("###lightAngle"u8, ref light->SpotLightAngleDegrees, 0.0f, 180.0f, "%0.0f Degrees"u8);
                ImBrio.AttachToolTip("Spot Light Angle");

                ImBrio.CenterNextElementWithPadding(15);
                ImGui.SliderFloat("###lightSmothing"u8, ref light->AngularFalloffDegrees, 0.0f, 180.0f, "%0.0f Degrees"u8);
                ImBrio.AttachToolTip("Spot Light Smothing");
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

        // Falloff Power
        ImBrio.CenterNextElementWithPadding(15);
        ImGui.DragFloat("###falloffPower"u8, ref light->FalloffFactor, 0.01f, 0.0f, 1000.0f);
        ImBrio.AttachToolTip("Light Falloff Factor Power");

        // Range
        ImBrio.CenterNextElementWithPadding(15);
        if(ImGui.DragFloat("###lightRange"u8, ref light->Range, 0.1f, 0, 900))
            Capability.GameLight.NeedsUpdate = true;
        ImBrio.AttachToolTip("Light Range");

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

        ImGui.SetNextItemWidth(listWidth - (70 * scale));
        ImGui.InputTextWithHint("###light_texture_custom", "Game path to any .tex file", ref Capability.CustomTexturePath, 260);
        ImGui.SameLine();
        if(ImGui.Button("Apply###light_texture_apply", new Vector2(-1, 0)) || (ImGui.IsItemFocused() && ImGui.IsKeyPressed(ImGuiKey.Enter)))
        {
            var path = LightTextureLibrary.Normalize(Capability.CustomTexturePath);
            if(path is null)
                Capability.TextureError = "Enter a game path ending in .tex, not a file on disk.";
            else if(!Brio.DataManager.FileExists(path))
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
