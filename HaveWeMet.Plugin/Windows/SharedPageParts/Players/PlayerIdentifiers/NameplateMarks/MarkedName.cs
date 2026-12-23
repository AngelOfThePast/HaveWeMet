using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Glasswork.Backend;

namespace HaveWeMet;

public static class MarkedName
{
    #region Fields

    private const float MarkGap = 6f;

    #endregion

    #region Drawing

    public static void Draw(string player_name, string? name_tooltip, IReadOnlyList<PlayerMark> marks, float row_height)
    {
        var gap = MarkGap * ImGuiHelpers.GlobalScale;
        foreach (var mark in Drawn(marks.Take(MarkRule.SlotsPerSide)))
        {
            DrawMark(mark, row_height);
            ImGui.SameLine(0f, gap);
        }

        DefaultTagLabel.Text(player_name, null, row_height);
        if (name_tooltip != null)
        {
            Gw.Tooltip(name_tooltip);
        }

        foreach (var mark in Drawn(marks.Skip(MarkRule.SlotsPerSide)))
        {
            ImGui.SameLine(0f, gap);
            DrawMark(mark, row_height);
        }
    }

    private static void DrawMark(PlayerMark mark, float row_height)
    {
        DefaultTagLabel.Text(PlayerNameplateService.GlyphOf(mark.Slot.Shape), ColorOf(mark.Slot), row_height);
        Gw.Tooltip(mark.RuleName);
    }

    #endregion

    #region Layout

    public static float Width(string player_name, IReadOnlyList<PlayerMark> marks)
    {
        var gap = MarkGap * ImGuiHelpers.GlobalScale;
        return DefaultTagLabel.TextWidth(player_name) + Drawn(marks).Sum(m => DefaultTagLabel.TextWidth(PlayerNameplateService.GlyphOf(m.Slot.Shape)) + gap);
    }

    #endregion

    #region Answers

    public static Vector4 ColorOf(MarkSlot slot)
    {
        return slot.ColorId == 0 ? ImGui.GetStyle().Colors[(int)ImGuiCol.Text] : Sheets.GetUiColorAsVector4(slot.ColorId);
    }

    #endregion

    #region Helpers

    private static IEnumerable<PlayerMark> Drawn(IEnumerable<PlayerMark> marks)
    {
        return marks.Where(m => m.Slot.Shape != NameplateMarkShape.None);
    }

    #endregion
}
