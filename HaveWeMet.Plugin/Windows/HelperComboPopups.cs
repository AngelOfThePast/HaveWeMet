using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet;

public static partial class Helper
{
    #region Fields

    private const int MaxVisibleComboRows = 6;
    private const string IconComboPopupId = "##IconComboPopup";
    private const float FieldIconInset = 8f;
    private const float OptionIconShare = 0.8f;
    private static float MeasuredComboRowHeight;

    #endregion

    #region Methods

    public static bool IconCombo(string control_id, IReadOnlyList<IconOption> options, ref int selected_id)
    {
        var current = selected_id;
        var selected = options.FirstOrDefault(o => o.Id == current);

        ImGui.PushID(control_id);
        if (GlassControls.Button($"{selected.Name}##IconComboField", ImGui.GetContentRegionAvail().X / ImGuiHelpers.GlobalScale))
        {
            ImGui.OpenPopup(IconComboPopupId);
        }

        var fieldMin = ImGui.GetItemRectMin();
        var fieldMax = ImGui.GetItemRectMax();

        var icon = selected.Icon;
        if (TagIcon.Has(icon.Type))
        {
            var iconSize = ImGui.GetFrameHeight() * OptionIconShare;
            var top = (fieldMin.Y + fieldMax.Y - iconSize) / 2f;
            TagIcon.Draw(icon.Type, icon.Id, new Vector2(fieldMin.X + (FieldIconInset * ImGuiHelpers.GlobalScale), top), iconSize, ImGui.GetColorU32(ImGuiCol.Text));
        }

        DrawChevron(fieldMin, fieldMax);
        PlaceComboPopup(fieldMin, fieldMax);
        var chosen = DrawIconComboPopup(options, current);
        ImGui.PopID();

        if (chosen is not { } chosenId)
        {
            return false;
        }

        selected_id = chosenId;
        return true;
    }

    private static int? DrawIconComboPopup(IReadOnlyList<IconOption> options, int selected_id)
    {
        using var popup = BeginCardPopup(IconComboPopupId);
        if (!popup.Success)
        {
            return null;
        }

        int? chosen = null;
        using (BeginComboRows(options.Count))
        {
            foreach (var option in options)
            {
                var rowTop = ImGui.GetCursorPosY();

                var isSelected = option.Id == selected_id;
                var rowHeight = ImGui.GetFrameHeight();
                var rowStart = ImGui.GetCursorPos();
                var clicked = ImGui.Selectable($"##IconOption{option.Id}", isSelected, ImGuiSelectableFlags.None, new Vector2(0, rowHeight));
                ImGui.SetCursorPos(rowStart);
                DrawOptionLabel(option.Icon, option.Name, rowHeight);
                if (clicked)
                {
                    chosen = option.Id;
                }

                MeasuredComboRowHeight = ImGui.GetCursorPosY() - rowTop;
            }
        }

        if (chosen != null)
        {
            ImGui.CloseCurrentPopup();
        }

        return chosen;
    }

    private static void DrawOptionLabel(TagIconChoice icon, string option_name, float row_height)
    {
        if (TagIcon.Has(icon.Type))
        {
            ListIconStrip.Draw([new ListIcon(icon)], ImGui.GetStyle().Colors[(int)ImGuiCol.Text], row_height, ImGui.GetFrameHeight() * OptionIconShare);
            ImGui.SameLine();
        }

        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + ((row_height - ImGui.GetTextLineHeight()) / 2f));
        ImGui.TextUnformatted(option_name);
    }

    private static float ComboRowExtraWidth(bool has_icons, int row_count)
    {
        var style = ImGui.GetStyle();
        var iconWidth = has_icons ? (ImGui.GetFrameHeight() * OptionIconShare) + style.ItemSpacing.X : 0f;
        var scrollbarWidth = row_count > MaxVisibleComboRows ? style.ScrollbarSize : 0f;
        return iconWidth + scrollbarWidth;
    }

    private static ImRaii.ChildDisposable BeginComboRows(int row_count)
    {
        var rowHeight = MeasuredComboRowHeight > 0f ? MeasuredComboRowHeight : ImGui.GetFrameHeightWithSpacing();
        var height = Math.Min(row_count, MaxVisibleComboRows) * rowHeight;
        return ImRaii.Child("##ComboRows", new Vector2(0, height), false);
    }

    #endregion

    #region Nested Classes

    public readonly record struct IconOption(int Id, string Name, TagIconChoice Icon);

    #endregion
}
