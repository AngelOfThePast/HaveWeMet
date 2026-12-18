using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using HaveWeMet.Models;

namespace HaveWeMet.Windows.Components;

public static class TagIcon
{
    #region Fields

    private const float SymbolShare = 0.8f;

    #endregion

    #region Methods

    public static bool Has(TagIconType iconType) => iconType != TagIconType.None;

    public static void Draw(TagIconType iconType, uint iconId, Vector2 min, float size, uint? symbolColor = null)
    {
        switch (iconType)
        {
            case TagIconType.Game:
                Helper.DrawGameIcon(iconId, min, size);
                break;
            case TagIconType.Region:
                UldIcon.DrawRegion(iconId, min, size);
                break;
            case TagIconType.Area:
                UldIcon.DrawArea(iconId, min, size);
                break;
            case TagIconType.Uld:
                UldIcon.Draw(iconId, min, size);
                break;
            case TagIconType.FontAwesome:
                DrawSymbol((FontAwesomeIcon)iconId, min, size, symbolColor ?? ImGui.GetColorU32(ImGuiCol.Text));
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
