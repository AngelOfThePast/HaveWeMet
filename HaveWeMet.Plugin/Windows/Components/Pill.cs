using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;

namespace HaveWeMet.Windows.Components;

public readonly record struct PillStyle(Vector4 Background, Vector4 Text)
{
    public static PillStyle FromUiColor(uint uiColorId)
    {
        var background = Sheets.GetUiColorAsVector4(uiColorId);
        return new PillStyle(background, Sheets.GetLegibleFontColor(background));
    }
}

public readonly record struct PillAction(FontAwesomeIcon Icon, string Tooltip);

public static class Pill
{
    private const float PaddingX = 8f;
    private const float IconGap = 2f;
    private const float IconScale = 0.8f;
    private const float IconHoverScale = 1f;
    private const float HoverCircleShare = 0.42f;
    private const float HoverCircleAlpha = 0.2f;

    public static float Width(string label, bool hasAction)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var trailingWidth = hasAction ? (IconGap * scale) + ImGui.GetFrameHeight() : PaddingX * scale;
        return (PaddingX * scale) + ImGui.CalcTextSize(label).X + trailingWidth;
    }

    public static bool Draw(string id, string label, PillStyle style, PillAction? action, string labelTooltip)
    {
        var height = ImGui.GetFrameHeight();
        var size = new Vector2(Width(label, action.HasValue), height);
        var min = ImGui.GetCursorScreenPos();
        var max = min + size;

        var clicked = ImGui.InvisibleButton(id, size);
        var hovered = ImGui.IsItemHovered();
        var iconLeft = max.X - height;
        var isOverAction = action.HasValue && hovered && ImGui.GetMousePos().X >= iconLeft;

        var drawList = ImGui.GetWindowDrawList();
        var textColor = ImGui.GetColorU32(style.Text);
        drawList.AddRectFilled(min, max, ImGui.GetColorU32(style.Background), height * 0.5f);
        DrawLabel(drawList, label, min, height, textColor);

        if (action.HasValue)
            DrawActionIcon(drawList, action.Value.Icon, new Vector2(iconLeft + (height * 0.5f), min.Y + (height * 0.5f)), height, style.Text, isOverAction);

        ShowTooltip(hovered, isOverAction, action, labelTooltip);
        return clicked && isOverAction;
    }

    private static void DrawLabel(ImDrawListPtr drawList, string label, Vector2 pillMin, float height, uint textColor)
    {
        var labelHeight = ImGui.CalcTextSize(label).Y;
        var position = new Vector2(pillMin.X + (PaddingX * ImGuiHelpers.GlobalScale), pillMin.Y + ((height - labelHeight) * 0.5f));
        drawList.AddText(position, textColor, label);
    }

    private static void DrawActionIcon(ImDrawListPtr drawList, FontAwesomeIcon icon, Vector2 center, float height, Vector4 textColor, bool isHovered)
    {
        if (isHovered)
        {
            var circleColor = textColor with { W = HoverCircleAlpha };
            drawList.AddCircleFilled(center, height * HoverCircleShare, ImGui.GetColorU32(circleColor));
        }

        var iconText = icon.ToIconString();
        var iconFont = UiBuilder.IconFont;
        var fontSize = iconFont.FontSize * (isHovered ? IconHoverScale : IconScale);

        ImGui.PushFont(iconFont);
        var fullSize = ImGui.CalcTextSize(iconText);
        ImGui.PopFont();

        var iconSize = fullSize * (fontSize / iconFont.FontSize);
        drawList.AddText(iconFont, fontSize, center - (iconSize * 0.5f), ImGui.GetColorU32(textColor), iconText);
    }

    private static void ShowTooltip(bool hovered, bool isOverAction, PillAction? action, string labelTooltip)
    {
        if (isOverAction && action.HasValue)
            ImGui.SetTooltip(action.Value.Tooltip);
        else if (hovered && labelTooltip.Length > 0)
            ImGui.SetTooltip(labelTooltip);
    }
}
