using Dalamud.Bindings.ImGui;

namespace HaveWeMet;

public static unsafe class TextCentering
{
    #region Fields

    private const char CapitalReferenceGlyph = 'H';

    #endregion

    #region Methods

    public static float TopForCentredCapitals(float box_height)
    {
        var font = ImGui.GetFont();
        var glyph = font.FindGlyph(CapitalReferenceGlyph);
        if (glyph == null)
        {
            return (box_height - ImGui.GetTextLineHeight()) / 2f;
        }

        var scale = ImGui.GetFontSize() / font.FontSize;
        var capitalCentre = (glyph->Y0 + glyph->Y1) / 2f * scale;
        return (box_height / 2f) - capitalCentre;
    }

    #endregion
}
