using System;
using System.Linq;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
using Glasswork;

namespace HaveWeMet;

public static partial class Helper
{
    #region Fields

    private const float PillMinWidth = 200f;
    private const float PillCellPadding = 12f;

    #endregion

    #region Methods

    public static bool DrawPillRow(string label, ref int selected, string[] choices, string? help = null)
    {
        using var rowScope = BeginSettingRow(label, $"###{label}_PillRow", help);
        using var idScope = ImRaii.PushId(label);
        ImGui.SetNextItemWidth(PillWidth(choices));
        return GlassControls.Segmented(ref selected, choices);
    }

    public static bool DrawEnumPillRow<T>(string label, ref T chosen_value, string[] choices, string? help = null) where T : struct, Enum
    {
        var selected = Convert.ToInt32(chosen_value);
        if (!DrawPillRow(label, ref selected, choices, help))
        {
            return false;
        }

        chosen_value = (T)Enum.ToObject(typeof(T), selected);
        return true;
    }

    public static float PillWidth(string[] choices)
    {
        var cellWidth = choices.Max(c => ImGui.CalcTextSize(c).X) + (PillCellPadding * 2 * ImGuiHelpers.GlobalScale);
        return Math.Max(PillMinWidth * ImGuiHelpers.GlobalScale, cellWidth * choices.Length);
    }

    #endregion
}
