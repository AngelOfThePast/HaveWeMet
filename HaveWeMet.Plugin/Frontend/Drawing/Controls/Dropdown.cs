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

public static class Dropdown
{
    #region Fields

    private const string CheckPopupId = "##CheckDropdownPopup";
    private const string IconPopupId = "##IconDropdownPopup";
    private const int FillWidth = -1;
    private const int DefaultWidth = 100;
    private const int MaxVisibleOptions = 6;
    private const int SummaryNameCount = 2;
    private const float ChromeWidth = 84f;
    private const float RowLabelGap = 64f;
    private const float RowSpacing = 1f;
    private const float MaxWidthWithoutLabel = 0.9f;
    private const float PopupGap = 4f;
    private const float ChevronHalfWidth = 4f;
    private const float ChevronInset = 16f;
    private const float FieldIconInset = 8f;
    private const float OptionIconShare = 0.8f;

    #endregion

    #region Properties

    private static TextStyle LabelStyle { get; } = new(TextRole.Body, null);
    private static float MeasuredOptionHeight { get; set; }

    #endregion

    #region Drawing

    public static bool Draw(string control_id, ref int selected_index, IEnumerable<string> options, int dropdown_width = FillWidth)
    {
        var labels = options.ToArray();
        using var idScope = ImRaii.PushId(control_id);
        ImGui.SetNextItemWidth(FittedWidth(labels, dropdown_width, null));
        return GlassControls.ComboBox(ref selected_index, labels);
    }

    public static bool DrawRow(string title, ref int selected_index, IEnumerable<string> options, int dropdown_width = DefaultWidth, string? help = null)
    {
        var labels = options.ToArray();
        ImGuiHelpers.ScaledDummy(RowSpacing);
        var fieldWidth = FittedWidth(labels, dropdown_width, title);
        using var idScope = ImRaii.PushId(title);
        using var settingRow = SettingRow.Begin(title, title, help);
        ImGui.SetNextItemWidth(fieldWidth);
        return GlassControls.ComboBox(ref selected_index, labels);
    }

    public static bool DrawCheckRow(string title, IReadOnlyList<DropdownOption> options, ICollection<int> selected_ids, string? help = null, string? empty_text = null, Func<IDisposable?>? before_field = null)
    {
        var summary = CheckedSummary(options, selected_ids, empty_text ?? Language.None);
        var fieldWidth = CheckFieldWidth(options, summary, title);
        using var idScope = ImRaii.PushId(title);
        using var settingRow = SettingRow.Begin(title, $"##{title}_CheckDropdown", help);
        using var beforeField = before_field?.Invoke();
        return DrawCheckField(options, selected_ids, summary, fieldWidth);
    }

    public static bool DrawChecks(string control_id, IReadOnlyList<DropdownOption> options, ICollection<int> selected_ids)
    {
        var summary = CheckedSummary(options, selected_ids, Language.None);
        using var idScope = ImRaii.PushId(control_id);
        return DrawCheckField(options, selected_ids, summary, CheckFieldWidth(options, summary, null));
    }

    private static bool DrawCheckField(IReadOnlyList<DropdownOption> options, ICollection<int> selected_ids, string summary, float field_width)
    {
        if (GlassControls.Button($"{summary}##CheckDropdownField", field_width / ImGuiHelpers.GlobalScale))
        {
            ImGui.OpenPopup(CheckPopupId);
        }

        DrawChevronOnLastItem();
        PlacePopupBelowLastItem();
        using var popup = CardPopup.Begin(CheckPopupId);
        return popup.Success && DrawCheckOptions(options, selected_ids);
    }

    private static string CheckedSummary(IReadOnlyList<DropdownOption> options, ICollection<int> selected_ids, string empty_text)
    {
        var checkedNames = options.Where(o => selected_ids.Contains(o.Id))
                                  .Select(o => o.Name)
                                  .ToList();
        if (checkedNames.Count == 0)
        {
            return empty_text;
        }

        var shownNames = string.Join(", ", checkedNames.Take(SummaryNameCount));
        return checkedNames.Count > SummaryNameCount ? $"{shownNames} +{checkedNames.Count - SummaryNameCount}" : shownNames;
    }

    private static bool DrawCheckOptions(IReadOnlyList<DropdownOption> options, ICollection<int> selected_ids)
    {
        using var optionList = BeginOptionList(options.Count);
        var isChanged = false;
        foreach (var option in options)
        {
            var optionTop = ImGui.GetCursorPosY();
            isChanged |= DrawCheckOption(option, selected_ids);
            MeasuredOptionHeight = ImGui.GetCursorPosY() - optionTop;
        }

        return isChanged;
    }

    private static bool DrawCheckOption(DropdownOption option, ICollection<int> selected_ids)
    {
        using var idScope = ImRaii.PushId(option.Id);
        var isChecked = selected_ids.Contains(option.Id);
        var isToggled = PickedIcon.Has(option.Icon.Type) ? DrawIconCheckbox(option, ref isChecked) : GlassControls.Checkbox(ref isChecked, option.Name);
        if (isToggled && isChecked)
        {
            selected_ids.Add(option.Id);
        }
        else if (isToggled)
        {
            selected_ids.Remove(option.Id);
        }

        return isToggled;
    }

    private static bool DrawIconCheckbox(DropdownOption option, ref bool is_checked)
    {
        var isToggled = GlassControls.Checkbox(ref is_checked, string.Empty);
        var optionHeight = ImGui.GetItemRectSize().Y;
        ImGui.SameLine();
        DrawOptionLabel(option, optionHeight);
        if (ImGui.IsItemClicked())
        {
            is_checked = !is_checked;
            isToggled = true;
        }

        return isToggled;
    }

    public static bool DrawWithIcons(string control_id, IReadOnlyList<DropdownOption> options, ref int selected_id)
    {
        using var idScope = ImRaii.PushId(control_id);
        var openedId = selected_id;
        var selectedOption = options.FirstOrDefault(o => o.Id == openedId);
        if (GlassControls.Button($"{selectedOption.Name}##IconDropdownField", ImGui.GetContentRegionAvail().X / ImGuiHelpers.GlobalScale))
        {
            ImGui.OpenPopup(IconPopupId);
        }

        if (PickedIcon.Has(selectedOption.Icon.Type))
        {
            var iconSize = ImGui.GetFrameHeight() * OptionIconShare;
            var iconTop = (ImGui.GetItemRectMin().Y + ImGui.GetItemRectMax().Y - iconSize) / 2f;
            var iconMin = new Vector2(ImGui.GetItemRectMin().X + (FieldIconInset * ImGuiHelpers.GlobalScale), iconTop);
            PickedIcon.Draw(selectedOption.Icon.Type, selectedOption.Icon.Id, iconMin, iconSize, ImGui.GetColorU32(ImGuiCol.Text));
        }

        DrawChevronOnLastItem();
        PlacePopupBelowLastItem();
        var chosenId = DrawIconPopup(options, selected_id);
        selected_id = chosenId ?? selected_id;
        return chosenId != null;
    }

    private static int? DrawIconPopup(IReadOnlyList<DropdownOption> options, int selected_id)
    {
        using var popup = CardPopup.Begin(IconPopupId);
        if (!popup.Success)
        {
            return null;
        }

        int? chosenId = null;
        using (BeginOptionList(options.Count))
        {
            foreach (var option in options)
            {
                var optionStart = ImGui.GetCursorPos();
                var optionHeight = ImGui.GetFrameHeight();
                if (ImGui.Selectable($"##IconOption{option.Id}", option.Id == selected_id, ImGuiSelectableFlags.None, new Vector2(0, optionHeight)))
                {
                    chosenId = option.Id;
                }

                ImGui.SetCursorPos(optionStart);
                DrawOptionLabel(option, optionHeight);
                MeasuredOptionHeight = ImGui.GetCursorPosY() - optionStart.Y;
            }
        }

        if (chosenId != null)
        {
            ImGui.CloseCurrentPopup();
        }

        return chosenId;
    }

    private static void DrawChevronOnLastItem()
    {
        var halfWidth = ChevronHalfWidth * ImGuiHelpers.GlobalScale;
        var halfHeight = halfWidth / 2f;
        var centerX = ImGui.GetItemRectMax().X - (ChevronInset * ImGuiHelpers.GlobalScale);
        var centerY = (ImGui.GetItemRectMin().Y + ImGui.GetItemRectMax().Y) / 2f;
        var left = new Vector2(centerX - halfWidth, centerY - halfHeight);
        var right = new Vector2(centerX + halfWidth, centerY - halfHeight);
        var tip = new Vector2(centerX, centerY + halfHeight);
        ImGui.GetWindowDrawList().AddTriangleFilled(left, right, tip, ImGui.GetColorU32(ImGuiCol.Text));
    }

    private static void DrawOptionLabel(DropdownOption option, float option_height)
    {
        if (PickedIcon.Has(option.Icon.Type))
        {
            ListIconStrip.Draw([new ListIcon(option.Icon)], ImGui.GetStyle().Colors[(int)ImGuiCol.Text], option_height, ImGui.GetFrameHeight() * OptionIconShare);
            ImGui.SameLine();
        }

        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + ((option_height - ImGui.GetTextLineHeight()) / 2f));
        ImGui.TextUnformatted(option.Name);
    }

    #endregion

    #region Layout

    private static float FittedWidth(string[] labels, int dropdown_width, string? row_title)
    {
        if (dropdown_width == FillWidth)
        {
            return FillWidth;
        }

        var look = Plugin.Glass.Look;
        var widestLabel = labels.Select(l => TextPaint.Measure(l, LabelStyle, in look, ImGuiHelpers.GlobalScale).X)
                                .DefaultIfEmpty()
                                .Max();
        var defaultWidth = Math.Min(ImGui.GetWindowSize().X / 2f, dropdown_width * ImGuiHelpers.GlobalScale);
        var wantedWidth = Math.Max(defaultWidth, widestLabel + (ChromeWidth * ImGuiHelpers.GlobalScale));
        var maxWidth = row_title == null
            ? ImGui.GetWindowWidth() * MaxWidthWithoutLabel
            : ImGui.GetContentRegionAvail().X - ImGui.CalcTextSize(row_title).X - (RowLabelGap * ImGuiHelpers.GlobalScale);
        return maxWidth > 0f ? Math.Min(wantedWidth, maxWidth) : wantedWidth;
    }

    private static float CheckFieldWidth(IReadOnlyList<DropdownOption> options, string summary, string? row_title)
    {
        var labels = options.Select(o => o.Name)
                            .Append(summary)
                            .ToArray();
        return FittedWidth(labels, DefaultWidth, row_title) + ExtraOptionWidth(options);
    }

    private static float ExtraOptionWidth(IReadOnlyList<DropdownOption> options)
    {
        var style = ImGui.GetStyle();
        var iconWidth = options.Any(o => PickedIcon.Has(o.Icon.Type)) ? (ImGui.GetFrameHeight() * OptionIconShare) + style.ItemSpacing.X : 0f;
        var scrollbarWidth = options.Count > MaxVisibleOptions ? style.ScrollbarSize : 0f;
        return iconWidth + scrollbarWidth;
    }

    private static void PlacePopupBelowLastItem()
    {
        var fieldMin = ImGui.GetItemRectMin();
        var fieldMax = ImGui.GetItemRectMax();
        var popupWidth = fieldMax.X - fieldMin.X;
        var windowRight = ImGui.GetWindowPos().X + ImGui.GetWindowSize().X;
        ImGui.SetNextWindowPos(new Vector2(Math.Min(fieldMin.X, windowRight - popupWidth), fieldMax.Y + (PopupGap * ImGuiHelpers.GlobalScale)));
        ImGui.SetNextWindowSize(new Vector2(popupWidth, 0f));
    }

    private static ImRaii.ChildDisposable BeginOptionList(int option_count)
    {
        var optionHeight = MeasuredOptionHeight > 0f ? MeasuredOptionHeight : ImGui.GetFrameHeightWithSpacing();
        return ImRaii.Child("##DropdownOptions", new Vector2(0, Math.Min(option_count, MaxVisibleOptions) * optionHeight), false);
    }

    #endregion
}

public readonly record struct DropdownOption(int Id, string Name, TagIconChoice Icon = default);
