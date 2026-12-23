using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Glasswork.Backend;
using Dalamud.Interface.Utility;
using Dalamud.Interface;

namespace HaveWeMet;

public static class GlassControls
{
    #region Fields

    private const float ButtonTextPadding = 32f;
    private const string GrowId = "Grow";

    #endregion

    #region Properties

    public static float Height => Plugin.Glass.Look.ControlHeight * Plugin.Glass.Scale;

    #endregion

    #region Drawing

    public static bool Button(string label, float button_width = 0f)
    {
        var visibleLabel = VisibleText(label);
        var logicalWidth = button_width > 0f ? button_width : (ImGui.CalcTextSize(visibleLabel).X / ImGuiHelpers.GlobalScale) + ButtonTextPadding;
        ImGui.PushID(label);
        bool isClicked;
        using (HoverGrow.BeginForLogicalWidth(GrowId, logicalWidth))
        {
            isClicked = Gw.Button(visibleLabel, ButtonStyle.Default, ButtonSize.Regular, default, button_width, null);
        }

        ImGui.PopID();
        return isClicked;
    }

    public static bool IconButton(FontAwesomeIcon icon, ButtonStyle style, ButtonSize button_size, string tooltip)
    {
        var iconText = icon.ToIconString();
        ImGui.PushID(iconText);
        bool isClicked;
        using (HoverGrow.Begin(GrowId, ImGui.GetFrameHeight()))
        {
            isClicked = Gw.IconButton(iconText, style, button_size, tooltip);
        }

        ImGui.PopID();
        return isClicked;
    }

    public static bool SquareButton(string control_id, float side_length)
    {
        using var grow = HoverGrow.Begin($"{control_id}_{GrowId}", side_length);
        return ImGui.Button(control_id, new Vector2(side_length, side_length));
    }

    public static bool Toggle(ref bool is_on, string control_id)
    {
        using var grow = HoverGrow.BeginForLogicalWidth($"{control_id}_{GrowId}", HoverGrow.ToggleWidth);
        return Gw.Toggle(ref is_on, control_id);
    }

    public static bool Checkbox(ref bool is_checked, string label)
    {
        using var grow = HoverGrow.Begin($"{label}_{GrowId}", ImGui.GetFrameHeight() + ImGui.CalcTextSize(label).X);
        return Gw.Checkbox(ref is_checked, label);
    }

    public static bool ComboBox(ref int selected, string[] labels)
    {
        using var grow = HoverGrow.BeginForItemWidth(GrowId);
        return Gw.ComboBox(ref selected, labels);
    }

    public static bool Segmented(ref int selected, string[] labels)
    {
        using var grow = HoverGrow.BeginForItemWidth(GrowId);
        return Gw.Segmented(ref selected, labels);
    }

    public static bool TextField(ref string typed_text, string placeholder, int max_length)
    {
        using var grow = HoverGrow.BeginForItemWidth(GrowId);
        return Gw.TextField(ref typed_text, placeholder, default, max_length);
    }

    public static bool SearchField(string control_id, string placeholder, ref string search_text, int max_length)
    {
        using var idScope = ImRaii.PushId(control_id);
        return TextField(ref search_text, placeholder, max_length);
    }

    #endregion

    #region Answers

    public static bool IsEnterPressedOnLastItem()
    {
        return ImGui.IsItemDeactivated() && (ImGui.IsKeyPressed(ImGuiKey.Enter) || ImGui.IsKeyPressed(ImGuiKey.KeypadEnter));
    }

    private static string VisibleText(string label)
    {
        var hiddenPartStart = label.IndexOf("##", StringComparison.Ordinal);
        return hiddenPartStart < 0 ? label : label[..hiddenPartStart];
    }

    #endregion
}
