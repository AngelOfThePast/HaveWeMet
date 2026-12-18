using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace HaveWeMet;

public static class TagIcon
{
    #region Fields

    private const float SymbolShare = 0.8f;

    #endregion

    #region Methods

    public static bool Has(TagIconType icon_type)
    {
        return icon_type != TagIconType.None;
    }

    public static void Draw(TagIconType icon_type, uint icon_id, Vector2 min, float size, uint? symbol_color = null)
    {
        switch (icon_type)
        {
            case TagIconType.Game:
                Helper.DrawGameIcon(icon_id, min, size);
                break;
            case TagIconType.Region:
                UldIcon.DrawRegion(icon_id, min, size);
                break;
            case TagIconType.Area:
                UldIcon.DrawArea(icon_id, min, size);
                break;
            case TagIconType.Uld:
                UldIcon.Draw(icon_id, min, size);
                break;
            case TagIconType.FontAwesome:
                DrawSymbol((FontAwesomeIcon)icon_id, min, size, symbol_color ?? ImGui.GetColorU32(ImGuiCol.Text));
                break;
        }
    }

    private static void DrawSymbol(FontAwesomeIcon icon, Vector2 min, float size, uint color)
    {
        var text = icon.ToIconString();
        var font = UiBuilder.IconFont;
        var fontSize = size * SymbolShare;
        ImGui.PushFont(font);
        var textSize = ImGui.CalcTextSize(text) * (fontSize / font.FontSize);
        ImGui.PopFont();

        var position = min + ((new Vector2(size, size) - textSize) / 2f);
        ImGui.GetWindowDrawList().AddText(font, fontSize, position, color, text);
    }

    #endregion
}
