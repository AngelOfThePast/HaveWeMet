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

    public static bool Button(string label, float width = 0f)
    {
        var visibleLabel = Helper.VisibleText(label);
        var widthPixels = width > 0f ? width * ImGuiHelpers.GlobalScale : ImGui.CalcTextSize(visibleLabel).X + (ButtonTextPadding * ImGuiHelpers.GlobalScale);
        ImGui.PushID(label);
        bool clicked;
        using (HoverGrow.Begin(GrowId, widthPixels))
        {
            clicked = Gw.Button(visibleLabel, ButtonStyle.Default, ButtonSize.Regular, default, width, null);
        }

        ImGui.PopID();
        return clicked;
    }

    public static bool Button(string label, Vector2 size)
    {
        return Button(label, size.X / ImGuiHelpers.GlobalScale);
    }

    public static bool IconButton(FontAwesomeIcon icon, ButtonStyle style, ButtonSize size, string tooltip)
    {
        var iconText = icon.ToIconString();
        ImGui.PushID(iconText);
        bool clicked;
        using (HoverGrow.Begin(GrowId, ImGui.GetFrameHeight()))
        {
            clicked = Gw.IconButton(iconText, style, size, tooltip);
        }

        ImGui.PopID();
        return clicked;
    }

    public static bool SquareButton(string id, float size)
    {
        using var grow = HoverGrow.Begin($"{id}_{GrowId}", size);
        return ImGui.Button(id, new Vector2(size, size));
    }

    public static bool Toggle(ref bool value, string id)
    {
        using var grow = HoverGrow.BeginForLogicalWidth($"{id}_{GrowId}", HoverGrow.ToggleWidth);
        return Gw.Toggle(ref value, id);
    }

    public static bool Checkbox(ref bool value, string label)
    {
        using var grow = HoverGrow.Begin($"{label}_{GrowId}", ImGui.GetFrameHeight() + ImGui.CalcTextSize(label).X);
        return Gw.Checkbox(ref value, label);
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

    public static bool TextField(ref string text, string placeholder, int max_length)
    {
        using var grow = HoverGrow.BeginForItemWidth(GrowId);
        return Gw.TextField(ref text, placeholder, default, max_length);
    }

    #endregion
}
