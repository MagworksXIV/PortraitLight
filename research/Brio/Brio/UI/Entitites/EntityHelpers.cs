using Brio.Entities.Core;
using Brio.PortraitLight;
using Brio.UI.Controls.Stateless;
using Brio.UI.Widgets.Core;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using System.Linq;
using System.Numerics;

namespace Brio.UI.Entitites;

public static class EntityHelpers
{
    // Portrait Light: the parts of DrawEntitySection, so a window can spread the widgets over columns.
    public static void DrawQuickIcons(Entity? entity)
    {
        if(entity is null || !entity.IsAttached)
            return;

        using(ImRaii.Disabled(entity.IsLoading))
        using(ImRaii.PushId($"quickicons_{entity.Id}"))
        {
            WidgetHelpers.DrawQuickIcons(entity.Capabilities);
        }
    }

    public static FlowSection[] GetSections(Entity? entity)
    {
        if(entity is null || !entity.IsAttached || entity.IsWidgetBodyHidden)
            return [];

        return [.. entity.Capabilities
            .Where(x => x.Widget?.Flags.HasFlag(WidgetFlags.DrawBody) == true)
            .Select(x => new FlowSection(x.Widget!.GetType().Name, () =>
            {
                // An earlier button may have removed the entity during this frame.
                if(!x.Entity.IsAttached)
                    return;

                using(ImRaii.Disabled(x.Entity.IsLoading))
                using(ImRaii.PushId($"bodies_{x.Entity.Id}"))
                    WidgetHelpers.DrawBody(x.Widget);
            }))];
    }

    public static void DrawEntitySection(Entity? entity, SectionFlow flow)
    {
        if(entity is not null && entity.IsAttached)
        {
            var capabilities = entity.Capabilities;

            if(entity.IsLoading)
            {
                DrawSpinner();
            }

            using(ImRaii.Disabled(entity.IsLoading))
            {
                using(ImRaii.PushId($"quickicons_{entity.Id}"))
                {
                    WidgetHelpers.DrawQuickIcons(capabilities);
                }
            }

            if(entity.IsWidgetBodyHidden is false)
            {
                ImBrio.VerticalPadding(2f);
                ImGui.Separator();
                ImBrio.VerticalPadding(2f);

                using(var s = ImRaii.PushStyle(ImGuiStyleVar.ChildBorderSize, 0f))
                using(var child = ImRaii.Child("###entitySection", new Vector2(-1, -1), false))
                {
                    if(child.Success)
                    {
                        s.Pop();
                        flow.Draw(entity.Id.ToString(), GetSections(entity));
                    }
                }
            }
        }
    }

    private static float spinnerAngle = 0;
    public static void DrawSpinner()
    {
        var cursor = ImGui.GetCursorPos();
        ImGui.SetCursorPosX((ImGui.GetWindowWidth() / 2) - 24);
        ImGui.SetCursorPosY((ImGui.GetWindowHeight() / 2) - 24);
        ImBrio.Spinner(ref spinnerAngle);
        ImGui.SetCursorPos(cursor);
    }
}
