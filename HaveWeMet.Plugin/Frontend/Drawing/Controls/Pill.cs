using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Utility;
using Dalamud.Interface;

namespace HaveWeMet;

public static class Pill
{
    #region Fields

    private const float PaddingX = 8f;
    private const float IconShareOfHeight = 0.7f;
    private const float LabelGapAfterIcon = 4f;
    private const float PairedIconGap = 6f;
    private const float ExtraHeight = 10f;
    private const float HeadingScale = 2f;
    private const float LargeScale = 1.7f;
    private const float IconGap = 2f;
    private const float IconScale = 0.8f;
    private const float IconHoverScale = 1f;
    private const float HoverCircleShare = 0.42f;
    private const float HoverCircleAlpha = 0.2f;

    #endregion

    #region Properties

    public static float Height => ImGui.GetFrameHeight() + (ExtraHeight * ImGuiHelpers.GlobalScale);

    #endregion

    #region Drawing

    public static bool DrawClickable(string control_id, string label, PillStyle style, string label_tooltip, TagIconChoice? icon = null)
    {
        var min = ImGui.GetCursorScreenPos();
        var pillSize = new Vector2(Width(label, false, icon), Height);
        using var grow = HoverGrow.Begin($"{control_id}_Grow", pillSize.X);
        var isClicked = ImGui.InvisibleButton(control_id, pillSize, ImGuiButtonFlags.MouseButtonLeft | ImGuiButtonFlags.MouseButtonRight);
        var isHovered = ImGui.IsItemHovered();
        if (isHovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }

        DrawBody(min, pillSize, label, style, icon);
        ShowTooltip(isHovered, false, null, label_tooltip);
        return isClicked;
    }

    public static void DrawStatic(string label, PillStyle style, string tooltip, TagIconChoice? icon = null, PillSize pill_size = PillSize.Normal, TagIconChoice? paired_icon = null)
    {
        var pillWidth = Width(label, false, icon, pill_size, paired_icon);
        var min = ImGui.GetCursorScreenPos();
        var pillSize = new Vector2(pillWidth, Height * ScaleOf(pill_size));
        DrawBody(min, pillSize, label, style, icon, pill_size, paired_icon);
        ImGui.Dummy(pillSize);

        ShowTooltip(ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(min, min + pillSize), false, null, tooltip);
    }

    public static void DrawStaticSpanning(float minimum_width, string label, PillStyle style, string tooltip)
    {
        var min = ImGui.GetCursorScreenPos();
        var pillSize = new Vector2(Math.Max(minimum_width, Width(label, false)), Height);
        var drawList = ImGui.GetWindowDrawList();
        drawList.AddRectFilled(min, min + pillSize, ImGui.GetColorU32(style.Background), pillSize.Y / 2f);
        var labelLeft = min.X + ((pillSize.X - LabelSize(label, PillSize.Normal).X) / 2f);
        DrawLabel(drawList, label, new Vector2(labelLeft, min.Y), pillSize.Y, ImGui.GetColorU32(style.Text), PillSize.Normal);
        ImGui.Dummy(pillSize);

        ShowTooltip(ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(min, min + pillSize), false, null, tooltip);
    }

    public static bool Draw(string control_id, string label, PillStyle style, PillAction? action, string label_tooltip, TagIconChoice? icon = null)
    {
        var height = Height;
        var min = ImGui.GetCursorScreenPos();
        var pillSize = new Vector2(Width(label, action.HasValue, icon), height);
        var isClicked = ImGui.InvisibleButton(control_id, pillSize);
        var isHovered = ImGui.IsItemHovered();
        var iconLeft = min.X + pillSize.X - height;
        var isOverAction = action.HasValue &&
                           isHovered &&
                           ImGui.GetMousePos().X >= iconLeft;

        DrawBody(min, pillSize, label, style, icon);
        if (action.HasValue)
        {
            DrawAction(action.Value, new Vector2(iconLeft, min.Y) + new Vector2(height / 2f), height, style.Text, isOverAction);
        }

        ShowTooltip(isHovered, isOverAction, action, label_tooltip);
        return isClicked &&
               isOverAction;
    }

    private static void DrawAction(PillAction action, Vector2 center, float pill_height, Vector4 text_color, bool is_hovered)
    {
        var drawList = ImGui.GetWindowDrawList();
        if (is_hovered)
        {
            drawList.AddCircleFilled(center, pill_height * HoverCircleShare, ImGui.GetColorU32(text_color with { W = HoverCircleAlpha }));
        }

        var iconText = action.Icon.ToIconString();
        var iconFont = UiBuilder.IconFont;
        var fontSize = iconFont.FontSize * (is_hovered ? IconHoverScale : IconScale);
        Vector2 fullSize;
        using (ImRaii.PushFont(iconFont))
        {
            fullSize = ImGui.CalcTextSize(iconText);
        }

        var iconSize = fullSize * (fontSize / iconFont.FontSize);
        drawList.AddText(iconFont, fontSize, center - (iconSize / 2f), ImGui.GetColorU32(text_color), iconText);
    }

    private static void DrawBody(Vector2 min, Vector2 body_size, string label, PillStyle style, TagIconChoice? icon, PillSize pill_size = PillSize.Normal, TagIconChoice? paired_icon = null)
    {
        var drawList = ImGui.GetWindowDrawList();
        var textColor = ImGui.GetColorU32(style.Text);
        var scale = ScaleOf(pill_size);
        drawList.AddRectFilled(min, min + body_size, ImGui.GetColorU32(style.Background), body_size.Y / 2f);
        if (HasIcon(icon))
        {
            DrawLeadingIcon(icon!.Value, min, textColor, scale);
        }

        if (HasPairedIcon(icon, paired_icon))
        {
            DrawLeadingIcon(paired_icon!.Value, min + new Vector2(PairedIconShift() * scale, 0), textColor, scale);
        }

        DrawLabel(drawList, label, new Vector2(min.X + (LeadingWidth(icon, paired_icon) * scale), min.Y), body_size.Y, textColor, pill_size);
    }

    private static void DrawLeadingIcon(TagIconChoice icon, Vector2 pill_min, uint symbol_color, float scale)
    {
        var iconSize = LeadingIconSize() * scale;
        var inset = ((Height * scale) - iconSize) / 2f;
        PickedIcon.Draw(icon.Type, icon.Id, pill_min + new Vector2(inset, inset), iconSize, symbol_color);
    }

    private static void DrawLabel(ImDrawListPtr draw_list, string label, Vector2 label_min, float height, uint text_color, PillSize pill_size)
    {
        using var font = PushLabelFont(pill_size);
        var position = new Vector2(label_min.X, label_min.Y + TextCentering.TopForCentredCapitals(height));
        draw_list.AddText(position, text_color, label);
    }

    private static void ShowTooltip(bool is_hovered, bool is_over_action, PillAction? action, string label_tooltip)
    {
        if (is_over_action && action.HasValue)
        {
            ImGui.SetTooltip(action.Value.Tooltip);
        }
        else if (is_hovered && label_tooltip.Length > 0)
        {
            ImGui.SetTooltip(label_tooltip);
        }
    }

    #endregion

    #region Layout

    public static float Width(string label, bool has_action, TagIconChoice? icon = null, PillSize pill_size = PillSize.Normal, TagIconChoice? paired_icon = null)
    {
        var globalScale = ImGuiHelpers.GlobalScale;
        var trailingWidth = has_action ? (IconGap * globalScale) + Height : PaddingX * globalScale;
        return ((LeadingWidth(icon, paired_icon) + trailingWidth) * ScaleOf(pill_size)) + LabelSize(label, pill_size).X;
    }

    #endregion

    #region Helpers

    private static float LeadingWidth(TagIconChoice? icon, TagIconChoice? paired_icon = null)
    {
        var scale = ImGuiHelpers.GlobalScale;
        if (!HasIcon(icon))
        {
            return PaddingX * scale;
        }

        var pairedWidth = HasPairedIcon(icon, paired_icon) ? PairedIconShift() : 0f;
        return (Height / 2f) + (LeadingIconSize() / 2f) + pairedWidth + (LabelGapAfterIcon * scale);
    }

    private static bool HasPairedIcon(TagIconChoice? icon, TagIconChoice? paired_icon)
    {
        return HasIcon(icon) &&
               HasIcon(paired_icon);
    }

    private static bool HasIcon(TagIconChoice? icon)
    {
        return icon.HasValue &&
               PickedIcon.Has(icon.Value.Type);
    }

    private static float PairedIconShift()
    {
        return LeadingIconSize() + (PairedIconGap * ImGuiHelpers.GlobalScale);
    }

    private static float LeadingIconSize()
    {
        return Height * IconShareOfHeight;
    }

    private static Vector2 LabelSize(string label, PillSize pill_size)
    {
        using var font = PushLabelFont(pill_size);
        return ImGui.CalcTextSize(label);
    }

    private static IDisposable? PushLabelFont(PillSize pill_size)
    {
        return pill_size switch
        {
            PillSize.Heading => Plugin.Fonts.Heading.Push(),
            PillSize.Large => Plugin.Fonts.LargePill.Push(),
            _ => null,
        };
    }

    private static float ScaleOf(PillSize pill_size)
    {
        return pill_size switch
        {
            PillSize.Heading => HeadingScale,
            PillSize.Large => LargeScale,
            _ => 1f,
        };
    }

    #endregion
}

public readonly record struct PillStyle(Vector4 Background, Vector4 Text)
{
    #region Answers

    public static PillStyle FromUiColor(uint ui_color_id)
    {
        var background = Sheets.GetUiColorAsVector4(ui_color_id);
        return new PillStyle(background, Sheets.GetLegibleFontColor(background));
    }

    #endregion
}

public readonly record struct PillAction(FontAwesomeIcon Icon, string Tooltip);

public enum PillSize
{
    Normal,
    Heading,
    Large,
}
