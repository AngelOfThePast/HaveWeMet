using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Utility;

namespace HaveWeMet.Windows.Components;

public static class PanelText
{
    private const float SectionSpacing = 2.8f;
    private const float LabelValueOffset = 100f;

    public static Vector4 ClearedColor => ImGuiColors.HealerGreen;

    public static void SectionBreak() => ImGuiHelpers.ScaledDummy(SectionSpacing);

    public static void Heading(string text) => Helper.TextColored(ImGuiColors.DalamudViolet, text);

    public static void LabelValue(string label, string value, bool isCleared = false)
    {
        Heading(label);
        ImGuiHelpers.ScaledRelativeSameLine(LabelValueOffset);
        if (isCleared)
            Helper.TextColored(ClearedColor, value);
        else
            ImGui.TextUnformatted(value);
    }
}
