using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet.Windows.Components;

public static class PanelText
{
    private const float SectionSpacing = 2.8f;
    private const float LabelValueOffset = 145f;
    private const float LargeRowShare = 1.2f;

    public static void SectionBreak() => ImGuiHelpers.ScaledDummy(SectionSpacing);

    public static void Heading(string text)
    {
        using var font = Plugin.Fonts.RowText.Push();
        using var color = ImRaii.PushColor(ImGuiCol.Text, Plugin.Glass.Look.Accent.ToAbgr());
        ImGui.TextUnformatted(text);
    }

    public static float HeadingWidth(string text)
    {
        using var font = Plugin.Fonts.RowText.Push();
        return ImGui.CalcTextSize(text).X;
    }

    public static void Label(string label)
    {
        Heading(label);
        LineLayout.SameLineAt(LabelValueOffset);
    }

    public static void LabelCenteredOn(string label, float rowHeight)
    {
        var top = ImGui.GetCursorPosY();
        ImGui.SetCursorPosY(top + ((rowHeight - HeadingHeight()) / 2f));
        Label(label);
        ImGui.SetCursorPosY(top);
    }

    public static float HeadingHeight()
    {
        using var font = Plugin.Fonts.RowText.Push();
        return ImGui.GetTextLineHeight();
    }

    public static float LargeRowHeight() => HeadingHeight() * LargeRowShare;

    public static void LargeRowSpace() => ImGui.Dummy(new Vector2(0f, LargeRowHeight()));

    public static void LabelValue(string label, string value, Vector4? color = null, bool large = false)
    {
        if (large)
        {
            var rowHeight = LargeRowHeight();
            LabelCenteredOn(label, rowHeight);
            DefaultTagLabel.Text(value, color, rowHeight);
            ScrollCanvas.RequireLastItem();
            return;
        }

        var top = ImGui.GetCursorPosY();
        Label(label);
        ImGui.SetCursorPosY(top + ((HeadingHeight() - ImGui.GetTextLineHeight()) / 2f));
        if (color is { } valueColor)
            Helper.TextColored(valueColor, value);
        else
            ImGui.TextUnformatted(value);
        ScrollCanvas.RequireLastItem();
    }
}
