using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Glasswork.Backend;

namespace HaveWeMet;

public class NameplateMarksTab : SettingsScreenBase
{
    #region Fields

    private const string EmptySlot = "_";
    private const string CountSign = "x";
    private const string ColorPopupId = "##MarkSlotColors";
    private const int MaxNameLength = 40;
    private const int LowestCount = 1;
    private const float NumberWidth = 50f;
    private const float NameWidth = 320f;
    private const float ComboWidth = 160f;
    private const float CategoryWidthShare = 0.35f;
    private const float SlotWidthShare = 1.2f;
    private const float SlotRounding = 6f;
    private const float ButtonAlpha = 0.18f;
    private const float HoveredAlpha = 0.28f;
    private const float SelectedAlpha = 0.5f;
    private const float ButtonTextPadding = 24f;
    private const string CellGrowId = "Grow";
    private const float SectionGap = 6f;
    private const float HelpIconSize = 30f;
    private const float HelpIconInset = 8f;
    private const float HelpIconGrow = 1.15f;
    private const float PreviewGap = 24f;
    private const float RowPadding = 4f;

    #endregion

    #region Properties

    private static (MarkPlaces Place, string Name, string Help)[] PlaceNames =>
    [
        (MarkPlaces.Overworld, Language.Overworld, Language.MarksInOverworldTooltip),
        (MarkPlaces.FieldOps, Language.FieldOps, Language.MarksInFieldOpsTooltip),
        (MarkPlaces.Duties, Language.Duties, Language.MarksInDutiesTooltip),
        (MarkPlaces.HighEndDuties, Language.HighEndDuties, Language.MarksInHighEndDutiesTooltip),
    ];

    private static string[] TypeNames => [Language.Known, Language.ClearedWith, Language.SeenWith];

    private static string[] ResolutionNames => [Language.AnyCondition, Language.AllConditions, Language.AtLeast];

    private ConfirmPrompt DeletePrompt { get; } = new("##DeleteMarkRule");
    private NumberBox CountBox { get; } = new(NumberWidth);
    private DragToReorder RuleOrder { get; } = new();
    private ClickableRows RuleRows { get; } = new();
    private MarkRule? ExpandedRule { get; set; }
    private int SelectedSlot { get; set; }
    private float NameFieldHeight { get; set; }
    private float BoxHeight { get; set; }
    private float CheckboxHeight { get; set; }
    private float ShownInRight { get; set; }
    private float RemoveButtonWidth { get; set; }
    private float DeleteButtonWidth { get; set; }

    #endregion

    #region Drawing

    public override void Draw()
    {
        var rules = this.Config.MarkRules;
        using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
        {
            PanelText.Wrapped(Language.MarkRulesExplanation);
        }

        if (!this.Config.ShowNameplateMarks)
        {
            PanelText.Wrapped(Language.MarksSwitchedOff);
        }

        ImGuiHelpers.ScaledDummy(2f);
        this.RuleOrder.BeginList();
        var previewOffset = WidestLabel(rules) + (PreviewGap * ImGuiHelpers.GlobalScale);
        Gw.BeginCard(0f, null);
        for (var index = 0; index < rules.Count; index++)
        {
            using var idScope = ImRaii.PushId(index);
            if (index > 0)
            {
                DrawDivider();
            }

            this.RuleOrder.AddRow();
            this.DrawRuleHeader(rules[index], index, previewOffset);
            if (rules[index] == this.ExpandedRule && !this.RuleOrder.IsDragging)
            {
                this.DrawEditor(rules[index]);
            }
        }

        var listEnd = ImGui.GetCursorScreenPos();
        var listWidth = ImGui.GetContentRegionAvail().X;
        Gw.EndCard();
        var move = this.RuleOrder.EndList(listEnd, listWidth);
        if (move != null)
        {
            var movedRule = rules[move.Value.From];
            rules.RemoveAt(move.Value.From);
            rules.Insert(move.Value.To, movedRule);
            this.Save();
        }

        if (GlassControls.Button(Language.AddRule))
        {
            this.AddRule(rules);
        }

        TooltipForLastItem(Language.AddMarkRuleTooltip);
        this.DeletePrompt.Draw();
    }

    private void DrawRuleHeader(MarkRule rule, int index, float preview_offset)
    {
        var rowMin = ImGui.GetCursorScreenPos();
        var rowWidth = ImGui.GetContentRegionAvail().X;
        var padding = RowPadding * ImGuiHelpers.GlobalScale;
        var spacing = ImGui.GetStyle().ItemSpacing.X;
        using var font = Plugin.Fonts.PlayerList.Push();
        var textHeight = ImGui.GetTextLineHeight();
        var isExpanded = rule == this.ExpandedRule;
        var rowHeight = Math.Max(textHeight + (padding * 2f), isExpanded ? this.NameFieldHeight : 0f);
        var textTop = rowMin.Y + ((rowHeight - textHeight) / 2f);
        ImGui.InvisibleButton("##DragRule", new Vector2(rowHeight, rowHeight));
        var isGripHovered = ImGui.IsItemHovered();
        this.RuleOrder.UseLastItemAsGrip(index);
        Gw.TooltipFor(isGripHovered, Language.DragToChangePriority);
        DrawIconCentered(FontAwesomeIcon.GripLines, rowMin, rowHeight);

        var chevronMin = rowMin + new Vector2(rowHeight, 0f);
        Gw.TooltipFor(IsHovering(chevronMin, chevronMin + new Vector2(rowHeight, rowHeight)), isExpanded ? Language.CloseMarkRuleTooltip : Language.OpenMarkRuleTooltip);
        DrawIconCentered(isExpanded ? FontAwesomeIcon.ChevronDown : FontAwesomeIcon.ChevronRight, chevronMin, rowHeight);
        var labelLeft = rowMin.X + (rowHeight * 2f) + spacing;
        ImGui.SetCursorScreenPos(new Vector2(labelLeft, textTop));
        var isNameHovered = false;
        if (isExpanded)
        {
            ImGui.TextUnformatted($"{index + 1}.");
            ImGui.SameLine();
            ImGui.SetCursorScreenPos(new Vector2(ImGui.GetCursorScreenPos().X, rowMin.Y + ((rowHeight - this.NameFieldHeight) / 2f)));
            isNameHovered = this.DrawNameField(rule);
        }
        else
        {
            ImGui.TextUnformatted(LabelOf(rule, index));
            ImGui.SetCursorScreenPos(new Vector2(labelLeft + preview_offset, textTop));
            DrawPreview(rule);
        }

        ImGui.SetCursorScreenPos(rowMin);
        ImGui.Dummy(new Vector2(rowWidth, rowHeight));
        if (this.RuleRows.Draw(index, rowMin, rowWidth, isGripHovered || isNameHovered || this.RuleOrder.IsDragging))
        {
            if (isExpanded)
            {
                this.ExpandedRule = null;
            }
            else
            {
                this.Expand(rule);
            }
        }
    }

    private bool DrawNameField(MarkRule rule)
    {
        using var idScope = ImRaii.PushId("Name");
        var typedName = rule.Name;
        ImGui.SetNextItemWidth(NameWidth * ImGuiHelpers.GlobalScale);
        if (GlassControls.TextField(ref typedName, Language.MarkRuleNameHint, MaxNameLength))
        {
            rule.Name = typedName;
            this.Save();
        }

        var min = ImGui.GetItemRectMin();
        var max = ImGui.GetItemRectMax();
        this.NameFieldHeight = max.Y - min.Y;
        TooltipForLastItem(Language.MarkRuleNameTooltip);
        return ImGui.IsMouseHoveringRect(min, max);
    }

    private static void DrawDivider()
    {
        var start = ImGui.GetCursorScreenPos();
        var dividerWidth = ImGui.GetContentRegionAvail().X;
        ImGui.GetWindowDrawList().AddLine(start, start + new Vector2(dividerWidth, 0f), ImGui.GetColorU32(ImGuiCol.Separator), ImGuiHelpers.GlobalScale);
        ImGui.Dummy(new Vector2(dividerWidth, ImGuiHelpers.GlobalScale));
    }

    private static void DrawIconCentered(FontAwesomeIcon icon, Vector2 box_min, float box_size)
    {
        using var font = ImRaii.PushFont(UiBuilder.IconFont);
        var iconText = icon.ToIconString();
        var position = box_min + ((new Vector2(box_size, box_size) - ImGui.CalcTextSize(iconText)) / 2f);
        ImGui.GetWindowDrawList().AddText(position, ImGui.GetColorU32(ImGuiCol.Text), iconText);
    }

    private static void DrawPreview(MarkRule rule)
    {
        for (var index = 0; index < MarkRule.SlotCount; index++)
        {
            if (index == MarkRule.SlotsPerSide)
            {
                ImGui.TextUnformatted(Language.PreviewPlayerName);
                ImGui.SameLine();
            }

            DrawSlotGlyph(rule.Slots.ElementAtOrDefault(index));
            ImGui.SameLine();
        }

        ImGui.NewLine();
    }

    private static void DrawSlotGlyph(MarkSlot slot)
    {
        if (slot.Shape == NameplateMarkShape.None)
        {
            ImGui.TextDisabled(EmptySlot);
        }
        else
        {
            ImGui.TextColored(MarkedName.ColorOf(slot), PlayerNameplateService.GlyphOf(slot.Shape));
        }
    }

    private void DrawEditor(MarkRule rule)
    {
        using var idScope = ImRaii.PushId("MarkRuleEditor");
        ImGuiHelpers.ScaledDummy(SectionGap);
        this.DrawBigPreview(rule);
        this.DrawSlotEditor(rule);
        ImGuiHelpers.ScaledDummy(SectionGap);
        DrawDivider();
        ImGuiHelpers.ScaledDummy(SectionGap);
        var rightEdge = ImGui.GetCursorScreenPos().X + ImGui.GetContentRegionAvail().X;
        var settingsTop = ImGui.GetCursorScreenPos().Y;

        this.DrawShownIn(rule);
        this.DrawRuleHelp(rule, new Vector2(rightEdge, settingsTop + (this.CheckboxHeight / 2f)));
        this.DrawType(rule);
        if (rule.Type != MarkRuleType.Known)
        {
            if (rule.Conditions.Count > 1)
            {
                ImGui.SameLine();
                this.DrawResolution(rule);
            }

            this.DrawConditions(rule);
        }

        ImGui.SameLine();
        ImGui.SetCursorScreenPos(new Vector2(rightEdge - this.DeleteButtonWidth, ImGui.GetCursorScreenPos().Y));
        if (GlassControls.Button(Language.DeleteRule))
        {
            this.DeletePrompt.AskToConfirm(string.Format(Language.DeleteMarkRuleQuestion, rule.Name), Language.DeleteRule, () => this.Delete(rule));
        }

        this.DeleteButtonWidth = ImGui.GetItemRectSize().X;
        TooltipForLastItem(Language.DeleteMarkRuleTooltip);
        ImGuiHelpers.ScaledDummy(SectionGap);
    }

    private void DrawBigPreview(MarkRule rule)
    {
        var bigFont = Plugin.Fonts.BannerTitle;
        using (bigFont.Push())
        {
            if (BigPreviewWidth() > ImGui.GetContentRegionAvail().X)
            {
                bigFont = Plugin.Fonts.Heading;
            }
        }

        int hoveredSlot;
        using (bigFont.Push())
        {
            hoveredSlot = this.DrawBigSlots(rule);
        }

        if (hoveredSlot >= 0)
        {
            var isBeforeName = hoveredSlot < MarkRule.SlotsPerSide;
            var slotNumber = isBeforeName ? hoveredSlot + 1 : hoveredSlot - MarkRule.SlotsPerSide + 1;
            var shapeName = NameOf(rule.Slots.ElementAtOrDefault(hoveredSlot).Shape);
            Gw.TooltipFor(true, string.Format(isBeforeName ? Language.SlotBeforeName : Language.SlotAfterName, slotNumber, shapeName));
        }
    }

    private void DrawShownIn(MarkRule rule)
    {
        DrawInlineLabel(Language.ShownIn, this.CheckboxHeight, Language.MarkShownInTooltip);
        foreach (var (place, placeName, help) in PlaceNames)
        {
            var isShown = (rule.ShownIn & place) != MarkPlaces.None;
            if (GlassControls.Checkbox(ref isShown, placeName))
            {
                rule.ShownIn ^= place;
                this.Save();
            }

            this.CheckboxHeight = ImGui.GetItemRectSize().Y;
            this.ShownInRight = ImGui.GetItemRectMax().X;
            TooltipForLastItem(help);
            ImGui.SameLine();
        }

        ImGui.NewLine();
    }

    private void DrawRuleHelp(MarkRule rule, Vector2 right_center)
    {
        var halfSize = HelpIconSize * ImGuiHelpers.GlobalScale / 2f;
        var center = right_center - new Vector2((HelpIconInset * ImGuiHelpers.GlobalScale) + halfSize, 0f);
        var spacing = ImGui.GetStyle().ItemSpacing.X;
        var labelSize = ImGui.CalcTextSize(Language.WhatThisRuleDoes);
        var labelMin = new Vector2(center.X - halfSize - spacing - labelSize.X, center.Y - (labelSize.Y / 2f));
        var hoverMin = center - new Vector2(halfSize, halfSize);
        if (labelMin.X > this.ShownInRight + spacing)
        {
            ImGui.GetWindowDrawList().AddText(labelMin, ImGui.GetColorU32(ImGuiCol.Text), Language.WhatThisRuleDoes);
            hoverMin.X = labelMin.X;
        }

        var isHovered = IsHovering(hoverMin, center + new Vector2(halfSize, halfSize));
        var iconSize = halfSize * 2f * (isHovered ? HelpIconGrow : 1f);
        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            var icon = FontAwesomeIcon.QuestionCircle.ToIconString();
            var drawnSize = ImGui.CalcTextSize(icon) * (iconSize / ImGui.GetFontSize());
            ImGui.GetWindowDrawList().AddText(ImGui.GetFont(), iconSize, center - (drawnSize / 2f), Plugin.Glass.Look.Accent.ToAbgr(), icon);
        }

        Gw.TooltipFor(isHovered, MarkRuleDescription.Of(rule));
    }

    private static void TooltipForLastItem(string tooltip) => Gw.TooltipFor(IsHovering(ImGui.GetItemRectMin(), ImGui.GetItemRectMax()), tooltip);

    private static bool IsHovering(Vector2 min, Vector2 max) => ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(min, max);

    private static string TypeTooltip(MarkRuleType type)
    {
        return type switch
        {
            MarkRuleType.ClearedWith => Language.ClearedWithTooltip,
            MarkRuleType.SeenWith => Language.SeenWithTooltip,
            _ => Language.KnownTooltip,
        };
    }

    private static string ResolutionTooltip(MarkResolution resolution)
    {
        return resolution switch
        {
            MarkResolution.All => Language.AllConditionsTooltip,
            MarkResolution.AtLeast => Language.AtLeastConditionsTooltip,
            _ => Language.AnyConditionTooltip,
        };
    }

    private void DrawType(MarkRule rule)
    {
        DrawInlineLabel(Language.RuleType, this.BoxHeight, TypeTooltip(rule.Type));
        using var idScope = ImRaii.PushId("Type");
        var type = (int)rule.Type;
        ImGui.SetNextItemWidth(ComboWidth * ImGuiHelpers.GlobalScale);
        if (GlassControls.ComboBox(ref type, TypeNames))
        {
            rule.Type = (MarkRuleType)type;
            ReplaceImpossibleConditions(rule);
            this.Save();
        }

        this.BoxHeight = ImGui.GetItemRectSize().Y;
        TooltipForLastItem(TypeTooltip(rule.Type));
    }

    private static void DrawInlineLabel(string label, float height, string help)
    {
        var start = ImGui.GetCursorScreenPos();
        var labelSize = ImGui.CalcTextSize(label);
        ImGui.GetWindowDrawList().AddText(new Vector2(start.X, start.Y + ((height - labelSize.Y) / 2f)), ImGui.GetColorU32(ImGuiCol.Text), label);
        Gw.TooltipFor(IsHovering(start, start + new Vector2(labelSize.X, height)), help);
        ImGui.SetCursorScreenPos(new Vector2(start.X + labelSize.X + ImGui.GetStyle().ItemSpacing.X, start.Y));
    }

    private void DrawConditions(MarkRule rule)
    {
        PanelText.Heading(Language.Conditions);
        TooltipForLastItem(Language.MarkConditionsTooltip);
        var countTooltip = rule.Type == MarkRuleType.ClearedWith ? Language.MarkClearCountTooltip : Language.MarkSeenCountTooltip;
        var categories = CategoriesFor(rule.Type);
        for (var index = 0; index < rule.Conditions.Count; index++)
        {
            using var idScope = ImRaii.PushId($"Condition{index}");
            if (this.DrawCondition(rule.Conditions[index], index, categories, countTooltip))
            {
                this.Save();
            }

            ImGui.SameLine();
            if (GlassControls.IconButton(FontAwesomeIcon.Times, ButtonStyle.Plain, ButtonSize.Small, Language.RemoveMarkCondition))
            {
                rule.Conditions.RemoveAt(index);
                this.Save();
                break;
            }

            this.RemoveButtonWidth = ImGui.GetItemRectSize().X;
        }

        if (GlassControls.Button(Language.AddCondition))
        {
            rule.Conditions.Add(new MarkCondition { Category = categories.FirstOrDefault() });
            this.Save();
        }

        TooltipForLastItem(Language.AddMarkConditionTooltip);
    }

    private bool DrawCondition(MarkCondition condition, int index, List<DutyCategory> categories, string count_tooltip)
    {
        var isChanged = false;
        using var categoryId = ImRaii.PushId("Category");
        var spacing = ImGui.GetStyle().ItemSpacing.X;
        var hasDuties = DutyCategories.HasSpecificDuties(condition.Category);
        var boxesWidth = MathF.Floor(ImGui.GetContentRegionAvail().X - (NumberWidth * ImGuiHelpers.GlobalScale) - ImGui.CalcTextSize(CountSign).X - this.RemoveButtonWidth - (spacing * 3f));
        var categoryWidth = hasDuties ? MathF.Floor((boxesWidth - spacing) * CategoryWidthShare) : boxesWidth;
        var categoryIndex = Math.Max(0, categories.IndexOf(condition.Category));
        var categoryNames = categories.Select(DutyCategories.Name)
                                      .ToArray();
        ImGui.SetNextItemWidth(categoryWidth);
        if (GlassControls.ComboBox(ref categoryIndex, categoryNames))
        {
            condition.Category = categories[categoryIndex];
            condition.TerritoryId = 0;
            condition.RaidId = null;
            isChanged = true;
        }

        TooltipForLastItem(Language.MarkDutyTypeTooltip);
        if (hasDuties)
        {
            ImGui.SameLine();
            isChanged |= DrawConditionDuty(condition, boxesWidth - spacing - categoryWidth);
        }

        ImGui.SameLine();
        DrawInlineLabel(CountSign, this.BoxHeight, count_tooltip);
        var count = condition.Count;
        if (this.CountBox.Draw($"Count{index}", ref count, LowestCount))
        {
            condition.Count = count;
            isChanged = true;
        }

        TooltipForLastItem(count_tooltip);
        return isChanged;
    }

    private static bool DrawConditionDuty(MarkCondition condition, float duty_width)
    {
        using var idScope = ImRaii.PushId("Duty");
        var duties = DutySettings.ChoicesOf(condition.Category);
        var dutyIndex = duties.FindIndex(d => IsChosen(d, condition)) + 1;
        var dutyNames = duties.Select(d => d.Name)
                              .Prepend(Language.AnyDuty)
                              .ToArray();
        ImGui.SetNextItemWidth(duty_width);
        var isChanged = GlassControls.ComboBox(ref dutyIndex, dutyNames);
        if (isChanged)
        {
            DutyChoice? choice = dutyIndex > 0 ? duties[dutyIndex - 1] : null;
            condition.TerritoryId = choice?.Duty?.TerritoryId ?? 0;
            condition.RaidId = choice?.RaidId;
        }

        TooltipForLastItem(Language.MarkDutyTooltip);
        return isChanged;
    }

    private void DrawResolution(MarkRule rule)
    {
        DrawInlineLabel(Language.MatchesWhen, this.BoxHeight, ResolutionTooltip(rule.Resolution));
        using var idScope = ImRaii.PushId("Resolution");
        var resolution = (int)rule.Resolution;
        ImGui.SetNextItemWidth(ComboWidth * ImGuiHelpers.GlobalScale);
        if (GlassControls.ComboBox(ref resolution, ResolutionNames))
        {
            rule.Resolution = (MarkResolution)resolution;
            this.Save();
        }

        TooltipForLastItem(ResolutionTooltip(rule.Resolution));
        if (rule.Resolution == MarkResolution.AtLeast)
        {
            this.DrawAtLeast(rule);
        }
    }

    private void DrawAtLeast(MarkRule rule)
    {
        ImGui.SameLine();
        rule.AtLeast = Math.Clamp(rule.AtLeast, 1, rule.Conditions.Count);
        var atLeast = rule.AtLeast;
        if (this.CountBox.Draw("AtLeast", ref atLeast, LowestCount, rule.Conditions.Count))
        {
            rule.AtLeast = atLeast;
            this.Save();
        }

        TooltipForLastItem(Language.MarkAtLeastTooltip);
    }

    private int DrawBigSlots(MarkRule rule)
    {
        var hoveredSlot = -1;
        var start = ImGui.GetCursorScreenPos();
        var cell = SlotSize();
        var spacing = ImGui.GetStyle().ItemSpacing.X;
        var left = start.X + Math.Max(0f, (ImGui.GetContentRegionAvail().X - BigPreviewWidth()) / 2f);
        for (var index = 0; index < MarkRule.SlotCount; index++)
        {
            if (index == MarkRule.SlotsPerSide)
            {
                ImGui.SetCursorScreenPos(new Vector2(left + spacing, start.Y));
                ImGui.TextUnformatted(Language.PreviewPlayerName);
                left += ImGui.CalcTextSize(Language.PreviewPlayerName).X + (spacing * 2f);
            }

            ImGui.SetCursorScreenPos(new Vector2(left, start.Y));
            if (DrawSlotCell($"Slot{index}", rule.Slots.ElementAtOrDefault(index), index == this.SelectedSlot, 0f, out var isHovered))
            {
                this.SelectedSlot = index;
            }

            if (isHovered)
            {
                hoveredSlot = index;
            }

            left += cell.X;
        }

        ImGui.SetCursorScreenPos(start);
        ImGui.Dummy(new Vector2(ImGui.GetContentRegionAvail().X, cell.Y));
        return hoveredSlot;
    }

    private static bool DrawSlotCell(string control_id, MarkSlot slot, bool is_selected, float resting_alpha, out bool is_hovered)
    {
        var isEmpty = slot.Shape == NameplateMarkShape.None;
        var glyph = isEmpty ? EmptySlot : PlayerNameplateService.GlyphOf(slot.Shape);
        var color = isEmpty ? ImGui.GetColorU32(ImGuiCol.TextDisabled) : ImGui.GetColorU32(MarkedName.ColorOf(slot));
        return DrawCell(control_id, SlotSize(), glyph, GlyphCenter(glyph), color, is_selected, resting_alpha, out is_hovered);
    }

    private static bool DrawTextCell(string control_id, string cell_text, float height, out bool is_hovered)
    {
        var textSize = ImGui.CalcTextSize(cell_text);
        var cellSize = new Vector2(textSize.X + (ButtonTextPadding * ImGuiHelpers.GlobalScale), height);
        return DrawCell(control_id, cellSize, cell_text, textSize / 2f, ImGui.GetColorU32(ImGuiCol.Text), false, ButtonAlpha, out is_hovered);
    }

    private static bool DrawCell(string control_id, Vector2 cell_size, string cell_text, Vector2 text_center, uint color, bool is_selected, float resting_alpha, out bool is_hovered)
    {
        using var pushedId = ImRaii.PushId(control_id);
        using var grow = HoverGrow.Begin(CellGrowId, cell_size.X);
        var min = ImGui.GetCursorScreenPos();
        var isClicked = ImGui.InvisibleButton("##Cell", cell_size);
        is_hovered = ImGui.IsItemHovered();
        var unselectedAlpha = is_hovered ? HoveredAlpha : resting_alpha;
        var alpha = is_selected ? SelectedAlpha : unselectedAlpha;
        if (is_hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }

        var drawList = ImGui.GetWindowDrawList();
        drawList.AddRectFilled(min, min + cell_size, Plugin.Glass.Look.Accent.WithAlpha(alpha).ToAbgr(), SlotRounding * ImGuiHelpers.GlobalScale);
        drawList.AddText(min + (cell_size / 2f) - text_center, color, cell_text);
        return isClicked;
    }

    private void DrawSlotEditor(MarkRule rule)
    {
        using var idScope = ImRaii.PushId("SlotEditor");
        var slot = rule.Slots.ElementAtOrDefault(this.SelectedSlot);
        var shapes = Enum.GetValues<NameplateMarkShape>();
        var start = ImGui.GetCursorScreenPos();
        var editorWidth = ImGui.GetContentRegionAvail().X;
        var spacing = ImGui.GetStyle().ItemSpacing.X;
        var hoveredName = string.Empty;
        var labelWidth = ImGui.CalcTextSize(Language.PickIcon).X + spacing;
        Vector2 cell;
        using (Plugin.Fonts.Heading.Push())
        {
            cell = SlotSize();
        }

        var left = start.X + Math.Max(0f, (editorWidth - labelWidth - ((cell.X + spacing) * (shapes.Length + 3))) / 2f);
        ImGui.SetCursorScreenPos(new Vector2(left, start.Y));
        DrawInlineLabel(Language.PickIcon, cell.Y, Language.PickIconTooltip);
        left += labelWidth;
        using (Plugin.Fonts.Heading.Push())
        {
            foreach (var shape in shapes)
            {
                ImGui.SetCursorScreenPos(new Vector2(left, start.Y));
                if (DrawSlotCell($"Shape{shape}", slot with { Shape = shape }, shape == slot.Shape, ButtonAlpha, out var isHovered))
                {
                    this.SetSlot(rule, this.SelectedSlot, slot with { Shape = shape });
                }

                if (isHovered)
                {
                    hoveredName = NameOf(shape);
                }

                left += cell.X + spacing;
            }
        }

        Gw.TooltipFor(hoveredName.Length > 0, hoveredName);
        if (slot.Shape != NameplateMarkShape.None)
        {
            this.DrawSlotColor(rule, slot, new Vector2(left, start.Y), cell.Y);
        }

        ImGui.SetCursorScreenPos(start);
        ImGui.Dummy(new Vector2(editorWidth, cell.Y));
    }

    private void DrawSlotColor(MarkRule rule, MarkSlot slot, Vector2 position, float height)
    {
        ImGui.SetCursorScreenPos(position);
        if (DrawTextCell("PickColor", Language.PickColor, height, out var isPickHovered))
        {
            ImGui.OpenPopup(ColorPopupId);
        }

        var undoLeft = ImGui.GetItemRectMax().X + ImGui.GetStyle().ItemSpacing.X;
        Gw.TooltipFor(isPickHovered, Language.PickMarkColorTooltip);
        var color = MarkedName.ColorOf(slot);
        if (ColorPicker.DrawPopup(ColorPopupId, ref color))
        {
            this.SetSlot(rule, this.SelectedSlot, slot with { ColorId = Sheets.FindClosestTextColor(color).Id });
        }

        if (slot.ColorId != 0)
        {
            bool isUndoHovered;
            ImGui.SetCursorScreenPos(new Vector2(undoLeft, position.Y));
            using (ImRaii.PushFont(UiBuilder.IconFont))
            {
                if (DrawTextCell("NameColor", FontAwesomeIcon.Undo.ToIconString(), height, out isUndoHovered))
                {
                    this.SetSlot(rule, this.SelectedSlot, slot with { ColorId = 0 });
                }
            }

            Gw.TooltipFor(isUndoHovered, Language.UseNameColor);
        }
    }

    #endregion

    #region Layout

    private static float WidestLabel(List<MarkRule> rules)
    {
        using var font = Plugin.Fonts.PlayerList.Push();
        return rules.Select((r, i) => ImGui.CalcTextSize(LabelOf(r, i)).X)
                    .DefaultIfEmpty(0f)
                    .Max();
    }

    private static float BigPreviewWidth()
    {
        return (SlotSize().X * MarkRule.SlotCount) + ImGui.CalcTextSize(Language.PreviewPlayerName).X + (ImGui.GetStyle().ItemSpacing.X * 2f);
    }

    private static Vector2 SlotSize()
    {
        var height = ImGui.GetTextLineHeight();
        return new Vector2(height * SlotWidthShare, height);
    }

    private static unsafe Vector2 GlyphCenter(string text)
    {
        var font = ImGui.GetFont();
        var glyph = font.FindGlyph(text[0]);
        if (text == EmptySlot || glyph == null)
        {
            return ImGui.CalcTextSize(text) / 2f;
        }

        var scale = ImGui.GetFontSize() / font.FontSize;
        return new Vector2(glyph->X0 + glyph->X1, glyph->Y0 + glyph->Y1) * scale / 2f;
    }

    #endregion

    #region Actions

    private void AddRule(List<MarkRule> rules)
    {
        var newRule = new MarkRule();
        newRule.Conditions.Add(new MarkCondition());
        newRule.Slots[MarkRule.SlotsPerSide] = new MarkSlot(NameplateMarkShape.Star, 0);
        rules.Add(newRule);
        this.Expand(newRule);
        this.Save();
    }

    private void Expand(MarkRule rule)
    {
        this.ExpandedRule = rule;
        var firstFilledSlot = Array.FindIndex(rule.Slots, s => s.Shape != NameplateMarkShape.None);
        this.SelectedSlot = firstFilledSlot < 0 ? MarkRule.SlotsPerSide : firstFilledSlot;
    }

    private void SetSlot(MarkRule rule, int index, MarkSlot slot)
    {
        if (rule.Slots.Length != MarkRule.SlotCount)
        {
            var resized = new MarkSlot[MarkRule.SlotCount];
            Array.Copy(rule.Slots, resized, Math.Min(rule.Slots.Length, MarkRule.SlotCount));
            rule.Slots = resized;
        }

        rule.Slots[index] = slot;
        this.Save();
    }

    private static void ReplaceImpossibleConditions(MarkRule rule)
    {
        var categories = CategoriesFor(rule.Type);
        foreach (var condition in rule.Conditions.Where(c => !categories.Contains(c.Category)))
        {
            condition.Category = categories.FirstOrDefault();
            condition.TerritoryId = 0;
            condition.RaidId = null;
        }
    }

    private void Delete(MarkRule rule)
    {
        this.Config.MarkRules.Remove(rule);
        this.Save();
    }

    private void Save()
    {
        ServiceContext.ConfigService.SaveConfig(this.Config);
        this.NotifyConfigChanged();
    }

    #endregion

    #region Loading

    private static List<DutyCategory> CategoriesFor(MarkRuleType type)
    {
        DutyCategory[] onlySeen = [DutyCategory.PvP, DutyCategory.FieldOperation, DutyCategory.HuntTrain, DutyCategory.Fate];
        return DutyCategories.All.Where(c => c != DutyCategory.FieldOperation && c != DutyCategory.PvP && DutySettings.DutiesOf(c).Any())
                                 .Concat(type == MarkRuleType.ClearedWith ? [] : onlySeen)
                                 .ToList();
    }

    #endregion

    #region Helpers

    private static string LabelOf(MarkRule rule, int index)
    {
        return $"{index + 1}. {rule.Name}";
    }

    private static string NameOf(NameplateMarkShape shape)
    {
        return shape == NameplateMarkShape.None ? Language.EmptySlot : LanguageLookup.TextOf(shape.ToString());
    }

    private static bool IsChosen(DutyChoice choice, MarkCondition condition)
    {
        return choice.Duty == null
            ? choice.RaidId == condition.RaidId
            : condition.RaidId == null && choice.Duty.TerritoryId == condition.TerritoryId;
    }

    #endregion
}
