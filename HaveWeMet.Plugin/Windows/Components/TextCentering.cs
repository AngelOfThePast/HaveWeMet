using Dalamud.Bindings.ImGui;

namespace HaveWeMet.Windows.Components;

public static unsafe class TextCentering
{
    #region Fields

    private const char CapitalReferenceGlyph = 'H';

    #endregion

    #region Methods

    public static float TopForCentredCapitals(float boxHeight)
    {
        var font = ImGui.GetFont();
        var glyph = font.FindGlyph(CapitalReferenceGlyph);
        if (glyph == null)
        {
            return (boxHeight - ImGui.GetTextLineHeight()) / 2f;
        }

        var scale = ImGui.GetFontSize() / font.FontSize;
        var capitalCentre = (glyph->Y0 + glyph->Y1) / 2f * scale;
        return (boxHeight / 2f) - capitalCentre;
    }

    #endregion
}
