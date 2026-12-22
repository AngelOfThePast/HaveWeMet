using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Glasswork;
using Glasswork.Backend;

namespace HaveWeMet;

public class TagEditPanel
{
    #region Fields

    private readonly Action OnTagChanged;
    private const int MaxNameLength = 20;
    private const int MaxDefaultNameLength = 80;
    private const int MaxDescriptionLength = 200;
    private const float FieldWidth = 260f;
    private const float LabelGap = 16f;
    private const float RowInset = 16f;
    private const float HalfGap = 24f;
    private const float DividerOverhang = 6f;
    private const float HeaderSpacing = 4f;
    private const string NoSelectionText = "Select a tag to edit it.";
    private const string NameLabel = "Name";
    private const string NameHelp = "The text shown on the tag.";
    private const string DescriptionLabel = "Description";
    private const string DescriptionHelp = "What the tag means. It shows when you hover the tag.";
    private const string DescriptionPlaceholder = "What does this tag mean?";
    private const string ColorLabel = "Color";
    private const string ColorHelp = "The tag's background color.";
    private const string HiddenLabel = "Hide Everywhere";
    private const string HiddenHelp = "Hidden tags stay on players but are not shown, unless a player is set to show it.";
    private const string ColorPopupId = "##TagEditColorPalette";
    private const string IconLabel = "Icon";
    private const string IconHelp = "A game icon or symbol shown before the tag.";
    private const string CustomCaption = "A tag you made. Add it to players from their Tags tab.";
    private const string JobCaption = "A default tag. It is added when you see a player on this job.";
    private const string DutyCaption = "A default tag. It is added when you are in this duty with a player.";
    private const string AreaCaption = "A default tag. It is shown on your visits to this area, not added to players.";
    private const string FieldOpEventCaption = "A default tag. It is shown on field op events you were in, not added to players.";
    private const string PhantomJobCaption = "A default tag. It is added when you see a player on this phantom job in Occult Crescent, and shows paired with their job.";
    private const string MarkerCaption ="A default tag. It is shown on a player's encounter when this happens, not added to the player.";
    private const string PlayerCountFormat = "{0} players";
    private const string OnePlayerText = "1 player";
    private const string SaveLabel = "Save";
    private const string SaveTooltip = "Save the changes to this tag.";
    private const string DeleteLabel = "Delete";
    private const string DeleteTooltip = "Delete this tag and remove it from every player.";
    private const string ResetLabel = "Reset to Default";
    private const string ResetTooltip = "Put the name, description, color and visibility back to the defaults.";
    private const string DeleteTagQuestion = "Delete the tag {0}? It will be removed from {1}.";
    private const string CancelLabel = "Cancel";
    private const float FooterButtonGap = 8f;
    private readonly ConfirmPrompt Prompt = new("##TagEditPrompt");
    private readonly TagIconPicker IconPicker = new("##TagEditIconPicker");
    private Tag? WorkingTag;
    private bool HasUnsavedChanges;

    #endregion

    #region Properties

    public int SelectedTagId { get; private set; }

    #endregion

    #region Constructors

    public TagEditPanel(Action on_tag_changed)
    {
        this.OnTagChanged = on_tag_changed;
    }

    #endregion

    #region Methods

    public void Select(int tag_id)
    {
        this.SelectedTagId = tag_id;
        this.WorkingTag = null;
        this.HasUnsavedChanges = false;
    }

    public static string PlayerCountText(int count)
    {
        return count == 1 ? OnePlayerText : string.Format(PlayerCountFormat, count);
    }

    public void Draw()
    {
        this.Prompt.Draw();
        var source = ServiceContext.TagService.GetTagById(this.SelectedTagId);
        if (source == null)
        {
            ImGui.TextDisabled(NoSelectionText);
            return;
        }

        if (this.WorkingTag == null || !this.HasUnsavedChanges)
        {
            this.WorkingTag = source.Clone();
        }

        using (var content = ImRaii.Child("###TagEditContent", new Vector2(-1, -Helper.FooterHeight * ImGuiHelpers.GlobalScale), false, ImGuiWindowFlags.NoBackground))
        {
            if (content.Success)
            {
                var editedTag = this.WorkingTag;
                TagPill.Draw("##TagEditPreview", editedTag);
                ImGui.SameLine();
                ImGui.TextDisabled(PlayerCountText(ServiceContext.PlayerCacheService.GetTagPlayersCount(editedTag.Id)));
                ImGuiHelpers.ScaledDummy(HeaderSpacing);
                using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
                {
                    Helper.TextWrapped(Caption(editedTag.Type));
                }

                this.DrawFields(this.WorkingTag);
            }
        }

        if (Helper.FooterButton(SaveLabel, SaveTooltip, this.HasUnsavedChanges))
        {
            if (this.WorkingTag != null)
            {
                ServiceContext.TagService.UpdateTag(this.WorkingTag.Clone());
                this.HasUnsavedChanges = false;
                this.OnTagChanged();
            }
        }

        ImGui.SameLine();
        var saveInset = Helper.FooterButtonWidth(SaveLabel) + (FooterButtonGap * ImGuiHelpers.GlobalScale);
        if (source.IsDefault)
        {
            if (Helper.FooterButton(ResetLabel, ResetTooltip, true, saveInset))
            {
                ServiceContext.TagService.ResetDefaultTag(source);
                this.Select(source.Id);
                this.OnTagChanged();
            }

            return;
        }

        if (Helper.FooterButton(DeleteLabel, DeleteTooltip, true, saveInset))
        {
            var playerCount = ServiceContext.PlayerCacheService.GetTagPlayersCount(source.Id);
            if (playerCount == 0)
            {
                this.Delete(source);
                return;
            }

            this.Prompt.Ask(
                string.Format(DeleteTagQuestion, source.Name, PlayerCountText(playerCount)),
                new PromptChoice(DeleteLabel, () => this.Delete(source)),
                new PromptChoice(CancelLabel, () => { }));
        }
    }

    private static string Caption(TagType type)
    {
        return type switch
        {
            TagType.Job => JobCaption,
            TagType.PhantomJob => PhantomJobCaption,
            TagType.Duty => DutyCaption,
            TagType.Area => AreaCaption,
            TagType.Marker => MarkerCaption,
            TagType.CriticalEngagement or TagType.NotoriousMonster => FieldOpEventCaption,
            _ => CustomCaption,
        };
    }

    private void DrawFields(Tag edited_tag)
    {
        Gw.BeginCard(0f, null);
        var typedName = edited_tag.Name;
        if (DrawTextRow(NameLabel, NameHelp, ref typedName, string.Empty, edited_tag.IsDefault ? MaxDefaultNameLength : MaxNameLength) &&
            !string.IsNullOrWhiteSpace(typedName))
        {
            this.Change(() => edited_tag.Name = typedName.Trim());
        }

        var description = edited_tag.Description;
        if (DrawTextRow(DescriptionLabel, DescriptionHelp, ref description, DescriptionPlaceholder, MaxDescriptionLength))
        {
            this.Change(() => edited_tag.Description = description);
        }

        var rowLeft = ImGui.GetCursorScreenPos().X;
        var halfWidth = (ImGui.GetContentRegionAvail().X - (HalfGap * ImGuiHelpers.GlobalScale)) / 2f;

        Gw.BeginRow(string.Empty, default, "##TagEditColorIcon");
        ImGui.BeginGroup();
        var groupStart = new Vector2(rowLeft, ImGui.GetCursorScreenPos().Y);
        DrawHalfLabel(ColorLabel, ColorHelp, groupStart, halfWidth);
        var colorClicked = ImGui.ColorButton("##TagEditColorSwatch", Sheets.GetUiColorAsVector4(edited_tag.Color), ImGuiColorEditFlags.NoTooltip);

        var secondHalfStart = groupStart + new Vector2(halfWidth + (HalfGap * ImGuiHelpers.GlobalScale), 0f);

        var x = groupStart.X + halfWidth + (HalfGap * ImGuiHelpers.GlobalScale / 2f);
        var top = groupStart.Y - (DividerOverhang * ImGuiHelpers.GlobalScale);
        var bottom = groupStart.Y + ImGui.GetFrameHeight() + (DividerOverhang * ImGuiHelpers.GlobalScale);
        ImGui.GetWindowDrawList().AddLine(new Vector2(x, top), new Vector2(x, bottom), ImGui.GetColorU32(ImGuiCol.Separator));

        DrawHalfLabel(IconLabel, IconHelp, secondHalfStart, halfWidth);
        var iconClicked = TagIconPicker.DrawButton("##TagEditIconButton", TagPill.Icon(edited_tag));
        ImGui.EndGroup();
        Gw.EndRow();

        if (colorClicked)
        {
            ImGui.OpenPopup(ColorPopupId);
        }

        if (iconClicked)
        {
            this.IconPicker.Open();
        }

        var color = Sheets.GetUiColorAsVector4(edited_tag.Color);
        if (Helper.UiColorPalettePopup(ColorPopupId, ref color))
        {
            this.Change(() => edited_tag.Color = Sheets.FindClosestTextColor(color).Id);
        }

        var choice = this.IconPicker.Draw();
        if (choice.HasValue)
        {
            this.Change(() => (edited_tag.IconType, edited_tag.IconId) = (choice.Value.Type, choice.Value.Id));
        }

        var isHidden = edited_tag.IsHidden;
        if (Helper.Checkbox(HiddenLabel, "TagEdit", ref isHidden, true, HiddenHelp))
        {
            this.Change(() => edited_tag.IsHidden = isHidden);
        }

        Gw.EndCard();
    }

    private static bool DrawTextRow(string label, string help, ref string typed_text, string placeholder, int max_length)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var widestLabel = Math.Max(ImGui.CalcTextSize(NameLabel).X, ImGui.CalcTextSize(DescriptionLabel).X);
        var spaceAfterLabel = ImGui.GetContentRegionAvail().X - widestLabel - ((LabelGap + RowInset * 2f) * scale);
        var fieldWidth = Math.Min(FieldWidth * scale, spaceAfterLabel);

        using var rowScope = Helper.BeginSettingRow(label, $"##TagEdit{label}", help);
        ImGui.SetNextItemWidth(fieldWidth);
        return GlassControls.TextField(ref typed_text, placeholder, max_length);
    }

    private static void DrawHalfLabel(string label, string help, Vector2 half_start, float half_width)
    {
        var frameHeight = ImGui.GetFrameHeight();
        ImGui.SetCursorScreenPos(new Vector2(half_start.X, half_start.Y + ((frameHeight - ImGui.GetTextLineHeight()) / 2f)));
        Gw.Text(label, TextRole.Body, null);

        var halfMax = half_start + new Vector2(half_width, frameHeight);
        Gw.TooltipFor(ImGui.IsWindowHovered() &&
                      ImGui.IsMouseHoveringRect(half_start, halfMax), help);
        ImGui.SetCursorScreenPos(new Vector2(halfMax.X - frameHeight, half_start.Y));
    }

    private void Change(Action apply)
    {
        apply();
        this.HasUnsavedChanges = true;
    }

    private void Delete(Tag tag_to_delete)
    {
        ServiceContext.TagService.DeleteTag(tag_to_delete);
        this.Select(0);
        this.OnTagChanged();
    }

    #endregion
}
