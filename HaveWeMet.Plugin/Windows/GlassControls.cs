using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Glasswork;
using Glasswork.Backend;

namespace HaveWeMet;

public static class GlassControls
{
    #region Fields

    private const float ButtonTextPadding = 32f;
    private const string GrowId = "Grow";

    #endregion

    #region Methods

    public static bool Button(string label, float button_width = 0f)
    {
        var visibleLabel = Helper.VisibleText(label);
        var widthPixels = button_width > 0f ? button_width * ImGuiHelpers.GlobalScale : ImGui.CalcTextSize(visibleLabel).X + (ButtonTextPadding * ImGuiHelpers.GlobalScale);
        ImGui.PushID(label);
        bool clicked;
        using (HoverGrow.Begin(GrowId, widthPixels))
        {
            clicked = Gw.Button(visibleLabel, ButtonStyle.Default, ButtonSize.Regular, default, button_width, null);
        }

        ImGui.PopID();
        return clicked;
    }

    public static bool Button(string label, Vector2 button_size)
    {
        return Button(label, button_size.X / ImGuiHelpers.GlobalScale);
    }

    public static bool IconButton(FontAwesomeIcon icon, ButtonStyle style, ButtonSize button_size, string tooltip)
    {
        var iconText = icon.ToIconString();
        ImGui.PushID(iconText);
        bool clicked;
        using (HoverGrow.Begin(GrowId, ImGui.GetFrameHeight()))
        {
            clicked = Gw.IconButton(iconText, style, button_size, tooltip);
        }

        ImGui.PopID();
        return clicked;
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

    #endregion
}
