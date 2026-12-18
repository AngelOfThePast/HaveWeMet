using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;

namespace HaveWeMet;

public readonly record struct PillStyle(Vector4 Background, Vector4 Text)
{
    #region Methods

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

    #region Methods

    public static float Width(string label, bool has_action, TagIconChoice? icon = null, PillSize pill_size = PillSize.Normal, TagIconChoice? paired_icon = null)
    {
        var globalScale = ImGuiHelpers.GlobalScale;
        var trailingWidth = has_action ? (IconGap * globalScale) + Height : PaddingX * globalScale;
        return ((LeadingWidth(icon, paired_icon) + trailingWidth) * ScaleOf(pill_size)) + LabelSize(label, pill_size).X;
    }

    public static bool Draw(string id, string label, PillStyle style, PillAction? action, string label_tooltip, TagIconChoice? icon = null)
    {
        var height = Height;
        var min = ImGui.GetCursorScreenPos();
        var size = new Vector2(Width(label, action.HasValue, icon), height);
        var clicked = ImGui.InvisibleButton(id, size);
        var hovered = ImGui.IsItemHovered();
        var iconLeft = min.X + size.X - height;
        var isOverAction = action.HasValue &&
                           hovered &&
                           ImGui.GetMousePos().X >= iconLeft;

        DrawBody(min, size, label, style, icon);
        if (action.HasValue)
        {
            DrawActionIcon(ImGui.GetWindowDrawList(), action.Value.Icon, new Vector2(iconLeft + (height * 0.5f), min.Y + (height * 0.5f)), height, style.Text, isOverAction);
        }

        ShowTooltip(hovered, isOverAction, action, label_tooltip);
        return clicked &&
               isOverAction;
    }

    public static bool DrawClickable(string id, string label, PillStyle style, string label_tooltip, TagIconChoice? icon = null)
    {
        var min = ImGui.GetCursorScreenPos();
        var size = new Vector2(Width(label, false, icon), Height);
        using var grow = HoverGrow.Begin($"{id}_Grow", size.X);
        var clicked = ImGui.InvisibleButton(id, size, ImGuiButtonFlags.MouseButtonLeft | ImGuiButtonFlags.MouseButtonRight);
        var hovered = ImGui.IsItemHovered();
        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }

        DrawBody(min, size, label, style, icon);
        ShowTooltip(hovered, false, null, label_tooltip);
        return clicked;
    }

    public static void DrawStatic(string label, PillStyle style, string tooltip, TagIconChoice? icon = null, PillSize pill_size = PillSize.Normal, TagIconChoice? paired_icon = null)
    {
        DrawStaticAt(Width(label, false, icon, pill_size, paired_icon), label, style, tooltip, icon, pill_size, paired_icon);
    }

    public static void DrawStaticSpanning(float width, string label, PillStyle style, string tooltip)
    {
        var min = ImGui.GetCursorScreenPos();
        var size = new Vector2(Math.Max(width, Width(label, false)), Height);
        var drawList = ImGui.GetWindowDrawList();
        drawList.AddRectFilled(min, min + size, ImGui.GetColorU32(style.Background), size.Y * 0.5f);
        var labelLeft = min.X + ((size.X - LabelSize(label, PillSize.Normal).X) / 2f);
        DrawLabel(drawList, label, new Vector2(labelLeft, min.Y), size.Y, ImGui.GetColorU32(style.Text), PillSize.Normal);
        ImGui.Dummy(size);

        if (tooltip.Length > 0 &&
            ImGui.IsWindowHovered() &&
            ImGui.IsMouseHoveringRect(min, min + size))
        {
            ImGui.SetTooltip(tooltip);
        }
    }

    private static void DrawStaticAt(float width, string label, PillStyle style, string tooltip, TagIconChoice? icon, PillSize pill_size, TagIconChoice? paired_icon)
    {
        var min = ImGui.GetCursorScreenPos();
        var size = new Vector2(width, Height * ScaleOf(pill_size));
        DrawBody(min, size, label, style, icon, pill_size, paired_icon);
        ImGui.Dummy(size);

        if (tooltip.Length > 0 &&
            ImGui.IsWindowHovered() &&
            ImGui.IsMouseHoveringRect(min, min + size))
        {
            ImGui.SetTooltip(tooltip);
        }
    }

    private static void DrawBody(Vector2 min, Vector2 size, string label, PillStyle style, TagIconChoice? icon, PillSize pill_size = PillSize.Normal, TagIconChoice? paired_icon = null)
    {
        var drawList = ImGui.GetWindowDrawList();
        var textColor = ImGui.GetColorU32(style.Text);
        var scale = ScaleOf(pill_size);
        drawList.AddRectFilled(min, min + size, ImGui.GetColorU32(style.Background), size.Y * 0.5f);
        if (HasIcon(icon))
        {
            DrawLeadingIcon(icon!.Value, min, textColor, scale);
        }

        if (HasPairedIcon(icon, paired_icon))
        {
            DrawLeadingIcon(paired_icon!.Value, min + new Vector2(PairedIconShift() * scale, 0), textColor, scale);
        }

        DrawLabel(drawList, label, new Vector2(min.X + (LeadingWidth(icon, paired_icon) * scale), min.Y), size.Y, textColor, pill_size);
    }

    private static bool HasIcon(TagIconChoice? icon)
    {
        return icon.HasValue &&
               TagIcon.Has(icon.Value.Type);
    }

    private static bool HasPairedIcon(TagIconChoice? icon, TagIconChoice? paired_icon)
    {
        return HasIcon(icon) &&
               HasIcon(paired_icon);
    }

    private static float PairedIconShift()
    {
        return LeadingIconSize() + (PairedIconGap * ImGuiHelpers.GlobalScale);
    }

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

    private static float LeadingIconSize()
    {
        return Height * IconShareOfHeight;
    }

    private static void DrawLeadingIcon(TagIconChoice icon, Vector2 pill_min, uint symbol_color, float scale)
    {
        var iconSize = LeadingIconSize() * scale;
        var inset = ((Height * scale) - iconSize) / 2f;
        TagIcon.Draw(icon.Type, icon.Id, pill_min + new Vector2(inset, inset), iconSize, symbol_color);
    }

    private static void DrawLabel(ImDrawListPtr draw_list, string label, Vector2 label_min, float height, uint text_color, PillSize pill_size)
    {
        using var font = PushLabelFont(pill_size);
        var position = new Vector2(label_min.X, label_min.Y + TextCentering.TopForCentredCapitals(height));
        draw_list.AddText(position, text_color, label);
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

    private static void DrawActionIcon(ImDrawListPtr draw_list, FontAwesomeIcon icon, Vector2 center, float height, Vector4 text_color, bool is_hovered)
    {
        if (is_hovered)
        {
            var circleColor = text_color with { W = HoverCircleAlpha };
            draw_list.AddCircleFilled(center, height * HoverCircleShare, ImGui.GetColorU32(circleColor));
        }

        var iconText = icon.ToIconString();
        var iconFont = UiBuilder.IconFont;
        var fontSize = iconFont.FontSize * (is_hovered ? IconHoverScale : IconScale);

        ImGui.PushFont(iconFont);
        var fullSize = ImGui.CalcTextSize(iconText);
        ImGui.PopFont();

        var iconSize = fullSize * (fontSize / iconFont.FontSize);
        draw_list.AddText(iconFont, fontSize, center - (iconSize * 0.5f), ImGui.GetColorU32(text_color), iconText);
    }

    private static void ShowTooltip(bool hovered, bool is_over_action, PillAction? action, string label_tooltip)
    {
        if (is_over_action &&
            action.HasValue)
        {
            ImGui.SetTooltip(action.Value.Tooltip);
        }
        else if (hovered &&
                 label_tooltip.Length > 0)
        {
            ImGui.SetTooltip(label_tooltip);
        }
    }

    #endregion
}
