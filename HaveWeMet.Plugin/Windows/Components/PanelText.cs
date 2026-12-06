using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet.Windows.Components;

public static class PanelText
{
    private const float SectionSpacing = 2.8f;
    private const float LabelValueOffset = 100f;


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

    public static void LabelValue(string label, string value, bool isCleared = false)
    {
        Heading(label);
        ImGuiHelpers.ScaledRelativeSameLine(LabelValueOffset);
        if (isCleared)
            Helper.TextColored(ClearedMark.Color, value);
        else
            ImGui.TextUnformatted(value);
    }
}
