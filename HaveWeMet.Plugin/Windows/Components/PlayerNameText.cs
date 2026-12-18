using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using HaveWeMet.Models;

namespace HaveWeMet.Windows.Components;

public static class PlayerNameText
{
    #region Fields

    public const float ListOffset = -2f;
    private const float PillRowIconShare = 0.7f;

    #endregion

    #region Methods

    public static void Draw(Player player, float offset = ListOffset, string? displayName = null)
    {
        MoveOverSelectable(offset);
        var lineHeight = ImGui.GetTextLineHeight();
        if (ListIconStrip.Draw(player.ListIcons, player.PlayerListNameColor, lineHeight, lineHeight))
        {
            ImGui.SameLine();
        }

        Helper.TextColored(player.PlayerListNameColor, displayName ?? player.Name);
    }

    public static void DrawUnknown(string name, float offset = ListOffset)
    {
        MoveOverSelectable(offset);
        ImGui.TextUnformatted(name);
    }

    public static void DrawInPillRow(Player player, float offset, float centerShift = 0f)
    {
        MoveOverSelectable(offset, centerShift);
        var rowHeight = DefaultTagLabel.RowHeight;
        if (ListIconStrip.Draw(player.ListIcons, player.PlayerListNameColor, rowHeight, rowHeight * PillRowIconShare))
        {
            ImGui.SameLine();
            ImGui.SetCursorPosY(ImGui.GetCursorPosY() + centerShift);
        }

        DefaultTagLabel.Text(player.Name, player.PlayerListNameColor);
    }

    public static void DrawUnknownInPillRow(string name, float offset, float centerShift = 0f)
    {
        MoveOverSelectable(offset, centerShift);
        DefaultTagLabel.Text(name);
    }

    public static float WidthInPillRow(Player player)
    {
        var iconsWidth = ListIconStrip.Width(player.ListIcons.Count, DefaultTagLabel.RowHeight * PillRowIconShare);
        var iconsGap = iconsWidth > 0f ? ImGui.GetStyle().ItemSpacing.X : 0f;
        return iconsWidth + iconsGap + DefaultTagLabel.TextWidth(player.Name);
    }

    private static void MoveOverSelectable(float offset, float centerShift = 0f)
    {
        LineLayout.SameLineAt(offset / ImGuiHelpers.GlobalScale);
        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + centerShift);
    }

    #endregion
}
