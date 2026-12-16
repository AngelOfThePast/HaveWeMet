using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using HaveWeMet.Models;
using HaveWeMet.Windows.Components;

namespace HaveWeMet.Windows;

public static partial class Helper
{
    private const int MaxVisibleComboRows = 6;
    private const string IconComboPopupId = "##IconComboPopup";
    private const float FieldIconInset = 8f;
    private const float OptionIconShare = 0.8f;

    private static float MeasuredComboRowHeight;

    public readonly record struct IconOption(int Id, string Name, TagIconChoice Icon);

    public static bool IconComboRow(string title, IReadOnlyList<IconOption> options, ref int selectedId, int minWidth, string? help = null, Action? drawBefore = null)
    {
        var names = options.Select(option => option.Name).ToArray();
        var fieldWidth = ResolveComboWidth(names, minWidth, title) + ComboRowExtraWidth(options.Any(option => TagIcon.Has(option.Icon.Type)), options.Count);
        using var row = BeginSettingRow(title, $"##{title}_IconCombo", help);
        drawBefore?.Invoke();
        return IconCombo(title, options, ref selectedId, fieldWidth);
    }

    public static bool IconCombo(string id, IReadOnlyList<IconOption> options, ref int selectedId) =>
        IconCombo(id, options, ref selectedId, ImGui.GetContentRegionAvail().X);

    private static bool IconCombo(string id, IReadOnlyList<IconOption> options, ref int selectedId, float fieldWidth)
    {
        var current = selectedId;
        var selected = options.FirstOrDefault(option => option.Id == current);

        ImGui.PushID(id);
        if (GlassControls.Button($"{selected.Name}##IconComboField", fieldWidth / ImGuiHelpers.GlobalScale))
            ImGui.OpenPopup(IconComboPopupId);

        var fieldMin = ImGui.GetItemRectMin();
        var fieldMax = ImGui.GetItemRectMax();
        DrawFieldIcon(selected.Icon, fieldMin, fieldMax);
        DrawChevron(fieldMin, fieldMax);
        PlaceComboPopup(fieldMin, fieldMax);
        var chosen = DrawIconComboPopup(options, current);
        ImGui.PopID();

        if (chosen is not { } chosenId)
            return false;

        selectedId = chosenId;
        return true;
    }

    private static void DrawFieldIcon(TagIconChoice icon, Vector2 fieldMin, Vector2 fieldMax)
    {
        if (!TagIcon.Has(icon.Type))
            return;

        var size = ImGui.GetFrameHeight() * OptionIconShare;
        var top = (fieldMin.Y + fieldMax.Y - size) / 2f;
        TagIcon.Draw(icon.Type, icon.Id, new Vector2(fieldMin.X + (FieldIconInset * ImGuiHelpers.GlobalScale), top), size, ImGui.GetColorU32(ImGuiCol.Text));
    }

    private static int? DrawIconComboPopup(IReadOnlyList<IconOption> options, int selectedId)
    {
        using var popup = BeginCardPopup(IconComboPopupId);
        if (!popup.Success)
            return null;

        int? chosen = null;
        using (BeginComboRows(options.Count))
        {
            foreach (var option in options)
            {
                var rowTop = ImGui.GetCursorPosY();
                if (DrawIconOption(option, option.Id == selectedId))
                    chosen = option.Id;

                MeasuredComboRowHeight = ImGui.GetCursorPosY() - rowTop;
            }
        }

        if (chosen != null)
            ImGui.CloseCurrentPopup();

        return chosen;
    }

    private static bool DrawIconOption(IconOption option, bool isSelected)
    {
        var rowHeight = ImGui.GetFrameHeight();
        var rowStart = ImGui.GetCursorPos();
        var clicked = ImGui.Selectable($"##IconOption{option.Id}", isSelected, ImGuiSelectableFlags.None, new Vector2(0, rowHeight));
        ImGui.SetCursorPos(rowStart);
        DrawOptionLabel(option.Icon, option.Name, rowHeight);
        return clicked;
    }

    private static void DrawOptionLabel(TagIconChoice icon, string name, float rowHeight)
    {
        if (TagIcon.Has(icon.Type))
        {
            ListIconStrip.Draw([new ListIcon(icon)], ImGui.GetStyle().Colors[(int)ImGuiCol.Text], rowHeight, ImGui.GetFrameHeight() * OptionIconShare);
            ImGui.SameLine();
        }

        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + ((rowHeight - ImGui.GetTextLineHeight()) / 2f));
        ImGui.TextUnformatted(name);
    }

    private static float ComboRowExtraWidth(bool hasIcons, int rowCount)
    {
        var style = ImGui.GetStyle();
        var iconWidth = hasIcons ? (ImGui.GetFrameHeight() * OptionIconShare) + style.ItemSpacing.X : 0f;
        var scrollbarWidth = rowCount > MaxVisibleComboRows ? style.ScrollbarSize : 0f;
        return iconWidth + scrollbarWidth;
    }

    private static ImRaii.ChildDisposable BeginComboRows(int rowCount)
    {
        var rowHeight = MeasuredComboRowHeight > 0f ? MeasuredComboRowHeight : ImGui.GetFrameHeightWithSpacing();
        var height = Math.Min(rowCount, MaxVisibleComboRows) * rowHeight;
        return ImRaii.Child("##ComboRows", new Vector2(0, height), false);
    }
}
