using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace HaveWeMet;

public static class ListIconStrip
{
    #region Fields

    private const float IconGap = 2f;

    #endregion

    #region Properties

    public static string[] SlotNames => Enumerable.Range(1, PlayerConfig.ListIconSlotCount)
                                                  .Select(s => string.Format(Language.IconSlot, s))
                                                  .ToArray();

    #endregion

    #region Drawing

    public static bool Draw(IReadOnlyList<ListIcon> icons, Vector4 symbol_color, float row_height, float icon_size)
    {
        if (icons.Count == 0)
        {
            return false;
        }

        var step = icon_size + (IconGap * ImGuiHelpers.GlobalScale);
        var min = ImGui.GetCursorScreenPos();
        var top = min.Y + ((row_height - icon_size) / 2f);
        var color = ImGui.GetColorU32(symbol_color);
        for (var index = 0; index < icons.Count; index++)
        {
            var iconMin = new Vector2(min.X + (index * step), top);
            PickedIcon.Draw(icons[index].Icon.Type, icons[index].Icon.Id, iconMin, icon_size, color);
            var reason = icons[index].Reason;
            if (reason != null && ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(iconMin, iconMin + new Vector2(icon_size, icon_size)))
            {
                ImGui.SetTooltip(reason);
            }
        }

        ImGui.Dummy(new Vector2(Width(icons.Count, icon_size), row_height));
        return true;
    }

    #endregion

    #region Layout

    public static float Width(int icon_count, float icon_size)
    {
        return icon_count == 0 ? 0f : (icon_count * (icon_size + (IconGap * ImGuiHelpers.GlobalScale))) - (IconGap * ImGuiHelpers.GlobalScale);
    }

    #endregion
}
