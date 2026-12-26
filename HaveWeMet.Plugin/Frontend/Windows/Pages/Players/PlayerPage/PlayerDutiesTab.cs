using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using static HaveWeMet.RowTable;

namespace HaveWeMet;

public class PlayerDutiesTab : ScreenBase
{
    #region Fields

    private const float CategorySpacing = 4f;
    private const float CountColumnWidth = 55f;
    private const float ColumnGap = 16f;
    private const float MinNameColumnWidth = 180f;
    private const string PlacementSeparator = "   |   ";

    #endregion

    #region Properties

    private static PvpPlacing[] FrontlinePlacings { get; } = [PvpPlacing.First, PvpPlacing.Second, PvpPlacing.Third];
    private static PvpPlacing[] TwoTeamPlacings { get; } = [PvpPlacing.First, PvpPlacing.Second, PvpPlacing.Draw];
    private static TagType RaidTagType { get; } = FieldOpEvents.TagTypeOf(EncounterEventType.FieldOpRaid)!.Value;
    private IMainPresenter Presenter { get; }
    private LocationType DutyType { get; }
    private string IdPrefix { get; }
    private ConfirmPrompt DeletePrompt { get; }
    private int LastPlayerId { get; set; } = -1;
    private DutySummary? OpenedDuty { get; set; }
    private DutySummary? OpenedMap { get; set; }
    private bool IsInteractionsOpen { get; set; }
    private bool ShowsOnlyYourTeam { get; set; }
    private int SummarizedEncounterCount { get; set; } = -1;
    private PlayerView? SummarizedPlayer { get; set; }
    private List<DutySummary> Summaries { get; set; } = [];
    private InteractionTable PlayerInteractions { get; } = new(playerId => RepositoryContext.InteractionRepository.GetByPlayer(playerId));

    private string SeenHeading => this.DutyType == LocationType.Overworld ? Language.TimesMetInOverworld : Language.TimesSeenInDuty;

    private bool ListShowsClears => this.Summaries.Any(ShowsClears);

    private bool OpenedDutyShowsClears => this.OpenedDuty != null && ShowsClears(this.OpenedDuty);

    private uint OpenedTerritoryId => this.OpenedDuty?.TerritoryId ?? 0;

    private PvpMode? OpenedMode => this.OpenedDuty?.Mode;

    private PvpTrackingSettings? OpenedPvpSettings => this.OpenedMode == null ? null : PvpSettings.For(this.OpenedMode.Value);

    private bool ShowsMapColumn => this.OpenedMode != null && this.OpenedMap == null;

    private bool ShowsMapList => this.ShowsMapColumn && PvpSettings.SplitsModesByMap;

    private bool CanFilterToYourTeam => this.OpenedMode != null && this.Presenter.SelectedPlayer?.IsYourCharacter == false;

    private bool FiltersToYourTeam => this.ShowsOnlyYourTeam && this.CanFilterToYourTeam;

    private bool HasInteractions => this.DutyType == LocationType.Overworld && this.PlayerInteractions.HasRows(this.LastPlayerId);

    private static string InteractionsName => DutyCategories.Name(DutyCategory.Interaction);

    public bool HasFooter => this.OpenedDuty != null || this.IsInteractionsOpen;

    private bool ShowsMedals => this.OpenedMode != null && MedalToggle.IsAvailable(this.OpenedTerritoryId);

    #endregion

    #region Constructors

    public PlayerDutiesTab(IMainPresenter presenter, LocationType duty_type)
    {
        this.Presenter = presenter;
        this.DutyType = duty_type;
        this.IdPrefix = duty_type.ToString();
        this.DeletePrompt = new ConfirmPrompt($"##DutyDeletePrompt_{this.IdPrefix}");
    }

    #endregion

    #region Drawing

    public override void Draw()
    {
        this.DeletePrompt.Draw();
        var player = this.Presenter.SelectedPlayer;
        if (player == null)
        {
            return;
        }

        if (player.Id != this.LastPlayerId)
        {
            this.LastPlayerId = player.Id;
            this.CloseDuty();
            this.RebuildSummaries();
        }

        using var child = ImRaii.Child($"###PlayerDuty_{this.IdPrefix}", new Vector2(-1, 0), false);
        if (!child.Success)
        {
            return;
        }

        var encounterCount = player.Encounters.Count + player.FieldOpRaids.Count;
        if (this.SummarizedEncounterCount != encounterCount || this.SummarizedPlayer != player)
        {
            this.SummarizedEncounterCount = encounterCount;
            this.SummarizedPlayer = player;
            this.Summaries = DutyEncounters(player).Where(e => e.LocationType == this.DutyType)
                                                   .GroupBy(KeyOf)
                                                   .Select(Summarize)
                                                   .OrderBy(s => s.Category == DutyCategory.Other)
                                                   .ThenBy(s => DutyCategories.ListOrder(s.Category))
                                                   .ThenBy(s => s.Mode)
                                                   .ThenBy(s => s.IsRanked)
                                                   .ThenBy(s => DutyCategories.FinderOrder(s.TerritoryId))
                                                   .ThenBy(s => s.RaidGameId)
                                                   .ToList();
        }

        if (this.IsInteractionsOpen && this.HasInteractions)
        {
            InteractionLabel.Heading(InteractionsName);
            PanelText.SectionBreak();
            this.PlayerInteractions.DrawEncounterList(true, this.Presenter.OpenEncounterFromPlayer);
        }
        else if (this.OpenedDuty != null)
        {
            this.DrawDutyDetails(player, this.OpenedDuty);
        }
        else if (this.Summaries.Count == 0 && !this.HasInteractions)
        {
            ImGui.TextUnformatted(Language.NoEncountersMessage);
        }
        else
        {
            this.DrawDutyList(player);
        }
    }

    private void DrawDutyList(PlayerView player)
    {
        var seenWidth = ColumnWidth(this.SeenHeading);
        var clearsWidth = ColumnWidth(Language.DutyCompletions);
        var rightEdge = ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X;
        var seenX = Math.Max(rightEdge - seenWidth - (this.ListShowsClears ? clearsWidth : 0f), MinNameColumnWidth * ImGuiHelpers.GlobalScale);
        var columns = new ListColumns(seenX, Math.Max(rightEdge - clearsWidth, seenX + seenWidth));

        PanelText.Heading(Language.Location);
        ImGui.SameLine(columns.SeenX);
        PanelText.Heading(this.SeenHeading);

        if (this.ListShowsClears)
        {
            ImGui.SameLine(columns.ClearsX);
            PanelText.Heading(Language.DutyCompletions);
        }

        var interactionsIndex = this.InteractionsIndex();
        for (var index = 0; index < this.Summaries.Count; index++)
        {
            var summary = this.Summaries[index];
            if (index == interactionsIndex)
            {
                this.DrawInteractionsRow(columns, index > 0);
            }

            if (index == 0 || summary.Category != this.Summaries[index - 1].Category)
            {
                DrawCategoryLabel(DutyCategories.Name(summary.Category), index > 0 || index == interactionsIndex);
            }

            var areaMenuId = $"###AreaPopup_{this.IdPrefix}_{index}";
            if (this.DrawSummaryRow(summary, $"###DutyRow_{this.IdPrefix}_{index}", columns, summary.Category == DutyCategory.ZoneVisit ? areaMenuId : null))
            {
                this.OpenedDuty = summary;
            }

            if (summary.Category == DutyCategory.ZoneVisit)
            {
                this.DrawAreaMenu(player, summary, areaMenuId);
            }
        }

        if (interactionsIndex == this.Summaries.Count)
        {
            this.DrawInteractionsRow(columns, this.Summaries.Count > 0);
        }
    }

    private bool DrawSummaryRow(DutySummary summary, string control_id, ListColumns columns, string? menu_id = null)
    {
        var isClicked = DefaultTagLabel.ClickableRow(control_id);
        if (menu_id != null)
        {
            GlassMenu.OpenOnRightClick(menu_id);
        }

        if (summary.IsHuntTrain)
        {
            HuntTrainLabel.Pill(summary.Name);
        }
        else if (summary.IsFateFarm)
        {
            FateLabel.AllPill();
        }
        else if (summary.Category == DutyCategory.ZoneVisit)
        {
            DefaultTagLabel.Area(summary.TerritoryId, summary.Name);
        }
        else if (summary.RaidGameId != null)
        {
            DefaultTagLabel.Default(RaidTagType, summary.RaidGameId.Value, summary.Name);
        }
        else if (summary.Mode != null)
        {
            DefaultTagLabel.PvpMode(summary.TerritoryId, summary.Name);
        }
        else
        {
            DefaultTagLabel.Duty(summary.TerritoryId, summary.Name);
        }

        ImGui.SameLine(columns.SeenX);
        RowText.DrawCenteredUnder(this.SeenHeading, summary.Seen.ToString());

        if (ShowsClears(summary))
        {
            ImGui.SameLine(columns.ClearsX);
            RowText.DrawCenteredUnder(Language.DutyCompletions, summary.Clears.ToString());
        }

        return isClicked;
    }

    private void DrawInteractionsRow(ListColumns columns, bool has_row_above)
    {
        DrawCategoryLabel(InteractionsName, has_row_above);
        if (DefaultTagLabel.ClickableRow($"###DutyRow_{this.IdPrefix}_Interactions"))
        {
            this.IsInteractionsOpen = true;
        }

        InteractionLabel.Pill(InteractionsName);
        ImGui.SameLine(columns.SeenX);
        RowText.DrawCenteredUnder(this.SeenHeading, this.PlayerInteractions.EncounterCount.ToString());
    }

    private static void DrawCategoryLabel(string category_name, bool has_row_above)
    {
        if (has_row_above)
        {
            ImGuiHelpers.ScaledDummy(CategorySpacing);
        }

        ImGui.TextDisabled(category_name);
    }

    private void DrawAreaMenu(PlayerView player, DutySummary area, string menu_id)
    {
        using var popup = GlassMenu.Begin(menu_id);
        if (popup.Success)
        {
            var visits = player.Encounters.Where(e => e.LocationType == LocationType.Overworld && !e.IsHuntTrain && !e.IsFateFarm && e.TerritoryTypeId == area.TerritoryId)
                                          .ToList();
            if (!player.IsYourCharacter && GlassMenu.Item(Language.DeleteAreaForThisPlayer, FontAwesomeIcon.UserMinus))
            {
                this.DeletePrompt.AskToDelete(string.Format(Language.DeleteAreaForThisPlayerQuestion, player.Name, visits.Count, area.Name), () => this.DeleteAreaForThisPlayer(player, visits));
            }

            if (GlassMenu.Item(player.IsYourCharacter ? Language.DeleteArea : Language.DeleteAreaForEveryone, FontAwesomeIcon.Trash))
            {
                this.DeletePrompt.AskToDelete(string.Format(Language.DeleteAreaForEveryoneQuestion, visits.Count, area.Name), () => this.DeleteAreaForEveryone(player, visits));
            }
        }
    }

    private void DrawDutyDetails(PlayerView player, DutySummary duty)
    {
        var summary = this.OpenedMap ?? duty;
        if (summary.IsHuntTrain)
        {
            HuntTrainLabel.Heading(summary.Name);
        }
        else if (summary.IsFateFarm)
        {
            FateLabel.AllHeading();
        }
        else if (summary.Category == DutyCategory.ZoneVisit)
        {
            DefaultTagLabel.AreaHeading(summary.TerritoryId, summary.Name);
        }
        else if (summary.RaidGameId != null)
        {
            DefaultTagLabel.Heading(RaidTagType, summary.RaidGameId.Value, summary.Name);
        }
        else if (summary.Mode != null)
        {
            DefaultTagLabel.PvpModeHeading(summary.TerritoryId, summary.Name);
        }
        else if (summary.IsRanked)
        {
            DefaultTagLabel.MapHeading(summary.TerritoryId, summary.Name, summary.IsRanked);
        }
        else
        {
            DefaultTagLabel.DutyHeading(summary.TerritoryId, summary.Name);
        }

        var encounters = this.EncountersInOpenedDuty(player);
        PanelText.SectionBreak();

        var start = ImGui.GetCursorPos();
        var markersBottom = this.DrawMarkerTotals(encounters);
        ImGui.SetCursorPos(start);
        this.DrawCounts(encounters);
        if (ImGui.GetCursorPosY() < markersBottom)
        {
            ImGui.SetCursorPosY(markersBottom);
            ImGui.Dummy(Vector2.Zero);
        }

        this.DrawClasses(encounters);
        PanelText.SectionBreak();
        if (this.ShowsMapList)
        {
            var maps = encounters.GroupBy(e => (e.TerritoryTypeId, e.IsRanked))
                                 .Select(g => new PvpMapSummary(g.Key.TerritoryTypeId, g.First().LocationName, g.Max(e => e.CreatedAt), g.Count(), AverageKda(g), g.Key.IsRanked))
                                 .OrderByDescending(m => m.LastPlayed)
                                 .ToList();
            var layout = LayOut(this.MapColumns(), maps);
            DrawHeadings(layout);
            for (var index = 0; index < maps.Count; index++)
            {
                var left = ImGui.GetCursorPosX();
                if (DefaultTagLabel.ClickableRow($"###MapRow_{this.IdPrefix}_{index}"))
                {
                    this.OpenedMap = new DutySummary(maps[index].TerritoryId, null, maps[index].Name, DutyCategory.PvP, maps[index].Matches, 0, IsRanked: maps[index].IsRanked);
                }

                DrawCells(layout, maps[index], left);
            }
        }
        else
        {
            this.DrawEncounters(player, encounters);
        }
    }

    private void DrawCounts(List<PlayerEncounterView> encounters)
    {
        if (this.OpenedMode != null)
        {
            var settings = PvpSettings.For(this.OpenedMode.Value);
            var results = encounters.Select(e => e.MatchOutcome)
                                    .OfType<PvpOutcome>()
                                    .ToList();
            PanelText.LabelValue(Language.MatchesPlayed, encounters.Count.ToString());
            if (settings.ShowMatchResult)
            {
                PanelText.LabelValue(Language.Placements, PlacementText(this.OpenedMode.Value, results));
            }

            if (settings.ShowKda)
            {
                DrawAverageKda(results);
            }
        }
        else
        {
            PanelText.LabelValue(this.SeenHeading, ClassBreakdown.MeetingCount(encounters).ToString());
            if (this.OpenedDutyShowsClears)
            {
                PanelText.LabelValue(Language.DutyCompletions, encounters.Count(e => e.Cleared).ToString());
            }
        }
    }

    private static void DrawAverageKda(List<PvpOutcome> results)
    {
        var averageKda = AverageText(results);
        if (averageKda == null)
        {
            return;
        }

        PanelText.LabelValue(Language.AverageKda, averageKda);
        var enemyTeamKda = AverageText(results.Where(r => !r.OnYourTeam));
        var yourTeamKda = AverageText(results.Where(r => r.OnYourTeam));
        if (enemyTeamKda != null && yourTeamKda != null)
        {
            using var indent = ImRaii.PushIndent();
            PanelText.LabelValue(Language.EnemyTeam, enemyTeamKda);
            PanelText.LabelValue(Language.YourTeam, yourTeamKda);
        }
    }

    private float DrawMarkerTotals(List<PlayerEncounterView> encounters)
    {
        var start = ImGui.GetCursorPos();
        var bottom = start.Y;
        var medals = this.ShowsMedals ? MedalTotals(encounters) : [];
        if (medals.Count > 0)
        {
            bottom = MarkerCounts.DrawRightAligned(Language.TotalMedals, medals);
        }

        var markers = MarkerTotals(encounters);
        if (markers.Count > 0)
        {
            ImGui.SetCursorPos(start with { Y = bottom });
            bottom = MarkerCounts.DrawRightAligned(Language.TotalMarkers, markers);
        }

        return bottom;
    }

    private void DrawClasses(List<PlayerEncounterView> encounters)
    {
        if (this.DutyType == LocationType.Overworld)
        {
            return;
        }

        if (this.OpenedPvpSettings?.ShowKda != true)
        {
            ClassBreakdown.Draw(ClassBreakdown.JobsPerMeeting(encounters));
            return;
        }

        var classes = encounters.Where(StayedOnOneClass)
                                .GroupBy(e => JobRoleLookup.ResolveJob(e.AllJobIds[0]))
                                .Select(g => new PvpClassSummary(g.Key, g.Count(), AverageKda(g)))
                                .OrderByDescending(c => c.Matches)
                                .ThenBy(c => c.JobId)
                                .ToList();
        if (classes.Count == 0)
        {
            return;
        }

        PanelText.SectionBreak();
        var layout = LayOut(ClassColumns(), classes);
        DrawHeadings(layout);
        foreach (var playedClass in classes)
        {
            var left = ImGui.GetCursorPosX();
            ImGui.Dummy(Vector2.Zero);
            DrawCells(layout, playedClass, left);
        }
    }

    private static List<RowColumn<PvpClassSummary>> ClassColumns()
    {
        return
        [
            new(Language.Job, c => DefaultTagLabel.JobWidth(c.JobId), c => DefaultTagLabel.Job(c.JobId), HoldsPills: true),
            TextColumn<PvpClassSummary>(Language.MatchesPlayed, c => c.Matches.ToString()),
            TextColumn<PvpClassSummary>(Language.AverageKda, c => c.AverageKda),
        ];
    }

    private List<RowColumn<PvpMapSummary>> MapColumns()
    {
        var columns = new List<RowColumn<PvpMapSummary>>
        {
            new(Language.Map, m => DefaultTagLabel.MapWidth(m.TerritoryId, m.Name, m.IsRanked), m => DefaultTagLabel.Map(m.TerritoryId, m.Name, m.IsRanked), HoldsPills: true),
            TextColumn<PvpMapSummary>(Language.LastPlayed, m => EncounterFormat.LocalTime(m.LastPlayed)),
            TextColumn<PvpMapSummary>(Language.MatchesPlayed, m => m.Matches.ToString()),
        };
        if (this.OpenedPvpSettings?.ShowKda == true)
        {
            columns.Add(TextColumn<PvpMapSummary>(Language.AverageKda, m => m.AverageKda));
        }

        return columns;
    }

    private void DrawEncounters(PlayerView player, List<PlayerEncounterView> runs)
    {
        var encounters = Meetings.Of(runs).ToList();
        var layout = LayOut(this.OpenedRowColumns(encounters.Any(e => e.GroupedRuns != null)), encounters);
        if (this.ShowsMedals || encounters.Any(HasVisibleMarkers))
        {
            layout = layout with { MarkersX = this.MarkersX(layout, encounters) };
        }

        if (layout.MarkersX != null)
        {
            DrawHeadings(layout, (layout.EndX, Language.Job), (layout.MarkersX.Value, this.ShowsMedals ? Language.Medals : Language.Markers));
        }
        else
        {
            DrawHeadings(layout, (layout.EndX, Language.Job));
        }

        var inProgressEncounterId = ServiceContext.EncounterService.CurrentEncounter?.Id ?? 0;
        foreach (var encounter in encounters)
        {
            this.DrawEncounterRow(encounter, layout);
            if (encounter.Raid == null && encounter.GroupedRuns == null)
            {
                this.DrawEncounterMenu(player, encounter, encounter.EncounterId == inProgressEncounterId);
            }
        }
    }

    private List<RowColumn<PlayerEncounterView>> OpenedRowColumns(bool shows_groups)
    {
        var columns = new List<RowColumn<PlayerEncounterView>> { TextColumn<PlayerEncounterView>(Language.Date, e => EncounterFormat.LocalTime(e.CreatedAt)) };
        var isHuntTrain = this.OpenedDuty?.IsHuntTrain == true;
        if (isHuntTrain)
        {
            columns.Add(new(Language.Hunt, e => HuntTrainLabel.Width(e.LocationName), e => HuntTrainLabel.Pill(e.LocationName), HoldsPills: true));
        }
        else if (this.OpenedDuty?.IsFateFarm == true)
        {
            columns.Add(TextColumn<PlayerEncounterView>(Language.Zones, e => FateFarms.ZoneNames(e.EncounterId)));
            columns.Add(TextColumn<PlayerEncounterView>(Language.FatesTogether, e => FateFarms.BeatenWith(e.EncounterId, this.LastPlayerId).ToString()));
        }

        if (this.OpenedPvpSettings?.ShowKda == true)
        {
            columns.Add(TextColumn<PlayerEncounterView>(Language.Kda, e => e.MatchOutcome?.Score?.ToString() ?? string.Empty));
        }

        if (this.ShowsMapColumn)
        {
            columns.Add(new(Language.Map, e => DefaultTagLabel.MapWidth(e.TerritoryTypeId, e.LocationName, e.IsRanked), e => DefaultTagLabel.Map(e.TerritoryTypeId, e.LocationName, e.IsRanked), HoldsPills: true));
        }

        if (this.OpenedPvpSettings?.ShowMatchResult == true)
        {
            columns.Add(TextColumn<PlayerEncounterView>(Language.Placement, e => PlacingName(e.MatchOutcome?.Placing)));
        }

        columns.Add(TextColumn<PlayerEncounterView>(Language.TimeAgo, e => e.CreatedAt.ToTimeAgo()));
        if (!isHuntTrain)
        {
            columns.Add(TextColumn<PlayerEncounterView>(Language.Duration, e => e.Duration));
        }

        if (shows_groups)
        {
            columns.Add(new(Language.Group, GroupWidth, DrawGroup, HoldsPills: true));
        }

        return columns;
    }

    private static void DrawGroup(PlayerEncounterView encounter)
    {
        if (encounter.GroupedRuns != null)
        {
            RunGroupLabel.NamePill(encounter.GroupedRuns, encounter.GroupedRunCount);
        }
        else
        {
            RowText.Draw(string.Empty);
        }
    }

    private void DrawEncounterRow(PlayerEncounterView encounter, RowLayout<PlayerEncounterView> layout)
    {
        using var rowColor = ImRaii.PushColor(ImGuiCol.Text, ClearedMark.Color(this.OpenedTerritoryId), this.OpenedDutyShowsClears && encounter.Cleared);

        var left = ImGui.GetCursorPosX();
        if (DefaultTagLabel.ClickableRow($"###EncounterRow_{this.IdPrefix}_{encounter.RaidGameId}_{encounter.Id}"))
        {
            if (encounter.Raid != null)
            {
                this.Presenter.OpenEventFromPlayer(encounter.Raid);
            }
            else if (encounter.GroupedRuns != null)
            {
                this.Presenter.OpenRunGroupFromPlayer(encounter.GroupedRuns);
            }
            else
            {
                this.Presenter.OpenEncounterFromPlayer(encounter.EncounterId);
            }
        }

        if (encounter.Raid == null && encounter.GroupedRuns == null)
        {
            GlassMenu.OpenOnRightClick(this.MenuId(encounter));
        }

        DrawCells(layout, encounter, left);
        MoveTo(left, layout.EndX, false);
        DefaultTagLabel.Jobs(encounter.AllJobIds);
        if (encounter.FloorReached != null)
        {
            ImGui.SameLine();
            RowText.Draw(string.Format(Language.FloorNumber, encounter.FloorReached));
        }

        if (this.OpenedDutyShowsClears && encounter.Cleared)
        {
            ClearedMark.DrawInPillRow(this.OpenedTerritoryId);
        }

        var markerIds = VisibleMarkerIds(encounter);
        if (DefaultTagLabel.HasVisibleMarkers(markerIds))
        {
            if (layout.MarkersX != null)
            {
                MoveTo(left, layout.MarkersX.Value, false);
            }
            else
            {
                ImGui.SameLine();
            }

            DefaultTagLabel.Markers(markerIds, encounter.AllJobIds);
        }
    }

    private void DrawEncounterMenu(PlayerView player, PlayerEncounterView encounter, bool is_in_progress)
    {
        using var popup = GlassMenu.Begin(this.MenuId(encounter));
        if (!popup.Success)
        {
            return;
        }

        if (this.OpenedDutyShowsClears)
        {
            this.DrawClearedToggle(player, encounter, is_in_progress);
        }

        if (!player.IsYourCharacter && GlassMenu.Item(Language.DeleteForThisPlayer, FontAwesomeIcon.UserMinus))
        {
            this.AskToDeleteForThisPlayer(player, encounter);
        }

        using var disabled = ImRaii.Disabled(is_in_progress);
        if (GlassMenu.Item(player.IsYourCharacter ? Language.DeleteEncounter : Language.DeleteForEveryone, FontAwesomeIcon.Trash))
        {
            this.AskToDeleteForEveryone(player, encounter);
        }
    }

    private void DrawClearedToggle(PlayerView player, PlayerEncounterView encounter, bool is_in_progress)
    {
        using var disabled = ImRaii.Disabled(is_in_progress);
        if (GlassMenu.Item(encounter.Cleared ? Language.MarkAsNotCleared : Language.MarkAsCleared, encounter.Cleared ? FontAwesomeIcon.Times : FontAwesomeIcon.Check))
        {
            var isCleared = !encounter.Cleared;
            if (PlayerEncounterService.SetEncounterCleared(encounter.EncounterId, isCleared))
            {
                foreach (var changedEncounter in player.Encounters.Where(e => e.EncounterId == encounter.EncounterId))
                {
                    changedEncounter.Cleared = isCleared;
                }
            }

            this.RebuildSummaries();
        }
    }

    public void DrawFooter(bool beside_other_button)
    {
        var goBack = beside_other_button
            ? FooterButton.DrawAfterLast(Language.BackToDuties, Language.BackToDutiesTooltip)
            : FooterButton.DrawLeft(Language.BackToDuties, Language.BackToDutiesTooltip);
        if (goBack)
        {
            this.GoBack();
        }

        if (this.CanFilterToYourTeam)
        {
            ImGui.SameLine();
            if (FooterButton.DrawRight(this.ShowsOnlyYourTeam ? Language.AllMatches : Language.YourTeamOnly, this.ShowsOnlyYourTeam ? Language.AllMatchesTooltip : Language.YourTeamOnlyTooltip))
            {
                this.ShowsOnlyYourTeam = !this.ShowsOnlyYourTeam;
            }
        }
    }

    #endregion

    #region Layout

    private static float ColumnWidth(string heading)
    {
        return Math.Max(CountColumnWidth * ImGuiHelpers.GlobalScale, PanelText.HeadingWidth(heading) + (ColumnGap * ImGuiHelpers.GlobalScale));
    }

    private float MarkersX(RowLayout<PlayerEncounterView> layout, List<PlayerEncounterView> encounters)
    {
        return layout.EndX + encounters.Select(this.JobCellWidth)
                                       .Append(PanelText.HeadingWidth(Language.Job))
                                       .Max() + (RowColumnGap * ImGuiHelpers.GlobalScale);
    }

    private float JobCellWidth(PlayerEncounterView encounter)
    {
        var floorWidth = encounter.FloorReached != null ? ImGui.GetStyle().ItemSpacing.X + RowText.Width(string.Format(Language.FloorNumber, encounter.FloorReached)) : 0f;
        var clearedWidth = this.OpenedDutyShowsClears && encounter.Cleared ? ClearedMark.WidthInPillRow(this.OpenedTerritoryId) : 0f;
        return DefaultTagLabel.JobsWidth(encounter.AllJobIds) + floorWidth + clearedWidth;
    }

    private static float GroupWidth(PlayerEncounterView encounter)
    {
        return encounter.GroupedRuns != null ? RunGroupLabel.NameWidth(encounter.GroupedRuns, encounter.GroupedRunCount) : 0f;
    }

    private string MenuId(PlayerEncounterView encounter)
    {
        return $"###EncounterPopup_{this.IdPrefix}_{encounter.Id}";
    }

    #endregion

    #region Actions

    private void CloseDuty()
    {
        this.OpenedDuty = null;
        this.OpenedMap = null;
        this.IsInteractionsOpen = false;
    }

    private void GoBack()
    {
        if (this.OpenedMap != null)
        {
            this.OpenedMap = null;
        }
        else
        {
            this.CloseDuty();
        }
    }

    private void AskToDeleteForThisPlayer(PlayerView player, PlayerEncounterView encounter)
    {
        this.DeletePrompt.AskToDeleteOrBatch(string.Format(Language.DeleteForThisPlayerQuestion, player.Name), Language.BatchDeleteEncountersNote, () => this.DeleteForThisPlayer(player, encounter), () => this.Presenter.OpenBatchDelete(DeletionType.DeleteEncounters));
    }

    private void DeleteForThisPlayer(PlayerView player, PlayerEncounterView encounter)
    {
        if (PlayerEncounterService.DeletePlayerEncounter(encounter.Id))
        {
            this.RemoveFromView(player, e => e.Id == encounter.Id);
        }
    }

    private void AskToDeleteForEveryone(PlayerView player, PlayerEncounterView encounter)
    {
        this.DeletePrompt.AskToDeleteOrBatch(player.IsYourCharacter ? Language.DeleteEncounterQuestion : Language.DeleteForEveryoneQuestion, Language.BatchDeleteEncountersNote, () => this.DeleteForEveryone(player, encounter), () => this.Presenter.OpenBatchDelete(DeletionType.DeleteEncounters));
    }

    private void DeleteForEveryone(PlayerView player, PlayerEncounterView encounter)
    {
        if (PlayerEncounterService.DeleteEncounterForEveryone(encounter.EncounterId))
        {
            player.FieldOpRaids.RemoveAll(r => r.EncounterId == encounter.EncounterId);
            this.RemoveFromView(player, e => e.EncounterId == encounter.EncounterId);
        }
    }

    private void DeleteAreaForThisPlayer(PlayerView player, List<PlayerEncounterView> visits)
    {
        var deletedIds = visits.Select(v => v.Id)
                               .Where(PlayerEncounterService.DeletePlayerEncounter)
                               .ToHashSet();
        this.RemoveFromView(player, e => deletedIds.Contains(e.Id));
        this.RebuildSummaries();
    }

    private void DeleteAreaForEveryone(PlayerView player, List<PlayerEncounterView> visits)
    {
        var deletedIds = visits.Select(v => v.EncounterId)
                               .Distinct()
                               .Where(PlayerEncounterService.DeleteEncounterForEveryone)
                               .ToHashSet();
        this.RemoveFromView(player, e => deletedIds.Contains(e.EncounterId));
        this.RebuildSummaries();
    }

    private void RemoveFromView(PlayerView player, Predicate<PlayerEncounterView> is_deleted)
    {
        ServiceContext.PlayerCacheService.InvalidatePlayerGroups();
        player.Encounters.RemoveAll(is_deleted);

        while (this.OpenedDuty != null && this.EncountersInOpenedDuty(player).Count == 0)
        {
            this.GoBack();
        }
    }

    #endregion

    #region Loading

    public bool HasAnything(PlayerView player)
    {
        return DutyEncounters(player).Any(e => e.LocationType == this.DutyType) ||
               (this.DutyType == LocationType.Overworld &&
                this.PlayerInteractions.HasRows(player.Id));
    }

    private static IEnumerable<PlayerEncounterView> DutyEncounters(PlayerView player) => player.Encounters.Concat(player.FieldOpRaids);

    private static DutyKey KeyOf(PlayerEncounterView encounter)
    {
        if (encounter.IsFateFarm)
        {
            return new DutyKey(0, null, null, false, IsFateFarm: true);
        }

        if (encounter.IsHuntTrain)
        {
            return new DutyKey(0, null, null, false, IsHuntTrain: true, HuntName: HuntKind(encounter));
        }

        var mode = PvpModes.Of(encounter.TerritoryTypeId);
        return mode != null
            ? new DutyKey(0, null, mode, encounter.IsRanked)
            : new DutyKey(DeepDungeonSets.DutyTerritory(encounter.TerritoryTypeId), encounter.RaidGameId, null, false);
    }

    private static string HuntKind(PlayerEncounterView encounter) => HuntNames.IsTrain(encounter.LocationName) ? HuntNames.Trains : HuntNames.SRanks;

    private static DutySummary Summarize(IGrouping<DutyKey, PlayerEncounterView> duty_encounters)
    {
        var duty = duty_encounters.Key;
        var firstEncounter = duty_encounters.First();
        return new DutySummary(firstEncounter.TerritoryTypeId, duty.RaidGameId, NameOf(duty, firstEncounter), CategoryOf(duty, firstEncounter), ClassBreakdown.MeetingCount(duty_encounters), duty_encounters.Count(e => e.Cleared), duty.Mode, duty.IsRanked, duty.IsHuntTrain, duty.IsFateFarm);
    }

    private static string NameOf(DutyKey duty, PlayerEncounterView first_encounter)
    {
        if (duty.IsFateFarm)
        {
            return FateLabel.AllName;
        }

        if (duty.Mode != null)
        {
            return PvpModes.WithRanked(PvpModes.Name(duty.Mode.Value), duty.IsRanked);
        }

        return duty.HuntName ?? first_encounter.LocationName;
    }

    private static DutyCategory CategoryOf(DutyKey duty, PlayerEncounterView first_encounter)
    {
        if (duty.IsFateFarm)
        {
            return DutyCategory.Fate;
        }

        if (duty.IsHuntTrain)
        {
            return DutyCategory.HuntTrain;
        }

        if (first_encounter.LocationType == LocationType.Overworld)
        {
            return DutyCategory.ZoneVisit;
        }

        if (duty.Mode != null)
        {
            return DutyCategory.PvP;
        }

        return duty.RaidGameId != null ? DutyCategory.FieldOperationRaid : DutyCategories.Of(duty.TerritoryId);
    }

    private void RebuildSummaries() => this.SummarizedEncounterCount = -1;

    private int InteractionsIndex()
    {
        if (!this.HasInteractions)
        {
            return -1;
        }

        var firstPasserbyIndex = this.Summaries.FindIndex(s => s.Category == DutyCategory.ZoneVisit);
        return firstPasserbyIndex < 0 ? this.Summaries.Count : firstPasserbyIndex;
    }

    private List<PlayerEncounterView> EncountersInOpenedDuty(PlayerView player)
    {
        return DutyEncounters(player).Where(e => e.LocationType == this.DutyType &&
                                                 this.IsInOpenedDuty(e) &&
                                                 e.RaidGameId == this.OpenedDuty?.RaidGameId &&
                                                 (!this.FiltersToYourTeam ||
                                                  e.MatchOutcome?.OnYourTeam == true))
                                     .OrderByDescending(e => e.CreatedAt)
                                     .ToList();
    }

    private bool IsInOpenedDuty(PlayerEncounterView encounter)
    {
        if (this.OpenedDuty == null)
        {
            return false;
        }

        if (this.OpenedMode != null)
        {
            return PvpModes.Of(encounter.TerritoryTypeId) == this.OpenedMode &&
                   encounter.IsRanked == this.OpenedDuty.IsRanked &&
                   (this.OpenedMap == null ||
                    encounter.TerritoryTypeId == this.OpenedMap.TerritoryId);
        }

        if (this.OpenedDuty.IsFateFarm)
        {
            return encounter.IsFateFarm;
        }

        if (this.OpenedDuty.IsHuntTrain)
        {
            return encounter.IsHuntTrain && HuntKind(encounter) == this.OpenedDuty.Name;
        }

        return !encounter.IsHuntTrain &&
               !encounter.IsFateFarm &&
               DeepDungeonSets.DutyTerritory(encounter.TerritoryTypeId) == DeepDungeonSets.DutyTerritory(this.OpenedDuty.TerritoryId);
    }

    private static bool ShowsClears(DutySummary summary)
    {
        return !summary.IsHuntTrain && summary.RaidGameId != null ? DutySettings.ForRaid(summary.RaidGameId.Value).ShowClears : DutySettings.ShowsClears(summary.TerritoryId);
    }

    private static bool StayedOnOneClass(PlayerEncounterView encounter)
    {
        return encounter.AllJobIds.Select(JobRoleLookup.ResolveJob)
                                  .Distinct()
                                  .Count() == 1;
    }

    private static IReadOnlyList<uint> VisibleMarkerIds(PlayerEncounterView encounter) => MedalToggle.Visible(encounter.MarkerIds, encounter.TerritoryTypeId);

    private static bool HasVisibleMarkers(PlayerEncounterView encounter) => DefaultTagLabel.HasVisibleMarkers(VisibleMarkerIds(encounter));

    private static List<MarkerCount> MedalTotals(List<PlayerEncounterView> encounters)
    {
        return PvpMarkers.Medals.Select(m => new MarkerCount((uint)m, encounters.Count(e => e.MarkerIds.Contains((uint)m))))
                                .Where(m => m.Count > 0 && DefaultTagLabel.HasVisibleMarkers([m.MarkerId]))
                                .ToList();
    }

    private static List<MarkerCount> MarkerTotals(List<PlayerEncounterView> encounters)
    {
        return encounters.SelectMany(e => e.MarkerIds.Distinct()
                                                     .Select(m => (MarkerId: m, JobId: m == (uint)EncounterMarker.StarPlayer ? e.AllJobIds[^1] : 0)))
                         .Where(m => !PvpMarkers.IsMedal(m.MarkerId) && DefaultTagLabel.HasVisibleMarkers([m.MarkerId]))
                         .GroupBy(m => (m.MarkerId, Role: JobRoleLookup.RoleOf(m.JobId)))
                         .OrderByDescending(g => g.Key.MarkerId == GoatMarks.MarkerId)
                         .ThenByDescending(g => g.Count())
                         .ThenBy(g => g.Key.MarkerId)
                         .ThenBy(g => g.Key.Role)
                         .Select(g => new MarkerCount(g.Key.MarkerId, g.Key.MarkerId == GoatMarks.MarkerId ? null : g.Count(), g.First().JobId))
                         .ToList();
    }

    private static string PlacementText(PvpMode mode, List<PvpOutcome> results)
    {
        var placings = mode == PvpMode.Frontline ? FrontlinePlacings : TwoTeamPlacings;
        return string.Join(PlacementSeparator, placings.Select(p => $"{(p == PvpPlacing.Draw ? Language.Draws : PlacingName(p))} - {results.Count(r => r.Placing == p)}"));
    }

    private static string PlacingName(PvpPlacing? placing)
    {
        return placing switch
        {
            PvpPlacing.First => Language.FirstPlace,
            PvpPlacing.Second => Language.SecondPlace,
            PvpPlacing.Third => Language.ThirdPlace,
            PvpPlacing.Draw => Language.Draw,
            _ => string.Empty,
        };
    }

    private static string AverageKda(IEnumerable<PlayerEncounterView> encounters)
    {
        return AverageText(encounters.Select(e => e.MatchOutcome)
                                     .OfType<PvpOutcome>()) ?? string.Empty;
    }

    private static string? AverageText(IEnumerable<PvpOutcome> results)
    {
        return PvpScore.AverageText(results.Select(r => r.Score)
                                           .OfType<PvpScore>()
                                           .ToList());
    }

    #endregion

    #region Nested Classes

    private sealed record DutySummary(uint TerritoryId, uint? RaidGameId, string Name, DutyCategory Category, int Seen, int Clears, PvpMode? Mode = null, bool IsRanked = false, bool IsHuntTrain = false, bool IsFateFarm = false);

    private readonly record struct DutyKey(uint TerritoryId, uint? RaidGameId, PvpMode? Mode, bool IsRanked, bool IsHuntTrain = false, string? HuntName = null, bool IsFateFarm = false);

    private readonly record struct ListColumns(float SeenX, float ClearsX);

    private readonly record struct PvpMapSummary(uint TerritoryId, string Name, long LastPlayed, int Matches, string AverageKda, bool IsRanked);

    private readonly record struct PvpClassSummary(uint JobId, int Matches, string AverageKda);

    #endregion
}
