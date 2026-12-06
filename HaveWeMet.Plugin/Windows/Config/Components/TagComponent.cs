using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Glasswork.Backend;
using HaveWeMet.Domain;
using HaveWeMet.Models;
using HaveWeMet.Resource;
using HaveWeMet.Windows.Components;

namespace HaveWeMet.Windows.Config.Components;

public class TagComponent : ConfigViewComponent
{
    private const int MaxNameLength = 20;
    private const string AddTagTooltip = "Add tag";
    private const string TagClickHint = "Click on a tag to rename, recolor or delete it.";
    private const string TagsHeading = "Tags";
    private const string TagsCaption = "Tags are colored labels for your own reference. They do not change how a player looks.";
    private const string EmptyListText = "None";
    private const string PlayerCountFormat = "{0} players";
    private const string OnePlayerText = "1 player";
    private const float SectionSpacing = 2f;
    private const float RowPadding = 4f;

    private const string TagMenuPopupId = "##TagContextMenu";
    private const string ColorPopupId = "##TagColorPalette";
    private const float TagMenuWidth = 200f;
    private const string RenameLabel = "Rename";
    private const string ChangeColorLabel = "Change Color";
    private const string DeleteLabel = "Delete";
    private const string RenameHeading = "Rename tag";
    private const string DeleteTagQuestion = "Delete the tag {0}? It will be removed from {1}.";
    private const string CancelLabel = "Cancel";

    private readonly NewItemInput NewTagInput = new("AddTagInput", Language.NewTagHint, AddTagTooltip, TagClickHint, MaxNameLength);
    private readonly RenamePrompt TagRename = new("##RenameTag", RenameHeading, MaxNameLength);
    private readonly ConfirmPrompt TagPrompt = new("##TagManagePrompt");
    private readonly ClickableRows TagRows = new();

    private int MenuTagId;
    private bool MenuOpenRequested;
    private int ColorTagId;
    private bool ColorOpenRequested;

    public override void Draw()
    {
        DrawNewTagInput();
        ImGuiHelpers.ScaledDummy(SectionSpacing);

        var columnWidth = (ImGui.GetContentRegionAvail().X - ImGui.GetStyle().ItemSpacing.X) / 2f;
        using (var column = ImRaii.Child("TagsColumn", new Vector2(columnWidth, 0f), false, ImGuiWindowFlags.AlwaysUseWindowPadding | ImGuiWindowFlags.NoBackground))
        {
            if (column.Success)
                DrawTagList();
        }

        DrawTagMenu();
        DrawColorPalette();
        TagPrompt.Draw();
        TagRename.Draw();
    }

    private void DrawNewTagInput()
    {
        var name = NewTagInput.Draw();
        if (name == null)
            return;

        ServiceContext.TagService.CreateTag(name);
        NotifyConfigChanged();
    }

    private void DrawTagList()
    {
        ImGui.TextUnformatted(TagsHeading);
        using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
            Helper.TextWrapped(TagsCaption);

        var tags = ServiceContext.TagService.GetAllTags().OrderBy(tag => tag.Name, System.StringComparer.OrdinalIgnoreCase).ToList();
        Gw.BeginCard(0f, null);
        if (tags.Count == 0)
            ImGui.TextDisabled(EmptyListText);

        for (var i = 0; i < tags.Count; i++)
            DrawTagRow(tags[i], i == 0);

        Gw.EndCard();
    }

    private void DrawTagRow(Tag tag, bool isFirst)
    {
        using var id = ImRaii.PushId(tag.Id);
        var rowMin = ImGui.GetCursorScreenPos();
        var rowWidth = ImGui.GetContentRegionAvail().X;
        var padding = RowPadding * ImGuiHelpers.GlobalScale;
        var rowHeight = ImGui.GetFrameHeight() + (padding * 2f);

        if (!isFirst)
            DrawRowDivider(rowMin, rowWidth);

        DrawTagPill(tag, rowMin + new Vector2(padding, padding));
        DrawPlayerCount(tag.Id, rowMin, rowWidth, rowHeight, padding);
        ImGui.Dummy(new Vector2(rowWidth, rowHeight));

        if (!TagRows.Draw(tag.Id, rowMin, rowWidth, false))
            return;

        MenuTagId = tag.Id;
        MenuOpenRequested = true;
    }

    private static void DrawRowDivider(Vector2 rowMin, float rowWidth)
    {
        var y = rowMin.Y - (ImGui.GetStyle().ItemSpacing.Y / 2f);
        ImGui.GetWindowDrawList().AddLine(new Vector2(rowMin.X, y), new Vector2(rowMin.X + rowWidth, y), ImGui.GetColorU32(ImGuiCol.Separator));
    }

    private static void DrawTagPill(Tag tag, Vector2 position)
    {
        var resume = ImGui.GetCursorScreenPos();
        ImGui.SetCursorScreenPos(position);
        Pill.Draw("##TagPill", tag.Name, PillStyle.FromUiColor(tag.Color), null, string.Empty);
        ImGui.SetCursorScreenPos(resume);
    }

    private static void DrawPlayerCount(int tagId, Vector2 rowMin, float rowWidth, float rowHeight, float padding)
    {
        var text = PlayerCountText(ServiceContext.PlayerCacheService.GetTagPlayersCount(tagId));
        var size = ImGui.CalcTextSize(text);
        var position = new Vector2(rowMin.X + rowWidth - padding - size.X, rowMin.Y + ((rowHeight - size.Y) / 2f));
        ImGui.GetWindowDrawList().AddText(position, ImGui.GetColorU32(ImGuiCol.TextDisabled), text);
    }

    private static string PlayerCountText(int count) =>
        count == 1 ? OnePlayerText : string.Format(PlayerCountFormat, count);

    private void DrawTagMenu()
    {
        if (MenuOpenRequested)
        {
            ImGui.OpenPopup(TagMenuPopupId);
            MenuOpenRequested = false;
        }

        ImGui.SetNextWindowSize(new Vector2(TagMenuWidth * ImGuiHelpers.GlobalScale, 0f));
        using var popup = Helper.BeginCardPopup(TagMenuPopupId);
        if (!popup.Success)
            return;

        var tag = ServiceContext.TagService.GetTagById(MenuTagId);
        if (tag == null)
        {
            ImGui.CloseCurrentPopup();
            return;
        }

        if (Helper.CardMenuItem(RenameLabel, FontAwesomeIcon.Pen))
            TagRename.Open(tag.Name, name => RenameTag(tag.Id, name));

        if (Helper.CardMenuItem(ChangeColorLabel, FontAwesomeIcon.Palette))
        {
            ColorTagId = tag.Id;
            ColorOpenRequested = true;
        }

        if (Helper.CardMenuItem(DeleteLabel, FontAwesomeIcon.Trash))
            AskToDeleteTag(tag);
    }

    private void DrawColorPalette()
    {
        if (ColorOpenRequested)
        {
            ImGui.OpenPopup(ColorPopupId);
            ColorOpenRequested = false;
        }

        var tag = ServiceContext.TagService.GetTagById(ColorTagId);
        var color = tag == null ? Vector4.Zero : Sheets.GetUiColorAsVector4(tag.Color);
        if (!Helper.UiColorPalettePopup(ColorPopupId, ref color) || tag == null)
            return;

        tag.Color = Sheets.FindClosestUiColor(color).Id;
        ServiceContext.TagService.UpdateTag(tag);
        NotifyConfigChanged();
    }

    private void RenameTag(int tagId, string name)
    {
        var tag = ServiceContext.TagService.GetTagById(tagId);
        if (tag == null)
            return;

        tag.Name = name;
        ServiceContext.TagService.UpdateTag(tag);
        NotifyConfigChanged();
    }

    private void AskToDeleteTag(Tag tag)
    {
        var playerCount = ServiceContext.PlayerCacheService.GetTagPlayersCount(tag.Id);
        if (playerCount == 0)
        {
            DeleteTag(tag);
            return;
        }

        TagPrompt.Ask(
            string.Format(DeleteTagQuestion, tag.Name, PlayerCountText(playerCount)),
            new PromptChoice(DeleteLabel, () => DeleteTag(tag)),
            new PromptChoice(CancelLabel, () => { }));
    }

    private void DeleteTag(Tag tag)
    {
        ServiceContext.TagService.DeleteTag(tag);
        NotifyConfigChanged();
    }
}
