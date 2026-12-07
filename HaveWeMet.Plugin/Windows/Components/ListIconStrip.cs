using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using HaveWeMet.Models;

namespace HaveWeMet.Windows.Components;

public static class ListIconStrip
{
    public static readonly string[] SlotNames = Enumerable.Range(1, PlayerConfig.ListIconSlotCount).Select(slot => $"Slot {slot}").ToArray();

    private const float IconGap = 2f;

    public static bool Draw(IReadOnlyList<TagIconChoice> icons, Vector4 symbolColor, float rowHeight, float iconSize)
    {
        if (icons.Count == 0)
            return false;

        var step = iconSize + (IconGap * ImGuiHelpers.GlobalScale);
        var min = ImGui.GetCursorScreenPos();
        var top = min.Y + ((rowHeight - iconSize) / 2f);
        var color = ImGui.GetColorU32(symbolColor);
        for (var index = 0; index < icons.Count; index++)
            TagIcon.Draw(icons[index].Type, icons[index].Id, new Vector2(min.X + (index * step), top), iconSize, color);

        ImGui.Dummy(new Vector2((icons.Count * step) - (IconGap * ImGuiHelpers.GlobalScale), rowHeight));
        return true;
    }
}
