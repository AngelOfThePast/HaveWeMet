using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using HaveWeMet.Models;

namespace HaveWeMet.Windows.Components;

public static class ListIconStrip
{
    #region Fields

    public static readonly string[] SlotNames = Enumerable.Range(1, PlayerConfig.ListIconSlotCount).Select(slot => $"Slot {slot}").ToArray();
    private const float IconGap = 2f;

    #endregion

    #region Methods

    public static bool Draw(IReadOnlyList<ListIcon> icons, Vector4 symbolColor, float rowHeight, float iconSize)
    {
        if (icons.Count == 0)
        {
            return false;
        }

        var step = iconSize + (IconGap * ImGuiHelpers.GlobalScale);
        var min = ImGui.GetCursorScreenPos();
        var top = min.Y + ((rowHeight - iconSize) / 2f);
        var color = ImGui.GetColorU32(symbolColor);
        for (var index = 0; index < icons.Count; index++)
        {
            var iconMin = new Vector2(min.X + (index * step), top);
            TagIcon.Draw(icons[index].Icon.Type, icons[index].Icon.Id, iconMin, iconSize, color);
            ShowReasonOnHover(icons[index].Reason, iconMin, iconSize);
        }

        ImGui.Dummy(new Vector2(Width(icons.Count, iconSize), rowHeight));
        return true;
    }

    public static float Width(int iconCount, float iconSize) =>
        iconCount == 0 ? 0f : (iconCount * (iconSize + (IconGap * ImGuiHelpers.GlobalScale))) - (IconGap * ImGuiHelpers.GlobalScale);

    private static void ShowReasonOnHover(string? reason, Vector2 iconMin, float iconSize)
    {
        if (reason != null && ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(iconMin, iconMin + new Vector2(iconSize, iconSize)))
        {
            ImGui.SetTooltip(reason);
        }
    }

    #endregion
}
