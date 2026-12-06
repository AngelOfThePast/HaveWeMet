using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Glasswork.Backend;
using HaveWeMet.Domain;
using HaveWeMet.Models;
using HaveWeMet.Windows.Components;

namespace HaveWeMet.Windows.Config.Components;

public class TagEditPanel(Action onTagChanged)
{
    private const int MaxNameLength = 20;
    private const int MaxDefaultNameLength = 80;
    private const int MaxDescriptionLength = 200;
    private const float FieldWidth = 220f;
    private const float FooterHeight = 44f;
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
    private const string NoIconText = "-";

    private const string CustomCaption = "A tag you made. Add it to players from their Tags tab.";
    private const string JobCaption = "A default tag. It is added when you see a player on this job.";
    private const string DutyCaption = "A default tag. It is added when you are in this duty with a player.";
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
    private Vector2 PageMin;
    private Vector2 PageMax;

    public int SelectedTagId { get; private set; }

    public void Select(int tagId)
    {
        SelectedTagId = tagId;
        WorkingTag = null;
        HasUnsavedChanges = false;
    }

    public static string PlayerCountText(int count) =>
        count == 1 ? OnePlayerText : string.Format(PlayerCountFormat, count);

    public void Draw(Vector2 pageMin, Vector2 pageMax)
    {
        PageMin = pageMin;
        PageMax = pageMax;
        Prompt.Draw();
        var source = ServiceContext.TagService.GetTagById(SelectedTagId);
        if (source == null)
        {
            ImGui.TextDisabled(NoSelectionText);
            return;
        }

        if (WorkingTag == null || !HasUnsavedChanges)
            WorkingTag = source.Clone();

        using (var content = ImRaii.Child("###TagEditContent", new Vector2(-1, -FooterHeight * ImGuiHelpers.GlobalScale), false, ImGuiWindowFlags.NoBackground))
        {
            if (content.Success)
            {
                DrawHeader(WorkingTag);
                DrawFields(WorkingTag);
            }
        }

        DrawFooter(source);
    }

    private static void DrawHeader(Tag tag)
    {
        TagPill.Draw("##TagEditPreview", tag);
        ImGui.SameLine();
        ImGui.TextDisabled(PlayerCountText(ServiceContext.PlayerCacheService.GetTagPlayersCount(tag.Id)));
        ImGuiHelpers.ScaledDummy(HeaderSpacing);
        using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
            Helper.TextWrapped(Caption(tag.Type));
    }

    private static string Caption(TagType type) => type switch
    {
        TagType.Job => JobCaption,
        TagType.Duty => DutyCaption,
        _ => CustomCaption,
    };

    private void DrawFields(Tag tag)
    {
        Gw.BeginCard(0f, null);
        var name = tag.Name;
        if (DrawTextRow(NameLabel, NameHelp, ref name, string.Empty, tag.IsDefault ? MaxDefaultNameLength : MaxNameLength) && !string.IsNullOrWhiteSpace(name))
            Change(() => tag.Name = name.Trim());

        var description = tag.Description;
        if (DrawTextRow(DescriptionLabel, DescriptionHelp, ref description, DescriptionPlaceholder, MaxDescriptionLength))
            Change(() => tag.Description = description);

        DrawColorRow(tag);
        DrawIconRow(tag);

        var isHidden = tag.IsHidden;
        if (Helper.Checkbox(HiddenLabel, "TagEdit", ref isHidden, true, HiddenHelp))
            Change(() => tag.IsHidden = isHidden);

        Gw.EndCard();
    }

    private static bool DrawTextRow(string label, string help, ref string text, string placeholder, int maxLength)
    {
        using var row = Helper.BeginSettingRow(label, $"##TagEdit{label}", help);
        ImGui.SetNextItemWidth(FieldWidth * ImGuiHelpers.GlobalScale);
        return Gw.TextField(ref text, placeholder, default, maxLength);
    }

    private void DrawColorRow(Tag tag)
    {
        var openRequested = false;
        using (Helper.BeginSettingRow(ColorLabel, "##TagEditColor", ColorHelp))
            openRequested = ImGui.ColorButton("##TagEditColorSwatch", Sheets.GetUiColorAsVector4(tag.Color), ImGuiColorEditFlags.NoTooltip);

        if (openRequested)
            ImGui.OpenPopup(ColorPopupId);

        var color = Sheets.GetUiColorAsVector4(tag.Color);
        if (Helper.UiColorPalettePopup(ColorPopupId, ref color))
            Change(() => tag.Color = Sheets.FindClosestUiColor(color).Id);
    }

    private void DrawIconRow(Tag tag)
    {
        using (Helper.BeginSettingRow(IconLabel, "##TagEditIcon", IconHelp))
        {
            if (DrawIconButton(tag))
                IconPicker.Open(ImGui.GetItemRectMax());
        }

        var choice = IconPicker.Draw(PageMin, PageMax);
        if (choice.HasValue)
            Change(() => (tag.IconType, tag.IconId) = (choice.Value.Type, choice.Value.Id));
    }

    private static bool DrawIconButton(Tag tag)
    {
        var size = ImGui.GetFrameHeight();
        var min = ImGui.GetCursorScreenPos();
        var clicked = ImGui.Button("##TagEditIconButton", new Vector2(size, size));
        if (TagIcon.Has(tag.IconType))
            TagIcon.Draw(tag.IconType, tag.IconId, min, size);
        else
            ImGui.GetWindowDrawList().AddText(min + ((new Vector2(size, size) - ImGui.CalcTextSize(NoIconText)) / 2f), ImGui.GetColorU32(ImGuiCol.TextDisabled), NoIconText);

        return clicked;
    }

    private void Change(Action apply)
    {
        apply();
        HasUnsavedChanges = true;
    }

    private void DrawFooter(Tag source)
    {
        if (Helper.FooterButton(SaveLabel, SaveTooltip, HasUnsavedChanges))
            Save();

        ImGui.SameLine();
        var saveInset = Helper.FooterButtonWidth(SaveLabel) + (FooterButtonGap * ImGuiHelpers.GlobalScale);
        if (source.IsDefault)
        {
            if (Helper.FooterButton(ResetLabel, ResetTooltip, true, saveInset))
                ResetToDefault(source);
            return;
        }

        if (Helper.FooterButton(DeleteLabel, DeleteTooltip, true, saveInset))
            AskToDelete(source);
    }

    private void Save()
    {
        if (WorkingTag == null)
            return;

        ServiceContext.TagService.UpdateTag(WorkingTag.Clone());
        HasUnsavedChanges = false;
        onTagChanged();
    }

    private void ResetToDefault(Tag tag)
    {
        ServiceContext.TagService.ResetDefaultTag(tag);
        Select(tag.Id);
        onTagChanged();
    }

    private void AskToDelete(Tag tag)
    {
        var playerCount = ServiceContext.PlayerCacheService.GetTagPlayersCount(tag.Id);
        if (playerCount == 0)
        {
            Delete(tag);
            return;
        }

        Prompt.Ask(
            string.Format(DeleteTagQuestion, tag.Name, PlayerCountText(playerCount)),
            new PromptChoice(DeleteLabel, () => Delete(tag)),
            new PromptChoice(CancelLabel, () => { }));
    }

    private void Delete(Tag tag)
    {
        ServiceContext.TagService.DeleteTag(tag);
        Select(0);
        onTagChanged();
    }
}
