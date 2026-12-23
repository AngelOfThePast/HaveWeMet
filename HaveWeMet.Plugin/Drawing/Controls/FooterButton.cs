using System.Collections.Generic;
using Glasswork.Backend;
using Dalamud.Interface.Utility;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet;

public static class FooterButton
{
    #region Fields

    public const float FooterHeight = 44f;
    private const float PaddingGuess = 40f;

    #endregion

    #region Properties

    private static Dictionary<string, float> MeasuredWidths { get; } = [];

    #endregion

    #region Drawing

    public static bool DrawLeft(string label, string tooltip, bool is_enabled = true)
    {
        ImGui.SetCursorPosX(ImGui.GetWindowContentRegionMin().X);
        return Draw(label, tooltip, is_enabled);
    }

    public static bool DrawAfterLast(string label, string tooltip, bool is_enabled = true)
    {
        ImGui.SameLine();
        return Draw(label, tooltip, is_enabled);
    }

    public static bool DrawRight(string label, string tooltip, bool is_enabled = true, float pixels_from_right = 0f)
    {
        ImGui.SetCursorPosX(ImGui.GetContentRegionMax().X - pixels_from_right - Width(label));
        return Draw(label, tooltip, is_enabled);
    }

    private static bool Draw(string label, string tooltip, bool is_enabled)
    {
        bool isClicked;
        using (ImRaii.Disabled(!is_enabled))
        {
            isClicked = GlassControls.Button(label);
        }

        var isHovered = ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled);
        if (!isHovered)
        {
            MeasuredWidths[label] = ImGui.GetItemRectSize().X;
        }

        Gw.TooltipFor(isHovered, tooltip);
        return isClicked && is_enabled;
    }

    #endregion

    #region Layout

    public static float Width(string label)
    {
        return MeasuredWidths.TryGetValue(label, out var measuredWidth) ? measuredWidth : ImGui.CalcTextSize(label).X + (PaddingGuess * ImGuiHelpers.GlobalScale);
    }

    #endregion
}
