using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using HaveWeMet.Data;
using HaveWeMet.Domain;
using HaveWeMet.Models;
using HaveWeMet.Resource;
using HaveWeMet.Windows.Components;
using HaveWeMet.Windows.Helpers;
using HaveWeMet.Windows.Main.Presenters;
using HaveWeMet.Windows.ViewModels;

namespace HaveWeMet.Windows.Main.Components;

public class PlayerDutyComponent : ViewComponent
{
    private const float CategorySpacing = 4f;

    private readonly record struct DutySummary(uint TerritoryId, uint? RaidGameId, string Name, DutyCategory Category, int Seen, int Clears);

    private readonly record struct ListColumns(float SeenX, float ClearsX);

    private const float CountColumnWidth = 55f;
    private const float ColumnGap = 16f;
    private const float MinNameColumnWidth = 180f;
    private const string DeleteForThisPlayerQuestion = "Delete this encounter for {0}? Everyone else keeps it.";
    private const string DeleteForEveryoneQuestion = "Delete this Encounter? This will delete it for everyone who was in it.";
    private const string DeleteEncounterQuestion = "Delete this encounter?";
    private const float AgoOffset = 150f;
    private const float DurationOffset = 260f;
    private const float JobOffset = 340f;
    private const string FloorFormat = "Floor {0}";
    private static readonly TagType RaidTagType = FieldOpEvents.TagTypeOf(EncounterEventType.FieldOpRaid)!.Value;

    private readonly IMainPresenter Presenter;
    private readonly bool IsHighEnd;
    private readonly LocationType DutyType;
    private readonly string IdPrefix;
    private readonly ConfirmPrompt DeletePrompt;

    private int LastPlayerId = -1;
    private DutySummary? OpenedDuty;
    private int SummarizedEncounterCount = -1;
    private List<DutySummary> Summaries = [];

    public PlayerDutyComponent(IMainPresenter presenter, bool highEnd)
    {
        Presenter = presenter;
        IsHighEnd = highEnd;
        DutyType = highEnd ? LocationType.HighEndContent : LocationType.Content;
        IdPrefix = highEnd ? "HighEnd" : "Regular";
        DeletePrompt = new ConfirmPrompt($"##DutyDeletePrompt_{IdPrefix}");
    }

    private bool ListShowsClears => Summaries.Any(ShowsClears);

    private bool OpenedDutyShowsClears => OpenedDuty is { } duty && ShowsClears(duty);

    private uint OpenedTerritoryId => OpenedDuty?.TerritoryId ?? 0;

    private static bool ShowsClears(DutySummary summary) =>
        summary.RaidGameId is { } raidId ? DutySettings.ForRaid(raidId).ShowClears : DutySettings.ShowsClears(summary.TerritoryId);

    public override void Draw()
    {
        DeletePrompt.Draw();
        var player = Presenter.GetSelectedPlayer();
        if (player == null)
            return;

        ResetWhenPlayerChanged(player);

        using var child = ImRaii.Child($"###PlayerDuty_{IdPrefix}", new Vector2(-1, 0), false);
        if (!child.Success)
            return;

        SummarizeDuties(player);

        if (OpenedDuty == null)
            DrawDutyList();
        else
            DrawDutyDetails(player);
    }

    private void ResetWhenPlayerChanged(PlayerView player)
    {
        if (player.Id == LastPlayerId)
            return;

        LastPlayerId = player.Id;
        OpenedDuty = null;
        RebuildSummaries();
    }

    private void RebuildSummaries() => SummarizedEncounterCount = -1;

    private void SummarizeDuties(PlayerView player)
    {
        var rowCount = player.Encounters.Count + player.FieldOpRaids.Count;
        if (SummarizedEncounterCount == rowCount)
            return;

        SummarizedEncounterCount = rowCount;
        Summaries = DutyRows(player)
            .Where(encounter => encounter.LocationType == DutyType)
            .GroupBy(encounter => (TerritoryTypeId: DeepDungeonSets.DutyTerritory(encounter.TerritoryTypeId), encounter.RaidGameId))
            .Select(group => new DutySummary(group.First().TerritoryTypeId, group.Key.RaidGameId, group.First().LocationName, CategoryOf(group.Key.TerritoryTypeId, group.Key.RaidGameId), group.Count(), group.Count(encounter => encounter.Cleared)))
            .OrderBy(summary => summary.Category)
            .ThenBy(summary => DutyCategories.FinderOrder(summary.TerritoryId))
            .ThenBy(summary => summary.RaidGameId)
            .ToList();
    }

    private static IEnumerable<PlayerEncounterView> DutyRows(PlayerView player) => player.Encounters.Concat(player.FieldOpRaids);

    private static DutyCategory CategoryOf(uint territoryId, uint? raidGameId) =>
        raidGameId.HasValue ? DutyCategory.FieldOperationRaid : DutyCategories.Of(territoryId);

    private static void DrawDutyPill(DutySummary summary)
    {
        if (summary.RaidGameId is { } raidGameId)
            DefaultTagLabel.Default(RaidTagType, raidGameId, summary.Name);
        else
            DefaultTagLabel.Duty(summary.TerritoryId, summary.Name);
    }

    private static void DrawDutyHeading(DutySummary summary)
    {
        if (summary.RaidGameId is { } raidGameId)
            DefaultTagLabel.Heading(RaidTagType, raidGameId, summary.Name);
        else
            DefaultTagLabel.DutyHeading(summary.TerritoryId, summary.Name);
    }

    private void DrawDutyList()
    {
        if (Summaries.Count == 0)
        {
            ImGui.TextUnformatted(Language.NoEncountersMessage);
            return;
        }

        var columns = CalculateListColumns();
        DrawListHeadings(columns);

        for (var index = 0; index < Summaries.Count; index++)
        {
            if (StartsNewCategory(index))
                DrawCategoryLabel(index);

            DrawSummaryRow(index, columns);
        }
    }

    private bool StartsNewCategory(int index) => index == 0 || Summaries[index].Category != Summaries[index - 1].Category;

    private void DrawCategoryLabel(int index)
    {
        if (index > 0)
            ImGuiHelpers.ScaledDummy(CategorySpacing);

        ImGui.TextDisabled(DutyCategories.Name(Summaries[index].Category));
    }

    private ListColumns CalculateListColumns()
    {
        var seenWidth = ColumnWidth(PanelLabels.TimesSeenInDuty);
        var clearsWidth = ColumnWidth(PanelLabels.DutyCompletions);
        var rightEdge = ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X;
        var clearsX = rightEdge - clearsWidth;
        var seenX = ListShowsClears ? clearsX - seenWidth : rightEdge - seenWidth;

        seenX = Math.Max(seenX, MinNameColumnWidth * ImGuiHelpers.GlobalScale);
        clearsX = Math.Max(clearsX, seenX + seenWidth);
        return new ListColumns(seenX, clearsX);
    }

    private static float ColumnWidth(string heading) =>
        Math.Max(CountColumnWidth * ImGuiHelpers.GlobalScale, PanelText.HeadingWidth(heading) + (ColumnGap * ImGuiHelpers.GlobalScale));

    private void DrawListHeadings(ListColumns columns)
    {
        PanelText.Heading(Language.Location);
        ImGui.SameLine(columns.SeenX);
        PanelText.Heading(PanelLabels.TimesSeenInDuty);

        if (!ListShowsClears)
            return;

        ImGui.SameLine(columns.ClearsX);
        PanelText.Heading(PanelLabels.DutyCompletions);
    }

    private void DrawSummaryRow(int index, ListColumns columns)
    {
        var summary = Summaries[index];
        if (DefaultTagLabel.Row($"###DutyRow_{IdPrefix}_{index}"))
            OpenedDuty = summary;

        DrawDutyPill(summary);
        ImGui.SameLine(columns.SeenX);
        DefaultTagLabel.TextCenteredUnder(PanelLabels.TimesSeenInDuty, summary.Seen.ToString());

        if (!ShowsClears(summary))
            return;

        ImGui.SameLine(columns.ClearsX);
        DefaultTagLabel.TextCenteredUnder(PanelLabels.DutyCompletions, summary.Clears.ToString());
    }

    private void DrawDutyDetails(PlayerView player)
    {
        using (var content = ImRaii.Child($"###DutyDetails_{IdPrefix}", new Vector2(-1, -Helper.FooterHeight * ImGuiHelpers.GlobalScale), false))
        {
            if (content.Success)
                DrawDutyDetailsContent(player);
        }

        if (Helper.FooterButtonLeft(PanelLabels.BackToDuties, PanelLabels.BackToDutiesTooltip))
            OpenedDuty = null;
    }

    private void DrawDutyDetailsContent(PlayerView player)
    {
        if (OpenedDuty is not { } duty)
            return;

        DrawDutyHeading(duty);

        var encounters = EncountersInOpenedDuty(player);
        PanelText.SectionBreak();
        DrawTotals(encounters);
        ClassBreakdown.Draw(encounters.SelectMany(encounter => encounter.AllJobIds));
        PanelText.SectionBreak();
        DrawEncounterHeadings();
        DrawEncounterRows(player, encounters);
    }

    private List<PlayerEncounterView> EncountersInOpenedDuty(PlayerView player) => DutyRows(player)
        .Where(encounter => encounter.LocationType == DutyType && IsInOpenedDuty(encounter) && encounter.RaidGameId == OpenedDuty?.RaidGameId)
        .OrderByDescending(encounter => encounter.CreatedAt)
        .ToList();

    private bool IsInOpenedDuty(PlayerEncounterView encounter) =>
        OpenedDuty is { } duty && DeepDungeonSets.DutyTerritory(encounter.TerritoryTypeId) == DeepDungeonSets.DutyTerritory(duty.TerritoryId);

    private void DrawTotals(List<PlayerEncounterView> encounters)
    {
        PanelText.LabelValue(PanelLabels.TimesSeenInDuty, encounters.Count.ToString());

        if (OpenedDutyShowsClears)
            PanelText.LabelValue(PanelLabels.DutyCompletions, encounters.Count(encounter => encounter.Cleared).ToString());
    }

    private static void DrawEncounterHeadings()
    {
        PanelText.Heading(PanelLabels.Date);
        LineLayout.SameLineAt(AgoOffset);
        PanelText.Heading(PanelLabels.TimeAgo);
        LineLayout.SameLineAt(DurationOffset);
        PanelText.Heading(Language.Duration);
        LineLayout.SameLineAt(JobOffset);
        PanelText.Heading(Language.Job);
    }

    private void DrawEncounterRows(PlayerView player, List<PlayerEncounterView> encounters)
    {
        var inProgressEncounterId = ServiceContext.EncounterService.CurrentEncounter?.Id ?? 0;

        foreach (var encounter in encounters)
        {
            DrawEncounterRow(encounter);
            if (encounter.Raid == null)
                DrawEncounterMenu(player, encounter, encounter.EncounterId == inProgressEncounterId);
        }
    }

    private void DrawEncounterRow(PlayerEncounterView encounter)
    {
        using var rowColor = ImRaii.PushColor(ImGuiCol.Text, ClearedMark.Color(OpenedTerritoryId), OpenedDutyShowsClears && encounter.Cleared);

        if (DefaultTagLabel.Row($"###EncounterRow_{IdPrefix}_{encounter.RaidGameId}_{encounter.Id}"))
            OpenRow(encounter);

        if (encounter.Raid == null)
            GlassMenu.OpenOnRightClick(MenuId(encounter));

        DefaultTagLabel.Text(EncounterFormat.LocalTime(encounter.CreatedAt));
        LineLayout.SameLineAt(AgoOffset);
        DefaultTagLabel.Text(encounter.CreatedAt.ToTimeSpan());
        LineLayout.SameLineAt(DurationOffset);
        DefaultTagLabel.Text(encounter.Duration);
        LineLayout.SameLineAt(JobOffset);
        DefaultTagLabel.Jobs(encounter.AllJobIds);
        if (encounter.FloorReached is { } floor)
        {
            ImGui.SameLine();
            DefaultTagLabel.Text(string.Format(FloorFormat, floor));
        }

        if (OpenedDutyShowsClears && encounter.Cleared)
            ClearedMark.DrawInPillRow(OpenedTerritoryId);

        if (DefaultTagLabel.HasVisibleMarkers(encounter.MarkerIds))
        {
            ImGui.SameLine();
            DefaultTagLabel.Markers(encounter.MarkerIds);
        }
    }

    private void OpenRow(PlayerEncounterView encounter)
    {
        if (encounter.Raid is { } raid)
            Presenter.OpenEventFromPlayer(raid);
        else
            Presenter.OpenEncounterFromPlayer(encounter.EncounterId);
    }

    private string MenuId(PlayerEncounterView encounter) => $"###EncounterPopup_{IdPrefix}_{encounter.Id}";

    private void DrawEncounterMenu(PlayerView player, PlayerEncounterView encounter, bool isInProgress)
    {
        using var popup = GlassMenu.Begin(MenuId(encounter));
        if (!popup.Success)
            return;

        if (OpenedDutyShowsClears)
        {
            DrawClearedToggle(player, encounter, isInProgress);
        }

        if (!player.IsYourCharacter && GlassMenu.Item(PanelLabels.DeleteForThisPlayer, FontAwesomeIcon.UserMinus))
            AskToDeleteForThisPlayer(player, encounter);

        using var disabled = ImRaii.Disabled(isInProgress);
        if (GlassMenu.Item(player.IsYourCharacter ? PanelLabels.DeleteEncounter : PanelLabels.DeleteForEveryone, FontAwesomeIcon.Trash))
            AskToDeleteForEveryone(player, encounter);
    }

    private void DrawClearedToggle(PlayerView player, PlayerEncounterView encounter, bool isInProgress)
    {
        using var disabled = ImRaii.Disabled(isInProgress);
        var label = encounter.Cleared ? PanelLabels.MarkAsNotCleared : PanelLabels.MarkAsCleared;
        if (GlassMenu.Item(label, encounter.Cleared ? FontAwesomeIcon.Times : FontAwesomeIcon.Check))
            SetCleared(player, encounter, !encounter.Cleared);
    }

    private void SetCleared(PlayerView player, PlayerEncounterView encounter, bool cleared)
    {
        if (encounter.Raid is { } raid)
            SetRaidCleared(player, raid.Id, cleared);
        else if (PlayerEncounterService.SetEncounterCleared(encounter.EncounterId, cleared))
            SetRowsCleared(player.Encounters.Where(e => e.EncounterId == encounter.EncounterId), cleared);

        RebuildSummaries();
    }

    private static void SetRaidCleared(PlayerView player, int raidId, bool cleared)
    {
        FieldOpEvents.SetCleared(raidId, cleared);
        SetRowsCleared(player.FieldOpRaids.Where(row => row.Raid?.Id == raidId), cleared);
    }

    private static void SetRowsCleared(IEnumerable<PlayerEncounterView> rows, bool cleared)
    {
        foreach (var row in rows)
            row.Cleared = cleared;
    }

    private void AskToDeleteForThisPlayer(PlayerView player, PlayerEncounterView encounter) =>
        DeletePrompt.AskToDeleteOrBatch(string.Format(DeleteForThisPlayerQuestion, player.Name), ConfirmPrompt.EncountersName, () => DeleteForThisPlayer(player, encounter), () => Presenter.OpenBatchDelete(DataActionType.DeleteEncounters));

    private void AskToDeleteForEveryone(PlayerView player, PlayerEncounterView encounter) =>
        DeletePrompt.AskToDeleteOrBatch(player.IsYourCharacter ? DeleteEncounterQuestion : DeleteForEveryoneQuestion, ConfirmPrompt.EncountersName, () => DeleteForEveryone(player, encounter), () => Presenter.OpenBatchDelete(DataActionType.DeleteEncounters));

    private void DeleteForThisPlayer(PlayerView player, PlayerEncounterView encounter)
    {
        if (PlayerEncounterService.DeletePlayerEncounter(encounter.Id))
            RemoveFromView(player, e => e.Id == encounter.Id);
    }

    private void DeleteForEveryone(PlayerView player, PlayerEncounterView encounter)
    {
        if (!PlayerEncounterService.DeleteEncounterForEveryone(encounter.EncounterId))
            return;

        player.FieldOpRaids.RemoveAll(raid => raid.EncounterId == encounter.EncounterId);
        RemoveFromView(player, e => e.EncounterId == encounter.EncounterId);
    }

    private void RemoveFromView(PlayerView player, Predicate<PlayerEncounterView> isDeleted)
    {
        ServiceContext.PlayerCacheService.InvalidatePlayerGroups();
        player.Encounters.RemoveAll(isDeleted);

        if (EncountersInOpenedDuty(player).Count == 0)
            OpenedDuty = null;
    }
}
