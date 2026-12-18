using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace HaveWeMet;

public static class OutlinedText
{
    #region Fields

    private const float DefaultThickness = 2f;
    private static readonly Vector4 DefaultOutlineColor = new(0f, 0f, 0f, 1f);
    private static readonly Vector2[] Directions = [new(-1f, -1f), new(0f, -1f), new(1f, -1f), new(-1f, 0f), new(1f, 0f), new(-1f, 1f), new(0f, 1f), new(1f, 1f)];

    #endregion

    #region Methods

    public static void Draw(string text, Vector4 color)
    {
        Draw(text, color, DefaultOutlineColor, DefaultThickness);
    }

    public static void Draw(string text, Vector4 color, Vector4 outline_color, float thickness)
    {
        var position = ImGui.GetCursorScreenPos();
        var outline = ImGui.GetColorU32(outline_color);
        var offset = thickness * ImGuiHelpers.GlobalScale;
        var drawList = ImGui.GetWindowDrawList();
        foreach (var direction in Directions)
        {
            drawList.AddText(position + (direction * offset), outline, text);
        }

        ImGui.TextColored(color, text);
    }

    #endregion
}
