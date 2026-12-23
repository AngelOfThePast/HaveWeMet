using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet;

public static class PanelText
{
    #region Fields

    private const float SectionSpacing = 2.8f;
    private const float LabelValueOffset = 145f;
    private const float LargeRowShare = 1.2f;

    #endregion

    #region Drawing

    public static void SectionBreak() => ImGuiHelpers.ScaledDummy(SectionSpacing);

    public static void Colored(Vector4 color, string text)
    {
        using var textColor = ImRaii.PushColor(ImGuiCol.Text, color);
        ImGui.TextUnformatted(text);
    }

    public static void Wrapped(string text)
    {
        using var wrap = ImRaii.TextWrapPos(0f);
        ImGui.TextUnformatted(text);
    }

    public static void LargeRowSpace() => ImGui.Dummy(new Vector2(0f, LargeRowHeight()));

    public static bool LinkValue(string label, string value, string tooltip)
    {
        LabelValue(label, value);
        var (min, max) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        var isHovered = ImGui.IsWindowHovered() &&
                        ImGui.IsMouseHoveringRect(min, max);
        Gw.TooltipFor(isHovered, tooltip);
        if (isHovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            ImGui.GetWindowDrawList().AddLine(new Vector2(min.X, max.Y), max, ImGui.GetColorU32(ImGuiCol.Text));
        }

        return isHovered && ImGui.IsMouseClicked(ImGuiMouseButton.Left);
    }

    public static void LabelValue(string label, string value, Vector4? color = null)
    {
        var rowHeight = LargeRowHeight();
        LabelCenteredOn(label, rowHeight);
        DefaultTagLabel.Text(value, color, rowHeight);
        ScrollCanvas.RequireLastItem();
    }

    public static void LabelCenteredOn(string label, float row_height)
    {
        var top = ImGui.GetCursorPosY();
        ImGui.SetCursorPosY(top + ((row_height - HeadingHeight()) / 2f));
        Label(label);
        ImGui.SetCursorPosY(top);
    }

    public static void Label(string label)
    {
        Heading(label);
        LineLayout.SameLineAt(LabelValueOffset);
    }

    public static void Heading(string heading)
    {
        using var font = Plugin.Fonts.RowText.Push();
        using var color = ImRaii.PushColor(ImGuiCol.Text, Plugin.Glass.Look.Accent.ToAbgr());
        ImGui.TextUnformatted(heading);
    }

    #endregion

    #region Layout

    public static float HeadingWidth(string heading)
    {
        using var font = Plugin.Fonts.RowText.Push();
        return ImGui.CalcTextSize(heading).X;
    }

    public static float LargeRowHeight()
    {
        return HeadingHeight() * LargeRowShare;
    }

    public static float HeadingHeight()
    {
        using var font = Plugin.Fonts.RowText.Push();
        return ImGui.GetTextLineHeight();
    }

    #endregion
}
