using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Glasswork;
using Glasswork.Backend;

namespace HaveWeMet;

public static class SettingControls
{
    #region Fields

    private const float MinPillsWidth = 200f;
    private const float PillPadding = 12f;
    private const float PairInset = 14f;
    private const float PairDividerInset = 10f;

    #endregion

    #region Properties

    private static TextStyle PairLabelStyle { get; } = new(TextRole.Body, null);
    private static Dictionary<uint, float> MeasuredPairWidths { get; } = [];

    #endregion

    #region Drawing

    public static bool ToggleRow(string title, ref bool is_on, string id_suffix = "", string? help = null)
    {
        var controlId = $"##{title}_{id_suffix}_Toggle";
        var rowMin = ImGui.GetCursorScreenPos();
        var rowWidth = ImGui.GetContentRegionAvail().X;
        Gw.BeginRow(title, default, controlId);
        var isChanged = GlassControls.Toggle(ref is_on, controlId);
        Gw.EndRow();
        SettingRow.ShowHelp(title, rowMin, rowWidth, help);
        return isChanged;
    }

    public static bool PillRow(string title, ref int selected_index, string[] choices, string? help = null)
    {
        using var settingRow = SettingRow.Begin(title, $"###{title}_PillRow", help);
        using var idScope = ImRaii.PushId(title);
        ImGui.SetNextItemWidth(PillsWidth(choices));
        return GlassControls.Segmented(ref selected_index, choices);
    }

    public static bool EnumPillRow<T>(string title, ref T chosen_value, string[] choices, string? help = null) where T : struct, Enum
    {
        var selectedIndex = Convert.ToInt32(chosen_value);
        var isChanged = PillRow(title, ref selectedIndex, choices, help);
        chosen_value = isChanged ? (T)Enum.ToObject(typeof(T), selectedIndex) : chosen_value;
        return isChanged;
    }

    public static void PairedRow(string control_id, SettingPairHalf left, SettingPairHalf right)
    {
        var rowMin = ImGui.GetCursorScreenPos();
        var rowSize = new Vector2(ImGui.GetContentRegionAvail().X, Plugin.Glass.Look.RowHeight * Plugin.Glass.Scale);
        var halfWidth = rowSize.X / 2f;
        var inset = PairInset * Plugin.Glass.Scale;
        var rightMin = rowMin + new Vector2(halfWidth, 0f);
        DrawPairHalf(control_id, left, rowMin, new Vector2(halfWidth - inset, rowSize.Y));
        DrawPairHalf(control_id, right, rightMin + new Vector2(inset, 0f), new Vector2(halfWidth - inset, rowSize.Y));

        var dividerInset = new Vector2(0f, PairDividerInset * Plugin.Glass.Scale);
        ImGui.GetWindowDrawList().AddLine(rightMin + dividerInset, rightMin + new Vector2(0f, rowSize.Y) - dividerInset, Plugin.Glass.Look.Separator.ToAbgr());

        ImGui.SetCursorScreenPos(rowMin);
        ImGui.Dummy(rowSize);
        SettingRow.ShowHelp(left.Title, rowMin, halfWidth);
        SettingRow.ShowHelp(right.Title, rightMin, halfWidth);
    }

    private static void DrawPairHalf(string control_id, SettingPairHalf pair_half, Vector2 half_min, Vector2 half_size)
    {
        var widthKey = ImGui.GetID($"{control_id}_{pair_half.Title}");
        var controlLeft = half_min.X + half_size.X - MeasuredPairWidths.GetValueOrDefault(widthKey);
        ImGui.SetCursorScreenPos(new Vector2(controlLeft, half_min.Y + ((half_size.Y - GlassControls.Height) / 2f)));
        using (ImRaii.Group())
        {
            pair_half.Draw();
        }

        MeasuredPairWidths[widthKey] = ImGui.GetItemRectSize().X;
        var look = Plugin.Glass.Look;
        var titleTop = half_min.Y + ((half_size.Y - TextPaint.LineHeight(PairLabelStyle, in look, Plugin.Glass.Scale)) / 2f);
        TextPaint.Draw(ImGui.GetWindowDrawList(), new Vector2(half_min.X, titleTop), pair_half.Title, PairLabelStyle, look.Label, in look, Plugin.Glass.Scale);
    }

    #endregion

    #region Layout

    public static float PillsWidth(string[] choices)
    {
        var pillWidth = choices.Max(c => ImGui.CalcTextSize(c).X) + (PillPadding * 2 * ImGuiHelpers.GlobalScale);
        return Math.Max(MinPillsWidth * ImGuiHelpers.GlobalScale, pillWidth * choices.Length);
    }

    #endregion
}

public readonly record struct SettingPairHalf(string Title, Action Draw);
