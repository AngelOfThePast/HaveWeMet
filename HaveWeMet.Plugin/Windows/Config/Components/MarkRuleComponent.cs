using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Glasswork;
using Glasswork.Backend;

namespace HaveWeMet;

public class MarkRuleComponent : ConfigViewComponent
{
    #region Fields

    private const string Explanation = "Marks go before and after the names of players you know, on their nameplates. Each of the 10 slots shows the mark of the highest rule that matches the player. Drag the = to change priority, and click a rule to open it.";
    private const string SwitchedOffNote = "Marks are off for nameplates. Turn them on in Integrations.";
    private const string AddRuleTooltip = "Add a new rule at the bottom of the list.";
    private const string OpenTooltip = "Open this rule to edit it.";
    private const string CloseTooltip = "Close this rule.";
    private const string NameTooltip = "What to call this rule. Only you see it.";
    private const string PickColorTooltip = "Choose this mark's color.";
    private const string ShownInTooltip = "Where this rule's marks show. Where it's off, its slots go to the next rule that matches. Marks never show in PvP.";
    private const string ConditionsTooltip = "The duties this rule looks for, and how many times.";
    private const string CategoryTooltip = "The type of duty to count.";
    private const string DutyTooltip = "Pick one duty, or leave it on Any to count every duty of this type.";
    private const string ClearCountTooltip = "How many times you need to have cleared it with the player.";
    private const string SeenCountTooltip = "How many times you need to have seen the player in it.";
    private const string AtLeastTooltip = "How many of the conditions the player needs to meet. It can't be more than the rule has.";
    private const string AddConditionTooltip = "Add another duty for this rule to look for.";
    private const string DeleteRuleTooltip = "Delete this rule. It asks first.";
    private const string PreviewName = "Player Name";
    private const string EmptySlot = "_";
    private const string AddRuleLabel = "Add Rule";
    private const string AddConditionLabel = "Add Condition";
    private const string DeleteRuleLabel = "Delete Rule";
    private const string DeleteQuestion = "Delete the mark rule {0}?";
    private const string DragTooltip = "Drag to change priority";
    private const string RemoveConditionTooltip = "Remove this condition";
    private const string NameColorTooltip = "Use the name's color";
    private const string AnyDuty = "Any";
    private const string CountSign = "x";
    private const string NamePlaceholder = "Rule name";
    private const string RuleHelpLabel = "What this rule does";
    private const string ShownInLabel = "Shown In";
    private const string TypeLabel = "Rule Type";
    private const string ResolutionLabel = "Matches When";
    private const string ConditionsHeading = "Conditions";
    private const string PickIconLabel = "Pick Icon";
    private const string PickIconTooltip = "Choose the mark for the slot selected above.";
    private const string PickColorLabel = "Pick Color";
    private const string ColorPopupId = "##MarkSlotColors";
    private const string EmptySlotTooltip = "Empty";
    private const int MaxNameLength = 40;
    private const int MaxDigits = 4;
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
    private const float DropLineThickness = 2f;
    private const float PreviewGap = 24f;
    private const float RowPadding = 4f;
    private static readonly (MarkPlaces Place, string Name, string Help)[] PlaceNames =
    [
        (MarkPlaces.Overworld, "Overworld", "Show in cities and the open world."),
        (MarkPlaces.FieldOps, "Field Ops", "Show in field operations, such as Eureka, Bozja and Occult Crescent."),
        (MarkPlaces.Duties, "Duties", "Show in duties that aren't high end."),
        (MarkPlaces.HighEndDuties, "High End Duties", "Show in high end duties, such as Savage and Ultimate raids."),
    ];
    private static readonly string[] TypeNames = ["Known", "Cleared With", "Seen With"];
    private static readonly string[] ResolutionNames = ["Any", "All", "At Least"];
    private readonly ConfirmPrompt DeletePrompt = new("##DeleteMarkRule");
    private readonly Dictionary<string, string> TypedNumbers = [];
    private readonly List<float> RowTops = [];
    private float ListBottom;
    private readonly ClickableRows RuleRows = new();
    private MarkRule? ExpandedRule;
    private int SelectedSlot;
    private float NameFieldHeight;
    private float BoxHeight;
    private float CheckboxHeight;
    private float ShownInRight;
    private float RemoveButtonWidth;
    private float DeleteButtonWidth;
    private int DraggingIndex = -1;

    #endregion

    #region Methods

    public override void Draw()
    {
        var rules = this.Config.MarkRules;
        using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
        {
            Helper.TextWrapped(Explanation);
        }

        if (!this.Config.ShowNameplateMarks)
        {
            Helper.TextWrapped(SwitchedOffNote);
        }

        ImGuiHelpers.ScaledDummy(2f);
        this.DrawRuleList(rules);
        if (GlassControls.Button(AddRuleLabel))
        {
            var rule = NewRule();
            rules.Add(rule);
            this.Expand(rule);
            this.Save();
        }

        TooltipForLastItem(AddRuleTooltip);

        this.DeletePrompt.Draw();
    }

    private static MarkRule NewRule()
    {
        var rule = new MarkRule();
        rule.Conditions.Add(new MarkCondition());
        rule.Slots[MarkRule.SlotsPerSide] = new MarkSlot(NameplateMarkShape.Star, 0);
        return rule;
    }

    private void DrawRuleList(List<MarkRule> rules)
    {
        this.RowTops.Clear();
        var previewOffset = WidestLabel(rules) + (PreviewGap * ImGuiHelpers.GlobalScale);
        Gw.BeginCard(0f, null);
        for (var index = 0; index < rules.Count; index++)
        {
            using var id = ImRaii.PushId(index);
            if (index > 0)
            {
                DrawDivider();
            }

            this.RowTops.Add(ImGui.GetCursorScreenPos().Y);
            this.DrawRuleHeader(rules[index], index, previewOffset);
            if (rules[index] == this.ExpandedRule &&
                this.DraggingIndex < 0)
            {
                this.DrawEditor(rules[index]);
            }
        }

        this.ListBottom = ImGui.GetCursorScreenPos().Y;
        var cardLeft = ImGui.GetCursorScreenPos().X;
        var cardWidth = ImGui.GetContentRegionAvail().X;
        Gw.EndCard();
        this.HandleDrag(rules, cardLeft, cardWidth);
    }

    private void DrawRuleHeader(MarkRule rule, int index, float preview_offset)
    {
        var rowMin = ImGui.GetCursorScreenPos();
        var rowWidth = ImGui.GetContentRegionAvail().X;
        var padding = RowPadding * ImGuiHelpers.GlobalScale;
        var spacing = ImGui.GetStyle().ItemSpacing.X;
        using var font = Plugin.Fonts.PlayerList.Push();
        var textHeight = ImGui.GetTextLineHeight();
        var textTop = rowMin.Y + padding;
        var rowHeight = textHeight + (padding * 2f);
        var isExpanded = rule == this.ExpandedRule;
        if (isExpanded)
        {
            rowHeight = Math.Max(rowHeight, this.NameFieldHeight);
            textTop = rowMin.Y + ((rowHeight - textHeight) / 2f);
        }

        ImGui.InvisibleButton("##DragRule", new Vector2(rowHeight, rowHeight));
        var gripHovered = ImGui.IsItemHovered();
        if (ImGui.IsItemActive() &&
            ImGui.IsMouseDragging(ImGuiMouseButton.Left))
        {
            this.DraggingIndex = index;
        }

        Gw.TooltipFor(gripHovered, DragTooltip);
        DrawIconCentered(FontAwesomeIcon.GripLines, rowMin, rowHeight);

        var chevron = FontAwesomeIcon.ChevronRight;
        var chevronTooltip = OpenTooltip;
        if (isExpanded)
        {
            chevron = FontAwesomeIcon.ChevronDown;
            chevronTooltip = CloseTooltip;
        }

        var chevronMin = rowMin + new Vector2(rowHeight, 0f);
        Gw.TooltipFor(IsHovering(chevronMin, chevronMin + new Vector2(rowHeight, rowHeight)), chevronTooltip);
        DrawIconCentered(chevron, rowMin + new Vector2(rowHeight, 0f), rowHeight);
        var labelLeft = rowMin.X + (rowHeight * 2f) + spacing;
        ImGui.SetCursorScreenPos(new Vector2(labelLeft, textTop));
        var nameHovered = false;
        if (isExpanded)
        {
            ImGui.TextUnformatted($"{index + 1}.");
            ImGui.SameLine();
            ImGui.SetCursorScreenPos(new Vector2(ImGui.GetCursorScreenPos().X, rowMin.Y + ((rowHeight - this.NameFieldHeight) / 2f)));
            nameHovered = this.DrawNameField(rule);
        }
        else
        {
            ImGui.TextUnformatted(LabelOf(rule, index));
            ImGui.SetCursorScreenPos(new Vector2(labelLeft + preview_offset, textTop));
            DrawPreview(rule);
        }

        ImGui.SetCursorScreenPos(rowMin);
        ImGui.Dummy(new Vector2(rowWidth, rowHeight));

        if (!this.RuleRows.Draw(index, rowMin, rowWidth, gripHovered ||
                                                         nameHovered ||
                                                         this.DraggingIndex >= 0))
        {
            return;
        }

        if (isExpanded)
        {
            this.ExpandedRule = null;
            return;
        }

        this.Expand(rule);
    }

    private void Expand(MarkRule rule)
    {
        this.ExpandedRule = rule;
        this.SelectedSlot = Array.FindIndex(rule.Slots, s => s.Shape != NameplateMarkShape.None);
        if (this.SelectedSlot < 0)
        {
            this.SelectedSlot = MarkRule.SlotsPerSide;
        }
    }

    private bool DrawNameField(MarkRule rule)
    {
        using var id = ImRaii.PushId("Name");
        var name = rule.Name;
        ImGui.SetNextItemWidth(NameWidth * ImGuiHelpers.GlobalScale);
        if (GlassControls.TextField(ref name, NamePlaceholder, MaxNameLength))
        {
            rule.Name = name;
            this.Save();
        }

        var min = ImGui.GetItemRectMin();
        var max = ImGui.GetItemRectMax();
        this.NameFieldHeight = max.Y - min.Y;
        TooltipForLastItem(NameTooltip);
        return ImGui.IsMouseHoveringRect(min, max);
    }

    private static void DrawDivider()
    {
        var start = ImGui.GetCursorScreenPos();
        var width = ImGui.GetContentRegionAvail().X;
        ImGui.GetWindowDrawList().AddLine(start, start + new Vector2(width, 0f), ImGui.GetColorU32(ImGuiCol.Separator), ImGuiHelpers.GlobalScale);
        ImGui.Dummy(new Vector2(width, ImGuiHelpers.GlobalScale));
    }

    private static void DrawIconCentered(FontAwesomeIcon icon, Vector2 box_min, float box_size)
    {
        using var font = ImRaii.PushFont(UiBuilder.IconFont);
        var text = icon.ToIconString();
        var position = box_min + ((new Vector2(box_size, box_size) - ImGui.CalcTextSize(text)) / 2f);
        ImGui.GetWindowDrawList().AddText(position, ImGui.GetColorU32(ImGuiCol.Text), text);
    }

    private static string LabelOf(MarkRule rule, int index)
    {
        return $"{index + 1}. {rule.Name}";
    }

    private static float WidestLabel(List<MarkRule> rules)
    {
        using var font = Plugin.Fonts.PlayerList.Push();
        return rules.Select((r, i) => ImGui.CalcTextSize(LabelOf(r, i)).X)
                    .DefaultIfEmpty(0f)
                    .Max();
    }

    private static void DrawPreview(MarkRule rule)
    {
        for (var index = 0; index < MarkRule.SlotCount; index++)
        {
            if (index == MarkRule.SlotsPerSide)
            {
                ImGui.TextUnformatted(PreviewName);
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
            return;
        }

        ImGui.TextColored(MarkedName.ColorOf(slot), PlayerNameplateService.GlyphOf(slot.Shape));
    }

    private void HandleDrag(List<MarkRule> rules, float card_left, float card_width)
    {
        if (this.DraggingIndex < 0)
        {
            return;
        }

        var slot = this.DropSlot(ImGui.GetMousePos().Y);
        if (ImGui.IsMouseDown(ImGuiMouseButton.Left))
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeNs);
            var y = this.ListBottom;
            if (slot < this.RowTops.Count)
            {
                y = this.RowTops[slot];
            }

            ImGui.GetForegroundDrawList().AddLine(new Vector2(card_left, y), new Vector2(card_left + card_width, y), Plugin.Glass.Look.Accent.ToAbgr(), DropLineThickness * ImGuiHelpers.GlobalScale);
            return;
        }

        var fromIndex = this.DraggingIndex;
        this.DraggingIndex = -1;
        var toIndex = slot;
        if (slot > fromIndex)
        {
            toIndex = slot - 1;
        }

        if (toIndex == fromIndex ||
            fromIndex >= rules.Count)
        {
            return;
        }

        var moved = rules[fromIndex];
        rules.RemoveAt(fromIndex);
        rules.Insert(toIndex, moved);
        this.Save();
    }

    private int DropSlot(float mouse_y)
    {
        var slot = 0;
        for (var index = 0; index < this.RowTops.Count; index++)
        {
            var rowBottom = this.ListBottom;
            if (index + 1 < this.RowTops.Count)
            {
                rowBottom = this.RowTops[index + 1];
            }

            if (mouse_y > (this.RowTops[index] + rowBottom) / 2f)
            {
                slot = index + 1;
            }
        }

        return slot;
    }

    private void DrawEditor(MarkRule rule)
    {
        using var id = ImRaii.PushId("MarkRuleEditor");
        ImGuiHelpers.ScaledDummy(SectionGap);
        this.DrawBigPreview(rule);
        this.DrawSlotEditor(rule);
        ImGuiHelpers.ScaledDummy(SectionGap);
        DrawDivider();
        ImGuiHelpers.ScaledDummy(SectionGap);
        var rightEdge = ImGui.GetCursorScreenPos().X + ImGui.GetContentRegionAvail().X;
        var settingsTop = ImGui.GetCursorScreenPos().Y;
        this.DrawShownIn(rule);
        this.DrawRuleHelp(rule, rightEdge, settingsTop + (this.CheckboxHeight / 2f));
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
        if (GlassControls.Button(DeleteRuleLabel))
        {
            this.DeletePrompt.AskToConfirm(string.Format(DeleteQuestion, rule.Name), DeleteRuleLabel, () => this.Delete(rule));
        }

        this.DeleteButtonWidth = ImGui.GetItemRectSize().X;
        TooltipForLastItem(DeleteRuleTooltip);
        ImGuiHelpers.ScaledDummy(SectionGap);
    }

    private void DrawRuleHelp(MarkRule rule, float right_edge, float center_y)
    {
        var half = HelpIconSize * ImGuiHelpers.GlobalScale / 2f;
        var center = new Vector2(right_edge - (HelpIconInset * ImGuiHelpers.GlobalScale) - half, center_y);
        var spacing = ImGui.GetStyle().ItemSpacing.X;
        var labelSize = ImGui.CalcTextSize(RuleHelpLabel);
        var labelMin = new Vector2(center.X - half - spacing - labelSize.X, center_y - (labelSize.Y / 2f));
        var hoverMin = center - new Vector2(half, half);
        if (labelMin.X > this.ShownInRight + spacing)
        {
            ImGui.GetWindowDrawList().AddText(labelMin, ImGui.GetColorU32(ImGuiCol.Text), RuleHelpLabel);
            hoverMin.X = labelMin.X;
        }

        var isHovered = IsHovering(hoverMin, center + new Vector2(half, half));
        var size = half * 2f;
        if (isHovered)
        {
            size *= HelpIconGrow;
        }

        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            var icon = FontAwesomeIcon.QuestionCircle.ToIconString();
            var iconSize = ImGui.CalcTextSize(icon) * (size / ImGui.GetFontSize());
            ImGui.GetWindowDrawList().AddText(ImGui.GetFont(), size, center - (iconSize / 2f), Plugin.Glass.Look.Accent.ToAbgr(), icon);
        }

        Gw.TooltipFor(isHovered, MarkRuleDescription.Of(rule));
    }

    private void DrawShownIn(MarkRule rule)
    {
        DrawInlineLabel(ShownInLabel, this.CheckboxHeight, ShownInTooltip);
        foreach (var (place, name, help) in PlaceNames)
        {
            var isShown = (rule.ShownIn & place) != MarkPlaces.None;
            if (GlassControls.Checkbox(ref isShown, name))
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

    private static void TooltipForLastItem(string text)
    {
        Gw.TooltipFor(IsHovering(ImGui.GetItemRectMin(), ImGui.GetItemRectMax()), text);
    }

    private static bool IsHovering(Vector2 min, Vector2 max)
    {
        return ImGui.IsWindowHovered() &&
               ImGui.IsMouseHoveringRect(min, max);
    }

    private static string TypeTooltip(MarkRuleType type)
    {
        switch (type)
        {
            case MarkRuleType.ClearedWith:
            {
                return "Matches players you have cleared the duties below with.";
            }
            case MarkRuleType.SeenWith:
            {
                return "Matches players you have been in the duties below with, cleared or not.";
            }
            default:
            {
                return "Matches everyone on your player list.";
            }
        }
    }

    private static string ResolutionTooltip(MarkResolution resolution)
    {
        switch (resolution)
        {
            case MarkResolution.All:
            {
                return "The player has to meet every condition.";
            }
            case MarkResolution.AtLeast:
            {
                return "The player has to meet at least this many of the conditions.";
            }
            default:
            {
                return "Meeting one condition is enough.";
            }
        }
    }

    private void DrawType(MarkRule rule)
    {
        DrawInlineLabel(TypeLabel, this.BoxHeight, TypeTooltip(rule.Type));
        using var id = ImRaii.PushId("Type");
        var type = (int)rule.Type;
        ImGui.SetNextItemWidth(ComboWidth * ImGuiHelpers.GlobalScale);
        if (GlassControls.ComboBox(ref type, TypeNames))
        {
            rule.Type = (MarkRuleType)type;
            this.Save();
        }

        this.BoxHeight = ImGui.GetItemRectSize().Y;
        TooltipForLastItem(TypeTooltip(rule.Type));
    }

    private static void DrawInlineLabel(string text, float height, string help)
    {
        var start = ImGui.GetCursorScreenPos();
        var size = ImGui.CalcTextSize(text);
        ImGui.GetWindowDrawList().AddText(new Vector2(start.X, start.Y + ((height - size.Y) / 2f)), ImGui.GetColorU32(ImGuiCol.Text), text);
        Gw.TooltipFor(IsHovering(start, start + new Vector2(size.X, height)), help);
        ImGui.SetCursorScreenPos(new Vector2(start.X + size.X + ImGui.GetStyle().ItemSpacing.X, start.Y));
    }

    private void DrawConditions(MarkRule rule)
    {
        PanelText.Heading(ConditionsHeading);
        TooltipForLastItem(ConditionsTooltip);
        var countTooltip = SeenCountTooltip;
        if (rule.Type == MarkRuleType.ClearedWith)
        {
            countTooltip = ClearCountTooltip;
        }

        var categories = CategoriesFor(rule.Type);
        for (var index = 0; index < rule.Conditions.Count; index++)
        {
            using var id = ImRaii.PushId($"Condition{index}");
            if (this.DrawCondition(rule.Conditions[index], index, categories, countTooltip))
            {
                this.Save();
            }

            ImGui.SameLine();
            if (GlassControls.IconButton(FontAwesomeIcon.Times, ButtonStyle.Plain, ButtonSize.Small, RemoveConditionTooltip))
            {
                rule.Conditions.RemoveAt(index);
                this.Save();
                break;
            }

            this.RemoveButtonWidth = ImGui.GetItemRectSize().X;
        }

        if (GlassControls.Button(AddConditionLabel))
        {
            var condition = new MarkCondition
            {
                Category = categories.FirstOrDefault(),
            };
            rule.Conditions.Add(condition);
            this.Save();
        }

        TooltipForLastItem(AddConditionTooltip);
    }

    private bool DrawCondition(MarkCondition condition, int index, IReadOnlyList<DutyCategory> categories, string count_tooltip)
    {
        var changed = false;
        using var categoryId = ImRaii.PushId("Category");
        var spacing = ImGui.GetStyle().ItemSpacing.X;
        var hasDuties = DutyCategories.HasSpecificDuties(condition.Category);
        var boxesWidth = MathF.Floor(ImGui.GetContentRegionAvail().X - (NumberWidth * ImGuiHelpers.GlobalScale) - ImGui.CalcTextSize(CountSign).X - this.RemoveButtonWidth - (spacing * 3f));
        var categoryWidth = boxesWidth;
        if (hasDuties)
        {
            categoryWidth = MathF.Floor((boxesWidth - spacing) * CategoryWidthShare);
        }

        var categoryIndex = Math.Max(0, categories.ToList().IndexOf(condition.Category));
        ImGui.SetNextItemWidth(categoryWidth);
        if (GlassControls.ComboBox(ref categoryIndex, categories.Select(DutyCategories.Name).ToArray()))
        {
            condition.Category = categories[categoryIndex];
            condition.TerritoryId = 0;
            condition.RaidId = null;
            changed = true;
        }

        TooltipForLastItem(CategoryTooltip);

        if (hasDuties)
        {
            var duties = DutySettings.ChoicesOf(condition.Category);
            var dutyIndex = duties.FindIndex(d => IsChosen(d, condition)) + 1;
            var dutyNames = duties.Select(d => d.Name)
                                  .Prepend(AnyDuty)
                                  .ToArray();
            ImGui.SameLine();
            ImGui.SetNextItemWidth(boxesWidth - spacing - categoryWidth);
            using (ImRaii.PushId("Duty"))
            {
                if (GlassControls.ComboBox(ref dutyIndex, dutyNames))
                {
                    condition.TerritoryId = 0;
                    condition.RaidId = null;
                    if (dutyIndex > 0)
                    {
                        condition.TerritoryId = duties[dutyIndex - 1].Duty?.TerritoryId ?? 0;
                        condition.RaidId = duties[dutyIndex - 1].RaidId;
                    }

                    changed = true;
                }

                TooltipForLastItem(DutyTooltip);
            }
        }

        ImGui.SameLine();
        DrawInlineLabel(CountSign, this.BoxHeight, count_tooltip);
        var count = condition.Count;
        if (this.DrawNumber($"Count{index}", ref count))
        {
            condition.Count = count;
            changed = true;
        }

        TooltipForLastItem(count_tooltip);

        return changed;
    }

    private void DrawResolution(MarkRule rule)
    {
        DrawInlineLabel(ResolutionLabel, this.BoxHeight, ResolutionTooltip(rule.Resolution));
        using var id = ImRaii.PushId("Resolution");
        var resolution = (int)rule.Resolution;
        ImGui.SetNextItemWidth(ComboWidth * ImGuiHelpers.GlobalScale);
        if (GlassControls.ComboBox(ref resolution, ResolutionNames))
        {
            rule.Resolution = (MarkResolution)resolution;
            this.Save();
        }

        TooltipForLastItem(ResolutionTooltip(rule.Resolution));

        if (rule.Resolution != MarkResolution.AtLeast)
        {
            return;
        }

        ImGui.SameLine();
        rule.AtLeast = Math.Clamp(rule.AtLeast, 1, rule.Conditions.Count);
        var atLeast = rule.AtLeast;
        if (this.DrawNumber("AtLeast", ref atLeast, rule.Conditions.Count))
        {
            rule.AtLeast = atLeast;
            this.Save();
        }

        TooltipForLastItem(AtLeastTooltip);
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

        var hoveredSlot = -1;
        using (bigFont.Push())
        {
            hoveredSlot = this.DrawBigSlots(rule);
        }

        if (hoveredSlot >= 0)
        {
            Gw.TooltipFor(true, SlotTooltip(rule, hoveredSlot));
        }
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
                ImGui.TextUnformatted(PreviewName);
                left += ImGui.CalcTextSize(PreviewName).X + (spacing * 2f);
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

    private static string SlotTooltip(MarkRule rule, int index)
    {
        var position = $"Slot {index - MarkRule.SlotsPerSide + 1} after the name";
        if (index < MarkRule.SlotsPerSide)
        {
            position = $"Slot {index + 1} before the name";
        }

        return $"{position}: {NameOf(rule.Slots.ElementAtOrDefault(index).Shape)}. Click to edit.";
    }

    private static float BigPreviewWidth()
    {
        return (SlotSize().X * MarkRule.SlotCount) + ImGui.CalcTextSize(PreviewName).X + (ImGui.GetStyle().ItemSpacing.X * 2f);
    }

    private static Vector2 SlotSize()
    {
        var height = ImGui.GetTextLineHeight();
        return new Vector2(height * SlotWidthShare, height);
    }

    private static bool DrawSlotCell(string id, MarkSlot slot, bool is_selected, float resting_alpha, out bool is_hovered)
    {
        var glyph = PlayerNameplateService.GlyphOf(slot.Shape);
        var color = ImGui.GetColorU32(MarkedName.ColorOf(slot));
        if (slot.Shape == NameplateMarkShape.None)
        {
            glyph = EmptySlot;
            color = ImGui.GetColorU32(ImGuiCol.TextDisabled);
        }

        var offset = GlyphCenter(glyph);
        return DrawCell(id, SlotSize(), glyph, offset, color, is_selected, resting_alpha, out is_hovered);
    }

    private static bool DrawTextCell(string id, string text, float height, out bool is_hovered)
    {
        var textSize = ImGui.CalcTextSize(text);
        var size = new Vector2(textSize.X + (ButtonTextPadding * ImGuiHelpers.GlobalScale), height);
        return DrawCell(id, size, text, textSize / 2f, ImGui.GetColorU32(ImGuiCol.Text), false, ButtonAlpha, out is_hovered);
    }

    private static bool DrawCell(string id, Vector2 size, string text, Vector2 text_center, uint color, bool is_selected, float resting_alpha, out bool is_hovered)
    {
        using var pushedId = ImRaii.PushId(id);
        using var grow = HoverGrow.Begin(CellGrowId, size.X);
        var min = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton("##Cell", size);
        is_hovered = ImGui.IsItemHovered();
        var alpha = resting_alpha;
        if (is_hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            alpha = HoveredAlpha;
        }

        if (is_selected)
        {
            alpha = SelectedAlpha;
        }

        var drawList = ImGui.GetWindowDrawList();
        drawList.AddRectFilled(min, min + size, Plugin.Glass.Look.Accent.WithAlpha(alpha).ToAbgr(), SlotRounding * ImGuiHelpers.GlobalScale);
        drawList.AddText(min + (size / 2f) - text_center, color, text);
        return clicked;
    }

    private static unsafe Vector2 GlyphCenter(string text)
    {
        var font = ImGui.GetFont();
        var glyph = font.FindGlyph(text[0]);
        if (text == EmptySlot ||
            glyph == null)
        {
            return ImGui.CalcTextSize(text) / 2f;
        }

        var scale = ImGui.GetFontSize() / font.FontSize;
        return new Vector2(glyph->X0 + glyph->X1, glyph->Y0 + glyph->Y1) * scale / 2f;
    }

    private void DrawSlotEditor(MarkRule rule)
    {
        using var id = ImRaii.PushId("SlotEditor");
        var slot = rule.Slots.ElementAtOrDefault(this.SelectedSlot);
        var shapes = Enum.GetValues<NameplateMarkShape>();
        var start = ImGui.GetCursorScreenPos();
        var width = ImGui.GetContentRegionAvail().X;
        var spacing = ImGui.GetStyle().ItemSpacing.X;
        var hoveredName = string.Empty;
        var labelWidth = ImGui.CalcTextSize(PickIconLabel).X + spacing;
        Vector2 cell;
        using (Plugin.Fonts.Heading.Push())
        {
            cell = SlotSize();
        }

        var left = start.X + Math.Max(0f, (width - labelWidth - ((cell.X + spacing) * (shapes.Length + 3))) / 2f);
        ImGui.SetCursorScreenPos(new Vector2(left, start.Y));
        DrawInlineLabel(PickIconLabel, cell.Y, PickIconTooltip);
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
        ImGui.Dummy(new Vector2(width, cell.Y));
    }

    private void DrawSlotColor(MarkRule rule, MarkSlot slot, Vector2 position, float height)
    {
        ImGui.SetCursorScreenPos(position);
        if (DrawTextCell("PickColor", PickColorLabel, height, out var pickHovered))
        {
            ImGui.OpenPopup(ColorPopupId);
        }

        var nextLeft = ImGui.GetItemRectMax().X + ImGui.GetStyle().ItemSpacing.X;
        Gw.TooltipFor(pickHovered, PickColorTooltip);
        var color = MarkedName.ColorOf(slot);
        if (Helper.UiColorPalettePopup(ColorPopupId, ref color))
        {
            this.SetSlot(rule, this.SelectedSlot, slot with { ColorId = Sheets.FindClosestUiColor(color).Id });
        }

        if (slot.ColorId == 0)
        {
            return;
        }

        ImGui.SetCursorScreenPos(new Vector2(nextLeft, position.Y));
        bool undoClicked;
        bool undoHovered;
        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            undoClicked = DrawTextCell("NameColor", FontAwesomeIcon.Undo.ToIconString(), height, out undoHovered);
        }

        Gw.TooltipFor(undoHovered, NameColorTooltip);
        if (undoClicked)
        {
            this.SetSlot(rule, this.SelectedSlot, slot with { ColorId = 0 });
        }
    }

    private static string NameOf(NameplateMarkShape shape)
    {
        if (shape == NameplateMarkShape.None)
        {
            return EmptySlotTooltip;
        }

        return shape.ToString();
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

    private bool DrawNumber(string id, ref int number, int highest = int.MaxValue)
    {
        using var pushedId = ImRaii.PushId($"{id}_MarkNumber");
        var saved = number.ToString(CultureInfo.InvariantCulture);
        var text = saved;
        if (ImGui.IsAnyItemActive())
        {
            text = this.TypedNumbers.GetValueOrDefault(id, saved);
        }

        ImGui.SetNextItemWidth(NumberWidth * ImGuiHelpers.GlobalScale);
        var changed = GlassControls.TextField(ref text, string.Empty, MaxDigits);
        text = new string(text.Where(char.IsAsciiDigit)
                              .ToArray());
        this.TypedNumbers[id] = text;
        if (!changed ||
            !int.TryParse(text, CultureInfo.InvariantCulture, out var typed))
        {
            return false;
        }

        typed = Math.Clamp(typed, 1, highest);
        if (typed == number)
        {
            return false;
        }

        number = typed;
        return true;
    }

    private static bool IsChosen(DutyChoice choice, MarkCondition condition)
    {
        if (choice.Duty == null)
        {
            return choice.RaidId == condition.RaidId;
        }

        return condition.RaidId == null &&
               choice.Duty.TerritoryId == condition.TerritoryId;
    }

    private static IReadOnlyList<DutyCategory> CategoriesFor(MarkRuleType type)
    {
        var duties = DutyCategories.All
            .Where(c => c != DutyCategory.FieldOperation &&
                        c != DutyCategory.PvP &&
                        DutySettings.DutiesOf(c).Any());
        if (type == MarkRuleType.ClearedWith)
        {
            return duties.ToList();
        }

        return duties.Concat([DutyCategory.PvP, DutyCategory.FieldOperation, DutyCategory.HuntTrain, DutyCategory.Fate])
                     .ToList();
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
}
