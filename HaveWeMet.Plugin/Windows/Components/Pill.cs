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
    private const float IconShareOfHeight = 0.7f;
    private const float LabelGapAfterIcon = 4f;
    private const float ExtraHeight = 10f;

    public static float Height => ImGui.GetFrameHeight() + (ExtraHeight * ImGuiHelpers.GlobalScale);
    private const float IconGap = 2f;
    private const float IconScale = 0.8f;
    private const float IconHoverScale = 1f;
    private const float HoverCircleShare = 0.42f;
    private const float HoverCircleAlpha = 0.2f;

    public static float Width(string label, bool hasAction, TagIconChoice? icon = null)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var trailingWidth = hasAction ? (IconGap * scale) + Height : PaddingX * scale;
        return LeadingWidth(icon) + ImGui.CalcTextSize(label).X + trailingWidth;
    }

    public static bool Draw(string id, string label, PillStyle style, PillAction? action, string labelTooltip, TagIconChoice? icon = null)
    {
        var height = Height;
        var min = ImGui.GetCursorScreenPos();
        var size = new Vector2(Width(label, action.HasValue, icon), height);
        var clicked = ImGui.InvisibleButton(id, size);
        var hovered = ImGui.IsItemHovered();
        var iconLeft = min.X + size.X - height;
        var isOverAction = action.HasValue && hovered && ImGui.GetMousePos().X >= iconLeft;

        DrawBody(min, size, label, style, icon);
        if (action.HasValue)
            DrawActionIcon(ImGui.GetWindowDrawList(), action.Value.Icon, new Vector2(iconLeft + (height * 0.5f), min.Y + (height * 0.5f)), height, style.Text, isOverAction);

        ShowTooltip(hovered, isOverAction, action, labelTooltip);
        return clicked && isOverAction;
    }

    public static bool DrawClickable(string id, string label, PillStyle style, string labelTooltip, TagIconChoice? icon = null)
    {
        var min = ImGui.GetCursorScreenPos();
        var size = new Vector2(Width(label, false, icon), Height);
        using var grow = HoverGrow.Begin($"{id}_Grow", size.X);
        var clicked = ImGui.InvisibleButton(id, size, ImGuiButtonFlags.MouseButtonLeft | ImGuiButtonFlags.MouseButtonRight);
        var hovered = ImGui.IsItemHovered();
        if (hovered)
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);

        DrawBody(min, size, label, style, icon);
        ShowTooltip(hovered, false, null, labelTooltip);
        return clicked;
    }

    private static void DrawBody(Vector2 min, Vector2 size, string label, PillStyle style, TagIconChoice? icon)
    {
        var drawList = ImGui.GetWindowDrawList();
        var textColor = ImGui.GetColorU32(style.Text);
        drawList.AddRectFilled(min, min + size, ImGui.GetColorU32(style.Background), size.Y * 0.5f);
        if (HasIcon(icon))
            DrawLeadingIcon(icon!.Value, min, textColor);

        DrawLabel(drawList, label, new Vector2(min.X + LeadingWidth(icon), min.Y), size.Y, textColor);
    }

    private static bool HasIcon(TagIconChoice? icon) =>
        icon.HasValue && TagIcon.Has(icon.Value.Type);

    private static float LeadingWidth(TagIconChoice? icon)
    {
        var scale = ImGuiHelpers.GlobalScale;
        if (!HasIcon(icon))
            return PaddingX * scale;

        return (Height / 2f) + (LeadingIconSize() / 2f) + (LabelGapAfterIcon * scale);
    }

    private static float LeadingIconSize() =>
        Height * IconShareOfHeight;

    private static void DrawLeadingIcon(TagIconChoice icon, Vector2 pillMin, uint symbolColor)
    {
        var inset = (Height - LeadingIconSize()) / 2f;
        TagIcon.Draw(icon.Type, icon.Id, pillMin + new Vector2(inset, inset), LeadingIconSize(), symbolColor);
    }

    private static void DrawLabel(ImDrawListPtr drawList, string label, Vector2 labelMin, float height, uint textColor)
    {
        var labelHeight = ImGui.CalcTextSize(label).Y;
        var position = new Vector2(labelMin.X, labelMin.Y + ((height - labelHeight) * 0.5f));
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
