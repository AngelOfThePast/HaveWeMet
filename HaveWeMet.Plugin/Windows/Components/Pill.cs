using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using HaveWeMet.Models;

namespace HaveWeMet.Windows.Components;

public readonly record struct PillStyle(Vector4 Background, Vector4 Text)
{
    #region Methods

    public static PillStyle FromUiColor(uint uiColorId)
    {
        var background = Sheets.GetUiColorAsVector4(uiColorId);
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

    public static float Width(string label, bool hasAction, TagIconChoice? icon = null, PillSize pillSize = PillSize.Normal, TagIconChoice? pairedIcon = null)
    {
        var globalScale = ImGuiHelpers.GlobalScale;
        var trailingWidth = hasAction ? (IconGap * globalScale) + Height : PaddingX * globalScale;
        return ((LeadingWidth(icon, pairedIcon) + trailingWidth) * ScaleOf(pillSize)) + LabelSize(label, pillSize).X;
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
        {
            DrawActionIcon(ImGui.GetWindowDrawList(), action.Value.Icon, new Vector2(iconLeft + (height * 0.5f), min.Y + (height * 0.5f)), height, style.Text, isOverAction);
        }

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
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }

        DrawBody(min, size, label, style, icon);
        ShowTooltip(hovered, false, null, labelTooltip);
        return clicked;
    }

    public static void DrawStatic(string label, PillStyle style, string tooltip, TagIconChoice? icon = null, PillSize pillSize = PillSize.Normal, TagIconChoice? pairedIcon = null) =>
        DrawStaticAt(Width(label, false, icon, pillSize, pairedIcon), label, style, tooltip, icon, pillSize, pairedIcon);

    public static void DrawStaticSpanning(float width, string label, PillStyle style, string tooltip)
    {
        var min = ImGui.GetCursorScreenPos();
        var size = new Vector2(Math.Max(width, Width(label, false)), Height);
        var drawList = ImGui.GetWindowDrawList();
        drawList.AddRectFilled(min, min + size, ImGui.GetColorU32(style.Background), size.Y * 0.5f);
        var labelLeft = min.X + ((size.X - LabelSize(label, PillSize.Normal).X) / 2f);
        DrawLabel(drawList, label, new Vector2(labelLeft, min.Y), size.Y, ImGui.GetColorU32(style.Text), PillSize.Normal);
        ImGui.Dummy(size);

        if (tooltip.Length > 0 && ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(min, min + size))
        {
            ImGui.SetTooltip(tooltip);
        }
    }

    private static void DrawStaticAt(float width, string label, PillStyle style, string tooltip, TagIconChoice? icon, PillSize pillSize, TagIconChoice? pairedIcon)
    {
        var min = ImGui.GetCursorScreenPos();
        var size = new Vector2(width, Height * ScaleOf(pillSize));
        DrawBody(min, size, label, style, icon, pillSize, pairedIcon);
        ImGui.Dummy(size);

        if (tooltip.Length > 0 && ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(min, min + size))
        {
            ImGui.SetTooltip(tooltip);
        }
    }

    private static void DrawBody(Vector2 min, Vector2 size, string label, PillStyle style, TagIconChoice? icon, PillSize pillSize = PillSize.Normal, TagIconChoice? pairedIcon = null)
    {
        var drawList = ImGui.GetWindowDrawList();
        var textColor = ImGui.GetColorU32(style.Text);
        var scale = ScaleOf(pillSize);
        drawList.AddRectFilled(min, min + size, ImGui.GetColorU32(style.Background), size.Y * 0.5f);
        if (HasIcon(icon))
        {
            DrawLeadingIcon(icon!.Value, min, textColor, scale);
        }

        if (HasPairedIcon(icon, pairedIcon))
        {
            DrawLeadingIcon(pairedIcon!.Value, min + new Vector2(PairedIconShift() * scale, 0), textColor, scale);
        }

        DrawLabel(drawList, label, new Vector2(min.X + (LeadingWidth(icon, pairedIcon) * scale), min.Y), size.Y, textColor, pillSize);
    }

    private static bool HasIcon(TagIconChoice? icon) =>
        icon.HasValue && TagIcon.Has(icon.Value.Type);

    private static bool HasPairedIcon(TagIconChoice? icon, TagIconChoice? pairedIcon) =>
        HasIcon(icon) && HasIcon(pairedIcon);

    private static float PairedIconShift() =>
        LeadingIconSize() + (PairedIconGap * ImGuiHelpers.GlobalScale);

    private static float LeadingWidth(TagIconChoice? icon, TagIconChoice? pairedIcon = null)
    {
        var scale = ImGuiHelpers.GlobalScale;
        if (!HasIcon(icon))
        {
            return PaddingX * scale;
        }

        var pairedWidth = HasPairedIcon(icon, pairedIcon) ? PairedIconShift() : 0f;
        return (Height / 2f) + (LeadingIconSize() / 2f) + pairedWidth + (LabelGapAfterIcon * scale);
    }

    private static float LeadingIconSize() =>
        Height * IconShareOfHeight;

    private static void DrawLeadingIcon(TagIconChoice icon, Vector2 pillMin, uint symbolColor, float scale)
    {
        var iconSize = LeadingIconSize() * scale;
        var inset = ((Height * scale) - iconSize) / 2f;
        TagIcon.Draw(icon.Type, icon.Id, pillMin + new Vector2(inset, inset), iconSize, symbolColor);
    }

    private static void DrawLabel(ImDrawListPtr drawList, string label, Vector2 labelMin, float height, uint textColor, PillSize pillSize)
    {
        using var font = PushLabelFont(pillSize);
        var position = new Vector2(labelMin.X, labelMin.Y + TextCentering.TopForCentredCapitals(height));
        drawList.AddText(position, textColor, label);
    }

    private static Vector2 LabelSize(string label, PillSize pillSize)
    {
        using var font = PushLabelFont(pillSize);
        return ImGui.CalcTextSize(label);
    }

    private static IDisposable? PushLabelFont(PillSize pillSize) => pillSize switch
    {
        PillSize.Heading => Plugin.Fonts.Heading.Push(),
        PillSize.Large => Plugin.Fonts.LargePill.Push(),
        _ => null,
    };

    private static float ScaleOf(PillSize pillSize) => pillSize switch
    {
        PillSize.Heading => HeadingScale,
        PillSize.Large => LargeScale,
        _ => 1f,
    };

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
        {
            ImGui.SetTooltip(action.Value.Tooltip);
        }
        else if (hovered && labelTooltip.Length > 0)
        {
            ImGui.SetTooltip(labelTooltip);
        }
    }

    #endregion
}
