using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace HaveWeMet;

public static class PlayerNameText
{
    #region Fields

    public const float ListOffset = -2f;
    private const float PillRowIconShare = 0.7f;

    #endregion

    #region Methods

    public static void Draw(Player shown_player, float offset = ListOffset, string? display_name = null)
    {
        MoveOverSelectable(offset);
        var lineHeight = ImGui.GetTextLineHeight();
        if (ListIconStrip.Draw(shown_player.ListIcons, shown_player.PlayerListNameColor, lineHeight, lineHeight))
        {
            ImGui.SameLine();
        }

        Helper.TextColored(shown_player.PlayerListNameColor, display_name ?? shown_player.Name);
    }

    public static void DrawUnknown(string player_name, float offset = ListOffset)
    {
        MoveOverSelectable(offset);
        ImGui.TextUnformatted(player_name);
    }

    public static void DrawInPillRow(Player shown_player, float offset, float center_shift = 0f)
    {
        MoveOverSelectable(offset, center_shift);
        var rowHeight = DefaultTagLabel.RowHeight;
        if (ListIconStrip.Draw(shown_player.ListIcons, shown_player.PlayerListNameColor, rowHeight, rowHeight * PillRowIconShare))
        {
            ImGui.SameLine();
            ImGui.SetCursorPosY(ImGui.GetCursorPosY() + center_shift);
        }

        DefaultTagLabel.Text(shown_player.Name, shown_player.PlayerListNameColor);
    }

    public static void DrawUnknownInPillRow(string player_name, float offset, float center_shift = 0f)
    {
        MoveOverSelectable(offset, center_shift);
        DefaultTagLabel.Text(player_name);
    }

    public static float WidthInPillRow(Player shown_player)
    {
        var iconsWidth = ListIconStrip.Width(shown_player.ListIcons.Count, DefaultTagLabel.RowHeight * PillRowIconShare);
        var iconsGap = iconsWidth > 0f ? ImGui.GetStyle().ItemSpacing.X : 0f;
        return iconsWidth + iconsGap + DefaultTagLabel.TextWidth(shown_player.Name);
    }

    private static void MoveOverSelectable(float offset, float center_shift = 0f)
    {
        LineLayout.SameLineAt(offset / ImGuiHelpers.GlobalScale);
        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + center_shift);
    }

    #endregion
}
