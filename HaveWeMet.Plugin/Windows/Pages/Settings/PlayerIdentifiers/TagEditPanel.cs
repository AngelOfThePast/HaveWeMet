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

    private const int MaxNameLength = 20;
    private const int MaxDefaultNameLength = 80;
    private const int MaxDescriptionLength = 200;
    private const float FieldWidth = 260f;
    private const float LabelGap = 16f;
    private const float RowInset = 16f;
    private const float HalfGap = 24f;
    private const float DividerOverhang = 6f;
    private const float HeaderSpacing = 4f;
    private const string ColorPopupId = "##TagEditColorPalette";
    private const float FooterButtonGap = 8f;

    #endregion

    #region Properties

    private Action OnTagChanged { get; }
    private ConfirmPrompt Prompt { get; } = new("##TagEditPrompt");
    private TagIconPicker IconPicker { get; } = new("##TagEditIconPicker");
    private Tag? WorkingTag { get; set; }
    private bool HasUnsavedChanges { get; set; }

    public int SelectedTagId { get; private set; }

    #endregion

    #region Constructors

    public TagEditPanel(Action on_tag_changed)
    {
        this.OnTagChanged = on_tag_changed;
    }

    #endregion

    #region Drawing

    public void Draw()
    {
        this.Prompt.Draw();
        var savedTag = ServiceContext.TagService.GetTagById(this.SelectedTagId);
        if (savedTag == null)
        {
            ImGui.TextDisabled(Language.SelectTagToEdit);
            return;
        }

        if (this.WorkingTag == null || !this.HasUnsavedChanges)
        {
            this.WorkingTag = savedTag.Clone();
        }

        using (var content = ImRaii.Child("###TagEditContent", new Vector2(-1, -FooterButton.FooterHeight * ImGuiHelpers.GlobalScale), false, ImGuiWindowFlags.NoBackground))
        {
            if (content.Success)
            {
                TagPill.Draw("##TagEditPreview", this.WorkingTag);
                ImGui.SameLine();
                ImGui.TextDisabled(PlayerCountText(ServiceContext.PlayerCacheService.GetTagPlayersCount(this.WorkingTag.Id)));
                ImGuiHelpers.ScaledDummy(HeaderSpacing);
                using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
                {
                    PanelText.Wrapped(Caption(this.WorkingTag.Type));
                }

                this.DrawFields(this.WorkingTag);
            }
        }

        this.DrawFooter(savedTag, this.WorkingTag);
    }

    private void DrawFields(Tag edited_tag)
    {
        Gw.BeginCard(0f, null);
        var typedName = edited_tag.Name;
        if (DrawTextRow(Language.Name, Language.TagNameHelp, ref typedName, string.Empty, edited_tag.IsDefault ? MaxDefaultNameLength : MaxNameLength) && !string.IsNullOrWhiteSpace(typedName))
        {
            edited_tag.Name = typedName.Trim();
            this.HasUnsavedChanges = true;
        }

        var description = edited_tag.Description;
        if (DrawTextRow(Language.Description, Language.TagDescriptionHelp, ref description, Language.TagDescriptionHint, MaxDescriptionLength))
        {
            edited_tag.Description = description;
            this.HasUnsavedChanges = true;
        }

        var rowLeft = ImGui.GetCursorScreenPos().X;
        var halfWidth = (ImGui.GetContentRegionAvail().X - (HalfGap * ImGuiHelpers.GlobalScale)) / 2f;

        Gw.BeginRow(string.Empty, default, "##TagEditColorIcon");
        ImGui.BeginGroup();
        var groupStart = new Vector2(rowLeft, ImGui.GetCursorScreenPos().Y);
        DrawHalfLabel(Language.Color, Language.TagColorHelp, groupStart, halfWidth);
        var isColorClicked = ImGui.ColorButton("##TagEditColorSwatch", Sheets.GetUiColorAsVector4(edited_tag.Color), ImGuiColorEditFlags.NoTooltip);

        var secondHalfStart = groupStart + new Vector2(halfWidth + (HalfGap * ImGuiHelpers.GlobalScale), 0f);
        var x = groupStart.X + halfWidth + (HalfGap * ImGuiHelpers.GlobalScale / 2f);
        var top = groupStart.Y - (DividerOverhang * ImGuiHelpers.GlobalScale);
        var bottom = groupStart.Y + ImGui.GetFrameHeight() + (DividerOverhang * ImGuiHelpers.GlobalScale);
        ImGui.GetWindowDrawList().AddLine(new Vector2(x, top), new Vector2(x, bottom), ImGui.GetColorU32(ImGuiCol.Separator));

        DrawHalfLabel(Language.Icon, Language.TagIconHelp, secondHalfStart, halfWidth);
        var isIconClicked = TagIconPicker.DrawButton("##TagEditIconButton", TagPill.Icon(edited_tag));
        ImGui.EndGroup();
        Gw.EndRow();

        if (isColorClicked)
        {
            ImGui.OpenPopup(ColorPopupId);
        }

        if (isIconClicked)
        {
            this.IconPicker.Open();
        }

        var color = Sheets.GetUiColorAsVector4(edited_tag.Color);
        if (ColorPicker.DrawPopup(ColorPopupId, ref color))
        {
            edited_tag.Color = Sheets.FindClosestTextColor(color).Id;
            this.HasUnsavedChanges = true;
        }

        var choice = this.IconPicker.Draw();
        if (choice != null)
        {
            (edited_tag.IconType, edited_tag.IconId) = (choice.Value.Type, choice.Value.Id);
            this.HasUnsavedChanges = true;
        }

        var isHidden = edited_tag.IsHidden;
        if (SettingControls.ToggleRow(Language.HideEverywhere, ref isHidden, "TagEdit", Language.HideEverywhereHelp))
        {
            edited_tag.IsHidden = isHidden;
            this.HasUnsavedChanges = true;
        }

        Gw.EndCard();
    }

    private static bool DrawTextRow(string label, string help, ref string typed_text, string placeholder, int max_length)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var widestLabel = Math.Max(ImGui.CalcTextSize(Language.Name).X, ImGui.CalcTextSize(Language.Description).X);
        var spaceAfterLabel = ImGui.GetContentRegionAvail().X - widestLabel - ((LabelGap + (RowInset * 2f)) * scale);
        var fieldWidth = Math.Min(FieldWidth * scale, spaceAfterLabel);

        using var rowScope = SettingRow.Begin(label, $"##TagEdit{label}", help);
        ImGui.SetNextItemWidth(fieldWidth);
        return GlassControls.TextField(ref typed_text, placeholder, max_length);
    }

    private static void DrawHalfLabel(string label, string help, Vector2 half_start, float half_width)
    {
        var frameHeight = ImGui.GetFrameHeight();
        ImGui.SetCursorScreenPos(new Vector2(half_start.X, half_start.Y + ((frameHeight - ImGui.GetTextLineHeight()) / 2f)));
        Gw.Text(label, TextRole.Body, null);

        var halfMax = half_start + new Vector2(half_width, frameHeight);
        Gw.TooltipFor(ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(half_start, halfMax), help);
        ImGui.SetCursorScreenPos(new Vector2(halfMax.X - frameHeight, half_start.Y));
    }

    private void DrawFooter(Tag saved_tag, Tag edited_tag)
    {
        if (FooterButton.DrawRight(Language.Save, Language.SaveTagTooltip, this.HasUnsavedChanges))
        {
            ServiceContext.TagService.UpdateTag(edited_tag.Clone());
            this.HasUnsavedChanges = false;
            this.OnTagChanged();
        }

        ImGui.SameLine();
        var saveInset = FooterButton.Width(Language.Save) + (FooterButtonGap * ImGuiHelpers.GlobalScale);
        if (saved_tag.IsDefault)
        {
            if (FooterButton.DrawRight(Language.ResetToDefault, Language.ResetTagTooltip, true, saveInset))
            {
                ServiceContext.TagService.ResetDefaultTag(saved_tag);
                this.Select(saved_tag.Id);
                this.OnTagChanged();
            }
        }
        else if (FooterButton.DrawRight(Language.Delete, Language.DeleteTagTooltip, true, saveInset))
        {
            this.AskToDelete(saved_tag);
        }
    }

    private static string Caption(TagType type)
    {
        return type switch
        {
            TagType.Job => Language.JobTagCaption,
            TagType.PhantomJob => Language.PhantomJobTagCaption,
            TagType.Duty => Language.DutyTagCaption,
            TagType.Area => Language.AreaTagCaption,
            TagType.Marker => Language.MarkerTagCaption,
            TagType.CriticalEngagement => Language.FieldOpEventTagCaption,
            TagType.NotoriousMonster => Language.FieldOpEventTagCaption,
            _ => Language.CustomTagCaption,
        };
    }

    public static string PlayerCountText(int count)
    {
        return count == 1 ? Language.TagOnePlayer : string.Format(Language.TagPlayersCount, count);
    }

    #endregion

    #region Actions

    public void Select(int tag_id)
    {
        this.SelectedTagId = tag_id;
        this.WorkingTag = null;
        this.HasUnsavedChanges = false;
    }

    private void AskToDelete(Tag tag_to_delete)
    {
        var playerCount = ServiceContext.PlayerCacheService.GetTagPlayersCount(tag_to_delete.Id);
        if (playerCount == 0)
        {
            this.Delete(tag_to_delete);
        }
        else
        {
            var question = string.Format(Language.DeleteTagQuestion, tag_to_delete.Name, PlayerCountText(playerCount));
            this.Prompt.Ask(question, new PromptChoice(Language.Delete, () => this.Delete(tag_to_delete)), new PromptChoice(Language.Cancel, () => { }));
        }
    }

    private void Delete(Tag tag_to_delete)
    {
        ServiceContext.TagService.DeleteTag(tag_to_delete);
        this.Select(0);
        this.OnTagChanged();
    }

    #endregion
}
