using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet;

public static class PickedIcon
{
    #region Fields

    private const float SymbolShare = 0.8f;

    #endregion

    #region Drawing

    public static void Draw(TagIconType icon_type, uint icon_id, Vector2 min, float icon_size, uint? symbol_color = null)
    {
        switch (icon_type)
        {
            case TagIconType.Game:
                GameIcon.Draw(icon_id, min, icon_size);
                break;
            case TagIconType.Region:
                UldIcon.DrawRegion(icon_id, min, icon_size);
                break;
            case TagIconType.Area:
                UldIcon.DrawArea(icon_id, min, icon_size);
                break;
            case TagIconType.Uld:
                UldIcon.Draw(icon_id, min, icon_size);
                break;
            case TagIconType.FontAwesome:
                DrawSymbol((FontAwesomeIcon)icon_id, min, icon_size, symbol_color ?? ImGui.GetColorU32(ImGuiCol.Text));
                break;
        }
    }

    private static void DrawSymbol(FontAwesomeIcon icon, Vector2 min, float icon_size, uint color)
    {
        var symbolText = icon.ToIconString();
        var fontSize = icon_size * SymbolShare;
        using var font = ImRaii.PushFont(UiBuilder.IconFont);
        var textSize = ImGui.CalcTextSize(symbolText) * (fontSize / UiBuilder.IconFont.FontSize);
        var position = min + ((new Vector2(icon_size, icon_size) - textSize) / 2f);
        ImGui.GetWindowDrawList().AddText(UiBuilder.IconFont, fontSize, position, color, symbolText);
    }

    #endregion

    #region Answers

    public static bool Has(TagIconType icon_type) => icon_type != TagIconType.None;

    #endregion
}
