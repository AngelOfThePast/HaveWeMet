using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Colors;
using HaveWeMet.Domain;
using HaveWeMet.Models;

namespace HaveWeMet.Windows.Components;

public static class ClearedMark
{
    #region Fields

    private const float IconShare = 0.7f;

    #endregion

    #region Methods

    public static float WidthInPillRow(uint territoryId) =>
        TagIcon.Has(Look(territoryId).DutyIcon.Type) ? ImGui.GetStyle().ItemSpacing.X + ListIconStrip.Width(1, DefaultTagLabel.RowHeight * IconShare) : 0f;

    public static Vector4 Color(uint territoryId) => ColorOf(Look(territoryId).DutyColorId);

    public static Vector4 ColorOf(uint colorId) =>
        colorId == ClearSettings.NoColorId ? ImGuiColors.HealerGreen : Sheets.GetUiColorAsVector4(colorId);

    public static void DrawInPillRow(uint territoryId)
    {
        var look = Look(territoryId);
        if (!TagIcon.Has(look.DutyIcon.Type))
        {
            return;
        }

        ImGui.SameLine();
        var rowHeight = DefaultTagLabel.RowHeight;
        ListIconStrip.Draw([new ListIcon(look.DutyIcon)], ColorOf(look.DutyColorId), rowHeight, rowHeight * IconShare);
    }

    private static ClearSettings Look(uint territoryId)
    {
        var settings = DutySettings.ClearsFor(territoryId);
        return settings.Use ? settings : ClearSettings.BuiltIn;
    }

    #endregion
}
