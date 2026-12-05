using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using HaveWeMet.Models;

namespace HaveWeMet.Windows.Components;

public static class PlayerNameText
{
    public const float ListOffset = -10f;

    public static void Draw(Player player, float offset = ListOffset)
    {
        MoveOverSelectable(offset);
        using (ImRaii.PushFont(UiBuilder.IconFont))
            ImGui.TextColored(player.PlayerListNameColor, player.PlayerListIconString);

        ImGui.SameLine();
        Helper.TextColored(player.PlayerListNameColor, player.Name);
    }

    public static void DrawUnknown(string name, float offset = ListOffset)
    {
        MoveOverSelectable(offset);
        ImGui.TextUnformatted(name);
    }

    private static void MoveOverSelectable(float offset) => ImGuiHelpers.ScaledRelativeSameLine(offset / ImGuiHelpers.GlobalScale);
}
