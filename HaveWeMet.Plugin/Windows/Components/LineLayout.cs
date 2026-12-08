using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace HaveWeMet.Windows.Components;

public static class LineLayout
{
    public static void SameLineAt(float offset)
    {
        var lineStart = ImGui.GetCursorPosX();
        ImGui.SameLine();
        ImGui.SetCursorPosX(lineStart + (offset * ImGuiHelpers.GlobalScale));
    }
}
