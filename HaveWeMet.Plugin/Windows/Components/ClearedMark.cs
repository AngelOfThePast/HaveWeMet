using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Colors;
using HaveWeMet.Domain;

namespace HaveWeMet.Windows.Components;

public static class ClearedMark
{
    public const uint DefaultColorId = 0;
    private const float IconShare = 0.7f;

    public static Vector4 Color
    {
        get
        {
            var colorId = ServiceContext.ConfigService.GetConfig().ClearedColorId;
            return colorId == DefaultColorId ? ImGuiColors.HealerGreen : Sheets.GetUiColorAsVector4(colorId);
        }
    }

    public static void DrawInPillRow()
    {
        var icon = ServiceContext.ConfigService.GetConfig().ClearedIcon;
        if (!TagIcon.Has(icon.Type))
            return;

        ImGui.SameLine();
        var rowHeight = DefaultTagLabel.RowHeight;
        ListIconStrip.Draw([icon], Color, rowHeight, rowHeight * IconShare);
    }
}
