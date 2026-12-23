using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Colors;

namespace HaveWeMet;

public static class ClearedMark
{
    #region Fields

    private const float IconShare = 0.7f;

    #endregion

    #region Drawing

    public static void DrawInPillRow(uint territory_id)
    {
        var look = Look(territory_id);
        if (TagIcon.Has(look.DutyIcon.Type))
        {
            ImGui.SameLine();
            var rowHeight = DefaultTagLabel.RowHeight;
            ListIconStrip.Draw([new ListIcon(look.DutyIcon)], ColorOf(look.DutyColorId), rowHeight, rowHeight * IconShare);
        }
    }

    #endregion

    #region Layout

    public static float WidthInPillRow(uint territory_id)
    {
        var hasIcon = TagIcon.Has(Look(territory_id).DutyIcon.Type);
        return hasIcon ? ImGui.GetStyle().ItemSpacing.X + ListIconStrip.Width(1, DefaultTagLabel.RowHeight * IconShare) : 0f;
    }

    #endregion

    #region Answers

    public static Vector4 Color(uint territory_id) => ColorOf(Look(territory_id).DutyColorId);

    public static Vector4 ColorOf(uint color_id)
    {
        return color_id == ClearSettings.NoColorId ? ImGuiColors.HealerGreen : Sheets.GetUiColorAsVector4(color_id);
    }

    #endregion

    #region Helpers

    private static ClearSettings Look(uint territory_id)
    {
        var settings = DutySettings.ClearsFor(territory_id);
        return settings.Use ? settings : ClearSettings.BuiltIn;
    }

    #endregion
}
