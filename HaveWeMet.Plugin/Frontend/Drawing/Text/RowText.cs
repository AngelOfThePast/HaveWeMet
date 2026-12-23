using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace HaveWeMet;

public static class RowText
{
    #region Properties

    public static float Height => Pill.Height;

    #endregion

    #region Drawing

    public static void Draw(string text, Vector4? color = null) => Draw(text, color, Height);

    public static void Draw(string text, Vector4? color, float row_height)
    {
        using var font = Plugin.Fonts.RowText.Push();
        var min = ImGui.GetCursorScreenPos();
        var textColor = color == null ? ImGui.GetColorU32(ImGuiCol.Text) : ImGui.GetColorU32(color.Value);
        ImGui.GetWindowDrawList().AddText(min + new Vector2(0, TextCentering.TopForCentredCapitals(row_height)), textColor, text);
        ImGui.Dummy(new Vector2(ImGui.CalcTextSize(text).X, row_height));
    }

    public static void DrawCenteredUnder(string heading, string text)
    {
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + ((PanelText.HeadingWidth(heading) - Width(text)) / 2f));
        Draw(text);
    }

    #endregion

    #region Layout

    public static float Width(string text)
    {
        using var font = Plugin.Fonts.RowText.Push();
        return ImGui.CalcTextSize(text).X;
    }

    #endregion
}
