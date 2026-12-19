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

public class PlayerDutyComponent : ViewComponent
{
    #region Fields

    private const float CategorySpacing = 4f;
    private const float CountColumnWidth = 55f;
    private const float ColumnGap = 16f;
    private const float MinNameColumnWidth = 180f;
    private const string DeleteForThisPlayerQuestion = "Delete this encounter for {0}? Everyone else keeps it.";
    private const string DeleteForEveryoneQuestion = "Delete this Encounter? This will delete it for everyone who was in it.";
    private const string DeleteEncounterQuestion = "Delete this encounter?";
    private const string DeleteAreaForThisPlayerLabel = "Delete these visits (this player only)";
    private const string DeleteAreaForEveryoneLabel = "Delete these visits for everyone";
    private const string DeleteAreaLabel = "Delete these visits";
    private const string DeleteAreaForThisPlayerQuestion = "Delete {0}'s {1} visits to {2}? Everyone else keeps them.";
    private const string DeleteAreaForEveryoneQuestion = "Delete {0} visits to {1}? They are deleted for everyone who was in them.";
    private const string MatchesPlayedLabel = "Matches Played";
    private const string PlacementsLabel = "Placements";
    private const string AverageKdaLabel = "Average K/D/A";
    private const string EnemyTeamLabel = "Enemy Team";
    private const string YourTeamLabel = "Your Team";
    private const string YourTeamOnlyLabel = "Your Team Only";
    private const string AllMatchesLabel = "All Matches";
    private const string YourTeamOnlyTooltip = "Only show matches where they were on your team.";
    private const string AllMatchesTooltip = "Show every match again, on either team.";
    private const string KdaHeading = "K/D/A";
    private const string PlacementHeading = "Placement";
    private const string MapHeading = "Map";
    private const string HuntHeading = "Hunt";
    private const string FateZonesHeading = "Zones";
    private const string FatesTogetherHeading = "FATEs Together";
    private const string MedalsHeading = "Medals";
    private const string MarkersHeading = "Markers";
    private const string TotalMedalsHeading = "Total Medals";
    private const string TotalMarkersHeading = "Total Markers";
    private const string LastPlayedHeading = "Last Played";
    private const string DrawsLabel = "Draws";
    private const string PlacementSeparator = "   |   ";
    private static readonly PvpPlacing[] FrontlinePlacings = [PvpPlacing.First, PvpPlacing.Second, PvpPlacing.Third];
    private static readonly PvpPlacing[] TwoTeamPlacings = [PvpPlacing.First, PvpPlacing.Second, PvpPlacing.Draw];
    private static readonly Dictionary<PvpPlacing, string> PlacingNames = new()
    {
        [PvpPlacing.First] = "1st",
        [PvpPlacing.Second] = "2nd",
        [PvpPlacing.Third] = "3rd",
        [PvpPlacing.Draw] = "Draw",
    };
    private const string FloorFormat = "Floor {0}";
    private static readonly TagType RaidTagType = FieldOpEvents.TagTypeOf(EncounterEventType.FieldOpRaid)!.Value;
    private readonly IMainPresenter Presenter;
    private const string GroupHeading = "Group";
    private readonly LocationType DutyType;
    private readonly string IdPrefix;
    private readonly ConfirmPrompt DeletePrompt;
    private int LastPlayerId = -1;
    private DutySummary? OpenedDuty;
    private DutySummary? OpenedMap;
    private bool IsInteractionsOpen;
    private bool ShowsOnlyYourTeam;
    private int SummarizedEncounterCount = -1;
    private List<DutySummary> Summaries = [];
    private readonly InteractionTable PlayerInteractions = new(playerId => RepositoryContext.InteractionRepository.GetByPlayer(playerId));

    #endregion

    #region Properties

    private string SeenHeading => this.DutyType == LocationType.Overworld ? PanelLabels.TimesMetInOverworld : PanelLabels.TimesSeenInDuty;

    private bool ListShowsClears => this.Summaries.Any(ShowsClears);

    private bool OpenedDutyShowsClears => this.OpenedDuty is { } duty &&
                                          ShowsClears(duty);

    private uint OpenedTerritoryId => this.OpenedDuty?.TerritoryId ?? 0;

    private PvpTrackingSettings? OpenedPvpSettings => this.OpenedDuty?.Mode is { } mode ? PvpSettings.For(mode) : null;

    private bool ShowsMapColumn => this.OpenedDuty is { Mode: not null } &&
                                   this.OpenedMap == null;

    private bool ShowsMapList => this.OpenedDuty is { Mode: not null } &&
                                 this.OpenedMap == null &&
                                 PvpSettings.SplitsModesByMap;

    private bool CanFilterToYourTeam => this.OpenedDuty is { Mode: not null } &&
                                        this.Presenter.GetSelectedPlayer() is { IsYourCharacter: false };

    private bool FiltersToYourTeam => this.ShowsOnlyYourTeam &&
                                      this.CanFilterToYourTeam;

    private bool HasInteractions => this.DutyType == LocationType.Overworld &&
                                    this.PlayerInteractions.HasRows(this.LastPlayerId);

    private static string InteractionsName => DutyCategories.Name(DutyCategory.Interaction);

    public bool HasFooter => this.OpenedDuty != null ||
                             this.IsInteractionsOpen;

    private bool ShowsMedals => this.OpenedDuty is { Mode: not null } duty &&
                                MedalToggle.IsAvailable(duty.TerritoryId);

    #endregion

    #region Constructors

    public PlayerDutyComponent(IMainPresenter presenter, LocationType duty_type)
    {
        this.Presenter = presenter;
        this.DutyType = duty_type;
        this.IdPrefix = duty_type.ToString();
        this.DeletePrompt = new ConfirmPrompt($"##DutyDeletePrompt_{this.IdPrefix}");
    }

    #endregion

    #region Methods

    private static bool ShowsClears(DutySummary summary)
    {
        return !summary.IsHuntTrain &&
               summary.RaidGameId is { } raidId ? DutySettings.ForRaid(raidId).ShowClears : DutySettings.ShowsClears(summary.TerritoryId);
    }

    public bool HasAnything(PlayerView player)
    {
        return DutyRows(player).Any(e => e.LocationType == this.DutyType) ||
               (this.DutyType == LocationType.Overworld &&
                this.PlayerInteractions.HasRows(player.Id));
    }

    public override void Draw()
    {
        this.DeletePrompt.Draw();
        var player = this.Presenter.GetSelectedPlayer();
        if (player == null)
        {
            return;
        }

        this.ResetWhenPlayerChanged(player);

        using var child = ImRaii.Child($"###PlayerDuty_{this.IdPrefix}", new Vector2(-1, 0), false);
        if (!child.Success)
        {
            return;
        }

        this.SummarizeDuties(player);

        if (this.IsInteractionsOpen &&
            this.HasInteractions)
        {
            this.DrawInteractions();
        }
        else if (this.OpenedDuty == null)
        {
            this.DrawDutyList(player);
        }
        else
        {
            this.DrawDutyDetails(player);
        }
    }

    private void ResetWhenPlayerChanged(PlayerView player)
    {
        if (player.Id == this.LastPlayerId)
        {
            return;
        }

        this.LastPlayerId = player.Id;
        this.CloseDuty();
        this.RebuildSummaries();
    }

    private void RebuildSummaries()
    {
        this.SummarizedEncounterCount = -1;
    }

    private void SummarizeDuties(PlayerView player)
    {
        var rowCount = player.Encounters.Count + player.FieldOpRaids.Count;
        if (this.SummarizedEncounterCount == rowCount)
        {
            return;
        }

        this.SummarizedEncounterCount = rowCount;
        this.Summaries = DutyRows(player)
            .Where(e => e.LocationType == this.DutyType)
            .GroupBy(KeyOf)
            .Select(Summarize)
            .OrderBy(s => s.Category == DutyCategory.Other)
            .ThenBy(s => s.Category)
            .ThenBy(s => s.Mode)
            .ThenBy(s => s.IsRanked)
            .ThenBy(s => DutyCategories.FinderOrder(s.TerritoryId))
            .ThenBy(s => s.RaidGameId)
            .ToList();
    }

    private static DutyKey KeyOf(PlayerEncounterView encounter)
    {
        return encounter.IsFateFarm
        ? new DutyKey(0, null, null, false, IsFateFarm: true)
        : encounter.IsHuntTrain
        ? new DutyKey(0, null, null, false, true, HuntKind(encounter))
        : PvpModes.Of(encounter.TerritoryTypeId) is { } mode
        ? new DutyKey(0, null, mode, encounter.IsRanked)
        : new DutyKey(DeepDungeonSets.DutyTerritory(encounter.TerritoryTypeId), encounter.RaidGameId, null, false);
    }

    private static DutySummary Summarize(IGrouping<DutyKey, PlayerEncounterView> group)
    {
        var first = group.First();
        var name = group.Key.IsFateFarm ? FateLabel.AllName : group.Key.HuntName ?? (group.Key.Mode is { } mode ? PvpModes.WithRanked(PvpModes.Name(mode), group.Key.IsRanked) : first.LocationName);
        var category = group.Key.IsFateFarm ? DutyCategory.Fate : group.Key.IsHuntTrain ? DutyCategory.HuntTrain : first.LocationType == LocationType.Overworld ? DutyCategory.ZoneVisit : group.Key.Mode.HasValue ? DutyCategory.PvP : CategoryOf(group.Key.TerritoryId, group.Key.RaidGameId);
        return new DutySummary(first.TerritoryTypeId, group.Key.RaidGameId, name, category, ClassBreakdown.MeetingCount(group), group.Count(e => e.Cleared), group.Key.Mode, group.Key.IsRanked, group.Key.IsHuntTrain, group.Key.IsFateFarm);
    }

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

    private static IEnumerable<PlayerEncounterView> DutyRows(PlayerView player)
    {
        return player.Encounters.Concat(player.FieldOpRaids);
    }

    private static DutyCategory CategoryOf(uint territory_id, uint? raid_game_id)
    {
        return raid_game_id.HasValue ? DutyCategory.FieldOperationRaid : DutyCategories.Of(territory_id);
    }

    private static void DrawDutyPill(DutySummary summary)
    {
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
        else if (summary.RaidGameId is { } raidGameId)
        {
            DefaultTagLabel.Default(RaidTagType, raidGameId, summary.Name);
        }
        else if (summary.Mode.HasValue)
        {
            DefaultTagLabel.PvpMode(summary.TerritoryId, summary.Name);
        }
        else
        {
            DefaultTagLabel.Duty(summary.TerritoryId, summary.Name);
        }
    }

    private static void DrawDutyHeading(DutySummary summary)
    {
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
        else if (summary.RaidGameId is { } raidGameId)
        {
            DefaultTagLabel.Heading(RaidTagType, raidGameId, summary.Name);
        }
        else if (summary.Mode.HasValue)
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
    }

    private void DrawDutyList(PlayerView player)
    {
        if (this.Summaries.Count == 0 &&
            !this.HasInteractions)
        {
            ImGui.TextUnformatted(Language.NoEncountersMessage);
            return;
        }

        var columns = this.CalculateListColumns(this.ListShowsClears);
        this.DrawListHeadings(columns, this.ListShowsClears);

        var interactionsIndex = this.InteractionsIndex();
        for (var index = 0; index < this.Summaries.Count; index++)
        {
            if (index == interactionsIndex)
            {
                this.DrawInteractionsRow(columns, index > 0);
            }

            if (this.StartsNewCategory(index))
            {
                this.DrawCategoryLabel(index, index > 0 ||
                                              index == interactionsIndex);
            }

            var summary = this.Summaries[index];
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

    private int InteractionsIndex()
    {
        if (!this.HasInteractions)
        {
            return -1;
        }

        var firstPasserbyIndex = this.Summaries.FindIndex(summary => summary.Category == DutyCategory.ZoneVisit);
        return firstPasserbyIndex < 0 ? this.Summaries.Count : firstPasserbyIndex;
    }

    private void DrawInteractionsRow(ListColumns columns, bool has_row_above)
    {
        DrawCategoryLabel(InteractionsName, has_row_above);
        if (DefaultTagLabel.Row($"###DutyRow_{this.IdPrefix}_Interactions"))
        {
            this.IsInteractionsOpen = true;
        }

        InteractionLabel.Pill(InteractionsName);
        ImGui.SameLine(columns.SeenX);
        DefaultTagLabel.TextCenteredUnder(this.SeenHeading, this.PlayerInteractions.EncounterCount.ToString());
    }

    private void DrawInteractions()
    {
        InteractionLabel.Heading(InteractionsName);
        PanelText.SectionBreak();
        this.PlayerInteractions.DrawEncounterList(true, this.Presenter.OpenEncounterFromPlayer);
    }

    private bool StartsNewCategory(int index)
    {
        return index == 0 ||
               this.Summaries[index].Category != this.Summaries[index - 1].Category;
    }

    private void DrawCategoryLabel(int index, bool has_row_above)
    {
        DrawCategoryLabel(DutyCategories.Name(this.Summaries[index].Category), has_row_above);
    }

    private static void DrawCategoryLabel(string name, bool has_row_above)
    {
        if (has_row_above)
        {
            ImGuiHelpers.ScaledDummy(CategorySpacing);
        }

        ImGui.TextDisabled(name);
    }

    private ListColumns CalculateListColumns(bool shows_clears)
    {
        var seenWidth = ColumnWidth(this.SeenHeading);
        var clearsWidth = ColumnWidth(PanelLabels.DutyCompletions);
        var rightEdge = ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X;
        var clearsX = rightEdge - clearsWidth;
        var seenX = shows_clears ? clearsX - seenWidth : rightEdge - seenWidth;

        seenX = Math.Max(seenX, MinNameColumnWidth * ImGuiHelpers.GlobalScale);
        clearsX = Math.Max(clearsX, seenX + seenWidth);
        return new ListColumns(seenX, clearsX);
    }

    private static float ColumnWidth(string heading)
    {
        return Math.Max(CountColumnWidth * ImGuiHelpers.GlobalScale, PanelText.HeadingWidth(heading) + (ColumnGap * ImGuiHelpers.GlobalScale));
    }

    private void DrawListHeadings(ListColumns columns, bool shows_clears)
    {
        PanelText.Heading(Language.Location);
        ImGui.SameLine(columns.SeenX);
        PanelText.Heading(this.SeenHeading);

        if (!shows_clears)
        {
            return;
        }

        ImGui.SameLine(columns.ClearsX);
        PanelText.Heading(PanelLabels.DutyCompletions);
    }

    private bool DrawSummaryRow(DutySummary summary, string id, ListColumns columns, string? menu_id = null)
    {
        var clicked = DefaultTagLabel.Row(id);
        if (menu_id != null)
        {
            GlassMenu.OpenOnRightClick(menu_id);
        }
        DrawDutyPill(summary);
        ImGui.SameLine(columns.SeenX);
        DefaultTagLabel.TextCenteredUnder(this.SeenHeading, summary.Seen.ToString());

        if (ShowsClears(summary))
        {
            ImGui.SameLine(columns.ClearsX);
            DefaultTagLabel.TextCenteredUnder(PanelLabels.DutyCompletions, summary.Clears.ToString());
        }

        return clicked;
    }

    public void DrawFooter(bool beside_other_button)
    {
        var goBack = beside_other_button
            ? Helper.FooterButtonAfter(PanelLabels.BackToDuties, PanelLabels.BackToDutiesTooltip)
            : Helper.FooterButtonLeft(PanelLabels.BackToDuties, PanelLabels.BackToDutiesTooltip);
        if (goBack)
        {
            this.GoBack();
        }

        if (!this.CanFilterToYourTeam)
        {
            return;
        }

        ImGui.SameLine();
        if (Helper.FooterButton(this.ShowsOnlyYourTeam ? AllMatchesLabel : YourTeamOnlyLabel, this.ShowsOnlyYourTeam ? AllMatchesTooltip : YourTeamOnlyTooltip))
        {
            this.ShowsOnlyYourTeam = !this.ShowsOnlyYourTeam;
        }
    }

    private void DrawDutyDetails(PlayerView player)
    {
        if (this.OpenedDuty is not { } duty)
        {
            return;
        }

        DrawDutyHeading(this.OpenedMap ?? duty);
        var encounters = this.EncountersInOpenedDuty(player);
        PanelText.SectionBreak();
        this.DrawTotals(encounters);
        this.DrawClasses(encounters);
        PanelText.SectionBreak();
        if (this.ShowsMapList)
        {
            this.DrawMapRows(encounters);
        }
        else
        {
            this.DrawEncounters(player, encounters);
        }
    }

    private void DrawClasses(List<PlayerEncounterView> encounters)
    {
        if (this.DutyType == LocationType.Overworld)
        {
            return;
        }

        if (this.OpenedPvpSettings is not { ShowKda: true })
        {
            ClassBreakdown.Draw(ClassBreakdown.JobsPerMeeting(encounters));
            return;
        }

        DrawClassRows(ClassRows(encounters));
    }

    private static void DrawClassRows(List<ClassRow> classes)
    {
        if (classes.Count == 0)
        {
            return;
        }

        PanelText.SectionBreak();
        var layout = LayOut(ClassColumns(), classes);
        DrawHeadings(layout);
        foreach (var row in classes)
        {
            var left = ImGui.GetCursorPosX();
            ImGui.Dummy(Vector2.Zero);
            DrawCells(layout, row, left);
        }
    }

    private static List<ClassRow> ClassRows(List<PlayerEncounterView> encounters)
    {
        return encounters
        .Where(StayedOnOneClass)
        .GroupBy(e => JobRoleData.ResolveJob(e.AllJobIds[0]))
        .Select(g => new ClassRow(g.Key, g.Count(), AverageText(g.Select(e => e.Pvp)
                                                                 .OfType<PvpMatchResult>()) ?? string.Empty))
        .OrderByDescending(r => r.Matches)
        .ThenBy(r => r.JobId)
        .ToList();
    }

    private static bool StayedOnOneClass(PlayerEncounterView encounter)
    {
        return encounter.AllJobIds.Select(JobRoleData.ResolveJob)
                                  .Distinct()
                                  .Count() == 1;
    }

    private static List<RowColumn<ClassRow>> ClassColumns()
    {
        return [
        new(Language.Job, row => DefaultTagLabel.JobWidth(row.JobId), row => DefaultTagLabel.Job(row.JobId), HoldsPills: true),
        TextColumn<ClassRow>(MatchesPlayedLabel, row => row.Matches.ToString()),
        TextColumn<ClassRow>(AverageKdaLabel, row => row.AverageKda),
    ];
    }

    private void DrawEncounters(PlayerView player, List<PlayerEncounterView> runs)
    {
        var encounters = Meetings.Of(runs).ToList();
        var layout = LayOut(this.OpenedRowColumns(encounters.Any(e => e.Farm != null)), encounters);
        if (this.ShowsMedals ||
            encounters.Any(HasVisibleMarkers))
        {
            layout = layout with { MarkersX = this.MarkersX(layout, encounters) };
        }

        if (layout.MarkersX is { } markersX)
        {
            DrawHeadings(layout, (layout.EndX, Language.Job), (markersX, this.ShowsMedals ? MedalsHeading : MarkersHeading));
        }
        else
        {
            DrawHeadings(layout, (layout.EndX, Language.Job));
        }

        this.DrawEncounterRows(player, encounters, layout);
    }

    private static IReadOnlyList<uint> VisibleMarkerIds(PlayerEncounterView encounter)
    {
        return MedalToggle.Visible(encounter.MarkerIds, encounter.TerritoryTypeId);
    }

    private static bool HasVisibleMarkers(PlayerEncounterView encounter)
    {
        return DefaultTagLabel.HasVisibleMarkers(VisibleMarkerIds(encounter));
    }

    private float MarkersX(RowLayout<PlayerEncounterView> layout, List<PlayerEncounterView> encounters)
    {
        return layout.EndX + encounters.Select(this.JobCellWidth)
                                       .Append(PanelText.HeadingWidth(Language.Job))
                                       .Max() + (RowColumnGap * ImGuiHelpers.GlobalScale);
    }

    private float JobCellWidth(PlayerEncounterView encounter)
    {
        var floorWidth = encounter.FloorReached is { } floor ? ImGui.GetStyle().ItemSpacing.X + DefaultTagLabel.TextWidth(string.Format(FloorFormat, floor)) : 0f;
        var clearedWidth = this.OpenedDutyShowsClears &&
                           encounter.Cleared ? ClearedMark.WidthInPillRow(this.OpenedTerritoryId) : 0f;
        return DefaultTagLabel.JobsWidth(encounter.AllJobIds) + floorWidth + clearedWidth;
    }

    private void DrawMapRows(List<PlayerEncounterView> encounters)
    {
        var maps = MapRows(encounters);
        var layout = LayOut(this.MapColumns(), maps);
        DrawHeadings(layout);
        for (var index = 0; index < maps.Count; index++)
        {
            var left = ImGui.GetCursorPosX();
            if (DefaultTagLabel.Row($"###MapRow_{this.IdPrefix}_{index}"))
            {
                this.OpenedMap = new DutySummary(maps[index].TerritoryId, null, maps[index].Name, DutyCategory.PvP, maps[index].Matches, 0, IsRanked: maps[index].IsRanked);
            }

            DrawCells(layout, maps[index], left);
        }
    }

    private static List<MapRow> MapRows(List<PlayerEncounterView> encounters)
    {
        return encounters
        .GroupBy(e => (e.TerritoryTypeId, e.IsRanked))
        .Select(g => new MapRow(g.Key.TerritoryTypeId, g.First()
                                                        .LocationName, g.Max(e => e.CreatedAt), g.Count(), AverageText(g.Select(e => e.Pvp)
                                                                                                                        .OfType<PvpMatchResult>()) ?? string.Empty, g.Key.IsRanked))
        .OrderByDescending(m => m.LastPlayed)
        .ToList();
    }

    private List<RowColumn<MapRow>> MapColumns()
    {
        var columns = new List<RowColumn<MapRow>>
        {
            new(MapHeading, map => DefaultTagLabel.MapWidth(map.TerritoryId, map.Name, map.IsRanked), map => DefaultTagLabel.Map(map.TerritoryId, map.Name, map.IsRanked), HoldsPills: true),
            TextColumn<MapRow>(LastPlayedHeading, map => EncounterFormat.LocalTime(map.LastPlayed)),
            TextColumn<MapRow>(MatchesPlayedLabel, map => map.Matches.ToString()),
        };
        if (this.OpenedPvpSettings is { ShowKda: true })
        {
            columns.Add(TextColumn<MapRow>(AverageKdaLabel, map => map.AverageKda));
        }

        return columns;
    }

    private List<PlayerEncounterView> EncountersInOpenedDuty(PlayerView player)
    {
        return DutyRows(player)
        .Where(e => e.LocationType == this.DutyType &&
                    this.IsInOpenedDuty(e) &&
                    e.RaidGameId == this.OpenedDuty?.RaidGameId &&
                    this.IsShownForTeamFilter(e))
        .OrderByDescending(e => e.CreatedAt)
        .ToList();
    }

    private bool IsShownForTeamFilter(PlayerEncounterView encounter)
    {
        return !this.FiltersToYourTeam ||
               encounter.Pvp is { OnYourTeam: true };
    }

    private bool IsInOpenedDuty(PlayerEncounterView encounter)
    {
        return this.OpenedDuty switch
        {
            { Mode: { } mode } pvpDuty => PvpModes.Of(encounter.TerritoryTypeId) == mode &&
                                          encounter.IsRanked == pvpDuty.IsRanked &&
                                          (this.OpenedMap is not { } map ||
                                           encounter.TerritoryTypeId == map.TerritoryId),
            { IsFateFarm: true } => encounter.IsFateFarm,
            { IsHuntTrain: true } duty => encounter.IsHuntTrain &&
                                          HuntKind(encounter) == duty.Name,
            { } duty => !encounter.IsHuntTrain &&
                        !encounter.IsFateFarm &&
                        DeepDungeonSets.DutyTerritory(encounter.TerritoryTypeId) == DeepDungeonSets.DutyTerritory(duty.TerritoryId),
            _ => false,
        };
    }

    private void DrawTotals(List<PlayerEncounterView> encounters)
    {
        var start = ImGui.GetCursorPos();
        var markersBottom = this.DrawMarkerTotals(encounters);
        ImGui.SetCursorPos(start);
        this.DrawCounts(encounters);
        if (ImGui.GetCursorPosY() >= markersBottom)
        {
            return;
        }

        ImGui.SetCursorPosY(markersBottom);
        ImGui.Dummy(Vector2.Zero);
    }

    private float DrawMarkerTotals(List<PlayerEncounterView> encounters)
    {
        var start = ImGui.GetCursorPos();
        var bottom = start.Y;
        if (this.ShowsMedals &&
            MedalTotals(encounters) is { Count: > 0 } medals)
        {
            bottom = MarkerCounts.DrawRightAligned(TotalMedalsHeading, medals);
        }

        if (MarkerTotals(encounters) is not { Count: > 0 } markers)
        {
            return bottom;
        }

        ImGui.SetCursorPos(start with { Y = bottom });
        return MarkerCounts.DrawRightAligned(TotalMarkersHeading, markers);
    }

    private void DrawCounts(List<PlayerEncounterView> encounters)
    {
        if (this.OpenedDuty?.Mode is { } mode)
        {
            DrawPvpTotals(mode, encounters);
            return;
        }

        PanelText.LabelValue(this.SeenHeading, ClassBreakdown.MeetingCount(encounters).ToString());

        if (this.OpenedDutyShowsClears)
        {
            PanelText.LabelValue(PanelLabels.DutyCompletions, encounters.Count(e => e.Cleared)
                                                                        .ToString());
        }
    }

    private static void DrawPvpTotals(PvpMode mode, List<PlayerEncounterView> encounters)
    {
        var settings = PvpSettings.For(mode);
        var results = encounters.Select(e => e.Pvp)
                                .OfType<PvpMatchResult>()
                                .ToList();
        PanelText.LabelValue(MatchesPlayedLabel, encounters.Count.ToString());
        if (settings.ShowMatchResult)
        {
            PanelText.LabelValue(PlacementsLabel, PlacementText(mode, results));
        }

        if (settings.ShowKda)
        {
            DrawAverageKda(results);
        }
    }

    private static List<MarkerCount> MedalTotals(List<PlayerEncounterView> encounters)
    {
        return PvpMarkers.Medals
            .Select(m => new MarkerCount((uint)m, encounters.Count(e => e.MarkerIds.Contains((uint)m))))
            .Where(t => t.Count > 0 &&
                        IsShown(t.MarkerId))
            .ToList();
    }

    private static List<MarkerCount> MarkerTotals(List<PlayerEncounterView> encounters)
    {
        return encounters
            .SelectMany(e => e.MarkerIds.Distinct()
                                        .Select(m => (MarkerId: m, JobId: StarJob(e, m))))
            .Where(g => !PvpMarkers.IsMedal(g.MarkerId) &&
                        IsShown(g.MarkerId))
            .GroupBy(g => (g.MarkerId, Role: JobRoleData.RoleOf(g.JobId)))
            .OrderByDescending(g => g.Key.MarkerId == GoatMarks.MarkerId)
            .ThenByDescending(g => g.Count())
            .ThenBy(g => g.Key.MarkerId)
            .ThenBy(g => g.Key.Role)
            .Select(g => new MarkerCount(g.Key.MarkerId, g.Key.MarkerId == GoatMarks.MarkerId ? null : g.Count(), g.First()
                                                                                                                   .JobId))
            .ToList();
    }

    private static bool IsShown(uint marker_id)
    {
        return DefaultTagLabel.HasVisibleMarkers([marker_id]);
    }

    private static uint StarJob(PlayerEncounterView encounter, uint marker_id)
    {
        return marker_id == (uint)EncounterMarker.StarPlayer ? encounter.AllJobIds[^1] : 0;
    }

    private static string PlacementText(PvpMode mode, List<PvpMatchResult> results)
    {
        var placings = mode == PvpMode.Frontline ? FrontlinePlacings : TwoTeamPlacings;
        return string.Join(PlacementSeparator, placings.Select(p => $"{SummaryName(p)} - {results.Count(r => r.Placing == p)}"));
    }

    private static string SummaryName(PvpPlacing placing)
    {
        return placing == PvpPlacing.Draw ? DrawsLabel : PlacingNames[placing];
    }

    private static void DrawAverageKda(List<PvpMatchResult> results)
    {
        if (AverageText(results) is not { } total)
        {
            return;
        }

        PanelText.LabelValue(AverageKdaLabel, total);
        if (AverageText(results.Where(r => !r.OnYourTeam)) is not { } enemy ||
            AverageText(results.Where(r => r.OnYourTeam)) is not { } yours)
        {
            return;
        }

        using var indent = ImRaii.PushIndent();
        PanelText.LabelValue(EnemyTeamLabel, enemy);
        PanelText.LabelValue(YourTeamLabel, yours);
    }

    private static string? AverageText(IEnumerable<PvpMatchResult> results)
    {
        return PvpScore.AverageText(results.Select(r => r.Score)
                                           .OfType<PvpScore>()
                                           .ToList());
    }

    private static string HuntKind(PlayerEncounterView encounter)
    {
        return HuntNames.IsTrain(encounter.LocationName) ? HuntNames.Trains : HuntNames.SRanks;
    }

    private static RowColumn<PlayerEncounterView> HuntColumn()
    {
        return new(HuntHeading, encounter => HuntTrainLabel.Width(encounter.LocationName), encounter => HuntTrainLabel.Pill(encounter.LocationName), HoldsPills: true);
    }

    private static RowColumn<PlayerEncounterView> FateZonesColumn()
    {
        return TextColumn<PlayerEncounterView>(FateZonesHeading, encounter => FateFarms.ZoneNames(encounter.EncounterId));
    }

    private RowColumn<PlayerEncounterView> FatesTogetherColumn()
    {
        return TextColumn<PlayerEncounterView>(FatesTogetherHeading, encounter => this.FatesTogether(encounter).ToString());
    }

    private int FatesTogether(PlayerEncounterView encounter)
    {
        return FateFarms.BeatenWith(encounter.EncounterId, this.LastPlayerId);
    }

    private static RowColumn<PlayerEncounterView> MapColumn()
    {
        return new(MapHeading, encounter => DefaultTagLabel.MapWidth(encounter.TerritoryTypeId, encounter.LocationName, encounter.IsRanked), encounter => DefaultTagLabel.Map(encounter.TerritoryTypeId, encounter.LocationName, encounter.IsRanked), HoldsPills: true);
    }

    private static RowColumn<PlayerEncounterView> GroupColumn()
    {
        return new(GroupHeading, GroupWidth, DrawGroup, HoldsPills: true);
    }

    private static float GroupWidth(PlayerEncounterView encounter)
    {
        return encounter.Farm is { } farm ? FarmPartyLabel.NameWidth(farm, encounter.FarmRunCount) : 0f;
    }

    private static void DrawGroup(PlayerEncounterView encounter)
    {
        if (encounter.Farm is { } farm)
        {
            FarmPartyLabel.NamePill(farm, encounter.FarmRunCount);
        }
        else
        {
            DefaultTagLabel.Text(string.Empty);
        }
    }

    private List<RowColumn<PlayerEncounterView>> OpenedRowColumns(bool shows_groups)
    {
        var columns = new List<RowColumn<PlayerEncounterView>> { TextColumn<PlayerEncounterView>(PanelLabels.Date, encounter => EncounterFormat.LocalTime(encounter.CreatedAt)) };
        if (this.OpenedDuty is { IsHuntTrain: true })
        {
            columns.Add(HuntColumn());
        }

        if (this.OpenedDuty is { IsFateFarm: true })
        {
            columns.AddRange([FateZonesColumn(), this.FatesTogetherColumn()]);
        }

        if (this.OpenedPvpSettings is { } settings)
        {
            if (settings.ShowKda)
            {
                columns.Add(TextColumn<PlayerEncounterView>(KdaHeading, encounter => encounter.Pvp?.Score?.ToString() ?? string.Empty));
            }

            if (this.ShowsMapColumn)
            {
                columns.Add(MapColumn());
            }

            if (settings.ShowMatchResult)
            {
                columns.Add(TextColumn<PlayerEncounterView>(PlacementHeading, encounter => encounter.Pvp?.Placing is { } placing ? PlacingNames[placing] : string.Empty));
            }
        }

        columns.Add(TextColumn<PlayerEncounterView>(PanelLabels.TimeAgo, encounter => encounter.CreatedAt.ToTimeSpan()));
        if (this.OpenedDuty is not { IsHuntTrain: true })
        {
            columns.Add(TextColumn<PlayerEncounterView>(Language.Duration, encounter => encounter.Duration));
        }

        if (shows_groups)
        {
            columns.Add(GroupColumn());
        }

        return columns;
    }

    private void DrawEncounterRows(PlayerView player, List<PlayerEncounterView> encounters, RowLayout<PlayerEncounterView> layout)
    {
        var inProgressEncounterId = ServiceContext.EncounterService.CurrentEncounter?.Id ?? 0;

        foreach (var encounter in encounters)
        {
            this.DrawEncounterRow(encounter, layout);
            if (encounter.Raid == null &&
                encounter.Farm == null)
            {
                this.DrawEncounterMenu(player, encounter, encounter.EncounterId == inProgressEncounterId);
            }
        }
    }

    private void DrawEncounterRow(PlayerEncounterView encounter, RowLayout<PlayerEncounterView> layout)
    {
        using var rowColor = ImRaii.PushColor(ImGuiCol.Text, ClearedMark.Color(this.OpenedTerritoryId), this.OpenedDutyShowsClears &&
                                                                                                        encounter.Cleared);

        var left = ImGui.GetCursorPosX();
        if (DefaultTagLabel.Row($"###EncounterRow_{this.IdPrefix}_{encounter.RaidGameId}_{encounter.Id}"))
        {
            this.OpenRow(encounter);
        }

        if (encounter.Raid == null &&
            encounter.Farm == null)
        {
            GlassMenu.OpenOnRightClick(this.MenuId(encounter));
        }

        DrawCells(layout, encounter, left);
        MoveTo(left, layout.EndX, false);
        DefaultTagLabel.Jobs(encounter.AllJobIds);
        if (encounter.FloorReached is { } floor)
        {
            ImGui.SameLine();
            DefaultTagLabel.Text(string.Format(FloorFormat, floor));
        }

        if (this.OpenedDutyShowsClears &&
            encounter.Cleared)
        {
            ClearedMark.DrawInPillRow(this.OpenedTerritoryId);
        }

        var markerIds = VisibleMarkerIds(encounter);
        if (!DefaultTagLabel.HasVisibleMarkers(markerIds))
        {
            return;
        }

        if (layout.MarkersX is { } markersX)
        {
            MoveTo(left, markersX, false);
        }
        else
        {
            ImGui.SameLine();
        }

        DefaultTagLabel.Markers(markerIds, encounter.AllJobIds);
    }

    private void OpenRow(PlayerEncounterView encounter)
    {
        if (encounter.Raid is { } raid)
        {
            this.Presenter.OpenEventFromPlayer(raid);
        }
        else if (encounter.Farm is { } farm)
        {
            this.Presenter.OpenFarmFromPlayer(farm);
        }
        else
        {
            this.Presenter.OpenEncounterFromPlayer(encounter.EncounterId);
        }
    }

    private string MenuId(PlayerEncounterView encounter)
    {
        return $"###EncounterPopup_{this.IdPrefix}_{encounter.Id}";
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

        if (!player.IsYourCharacter &&
            GlassMenu.Item(PanelLabels.DeleteForThisPlayer, FontAwesomeIcon.UserMinus))
        {
            this.AskToDeleteForThisPlayer(player, encounter);
        }

        using var disabled = ImRaii.Disabled(is_in_progress);
        if (GlassMenu.Item(player.IsYourCharacter ? PanelLabels.DeleteEncounter : PanelLabels.DeleteForEveryone, FontAwesomeIcon.Trash))
        {
            this.AskToDeleteForEveryone(player, encounter);
        }
    }

    private void DrawClearedToggle(PlayerView player, PlayerEncounterView encounter, bool is_in_progress)
    {
        using var disabled = ImRaii.Disabled(is_in_progress);
        var label = encounter.Cleared ? PanelLabels.MarkAsNotCleared : PanelLabels.MarkAsCleared;
        if (GlassMenu.Item(label, encounter.Cleared ? FontAwesomeIcon.Times : FontAwesomeIcon.Check))
        {
            this.SetCleared(player, encounter, !encounter.Cleared);
        }
    }

    private void SetCleared(PlayerView player, PlayerEncounterView encounter, bool cleared)
    {
        if (encounter.Raid is { } raid)
        {
            SetRaidCleared(player, raid.Id, cleared);
        }
        else if (PlayerEncounterService.SetEncounterCleared(encounter.EncounterId, cleared))
        {
            SetRowsCleared(player.Encounters.Where(e => e.EncounterId == encounter.EncounterId), cleared);
        }

        this.RebuildSummaries();
    }

    private static void SetRaidCleared(PlayerView player, int raid_id, bool cleared)
    {
        FieldOpEvents.SetCleared(raid_id, cleared);
        SetRowsCleared(player.FieldOpRaids.Where(r => r.Raid?.Id == raid_id), cleared);
    }

    private static void SetRowsCleared(IEnumerable<PlayerEncounterView> rows, bool cleared)
    {
        foreach (var row in rows)
        {
            row.Cleared = cleared;
        }
    }

    private void AskToDeleteForThisPlayer(PlayerView player, PlayerEncounterView encounter) =>
        this.DeletePrompt.AskToDeleteOrBatch(string.Format(DeleteForThisPlayerQuestion, player.Name), ConfirmPrompt.EncountersName, () => this.DeleteForThisPlayer(player, encounter), () => this.Presenter.OpenBatchDelete(DataActionType.DeleteEncounters));

    private void AskToDeleteForEveryone(PlayerView player, PlayerEncounterView encounter) =>
        this.DeletePrompt.AskToDeleteOrBatch(player.IsYourCharacter ? DeleteEncounterQuestion : DeleteForEveryoneQuestion, ConfirmPrompt.EncountersName, () => this.DeleteForEveryone(player, encounter), () => this.Presenter.OpenBatchDelete(DataActionType.DeleteEncounters));

    private void DeleteForThisPlayer(PlayerView player, PlayerEncounterView encounter)
    {
        if (PlayerEncounterService.DeletePlayerEncounter(encounter.Id))
        {
            this.RemoveFromView(player, e => e.Id == encounter.Id);
        }
    }

    private void DeleteForEveryone(PlayerView player, PlayerEncounterView encounter)
    {
        if (!PlayerEncounterService.DeleteEncounterForEveryone(encounter.EncounterId))
        {
            return;
        }

        player.FieldOpRaids.RemoveAll(raid => raid.EncounterId == encounter.EncounterId);
        this.RemoveFromView(player, e => e.EncounterId == encounter.EncounterId);
    }

    private void DrawAreaMenu(PlayerView player, DutySummary area, string menu_id)
    {
        using var popup = GlassMenu.Begin(menu_id);
        if (popup.Success)
        {
            var visits = player.Encounters
                .Where(e => e.LocationType == LocationType.Overworld)
                .Where(e => !e.IsHuntTrain)
                .Where(e => !e.IsFateFarm)
                .Where(e => e.TerritoryTypeId == area.TerritoryId)
                .ToList();
            if (!player.IsYourCharacter &&
                GlassMenu.Item(DeleteAreaForThisPlayerLabel, FontAwesomeIcon.UserMinus))
            {
                this.DeletePrompt.AskToDelete(string.Format(DeleteAreaForThisPlayerQuestion, player.Name, visits.Count, area.Name), () => this.DeleteAreaForThisPlayer(player, visits));
            }

            if (GlassMenu.Item(player.IsYourCharacter ? DeleteAreaLabel : DeleteAreaForEveryoneLabel, FontAwesomeIcon.Trash))
            {
                this.DeletePrompt.AskToDelete(string.Format(DeleteAreaForEveryoneQuestion, visits.Count, area.Name), () => this.DeleteAreaForEveryone(player, visits));
            }
        }
    }

    private void DeleteAreaForThisPlayer(PlayerView player, List<PlayerEncounterView> visits)
    {
        var deletedIds = visits
            .Where(v => PlayerEncounterService.DeletePlayerEncounter(v.Id))
            .Select(v => v.Id)
            .ToHashSet();
        this.RemoveFromView(player, e => deletedIds.Contains(e.Id));
        this.RebuildSummaries();
    }

    private void DeleteAreaForEveryone(PlayerView player, List<PlayerEncounterView> visits)
    {
        var deletedIds = visits
            .Select(v => v.EncounterId)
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

        while (this.OpenedDuty != null &&
               this.EncountersInOpenedDuty(player).Count == 0)
        {
            this.GoBack();
        }
    }

    #endregion

    #region Nested Classes

    private readonly record struct DutySummary(uint TerritoryId, uint? RaidGameId, string Name, DutyCategory Category, int Seen, int Clears, PvpMode? Mode = null, bool IsRanked = false, bool IsHuntTrain = false, bool IsFateFarm = false);

    private readonly record struct DutyKey(uint TerritoryId, uint? RaidGameId, PvpMode? Mode, bool IsRanked, bool IsHuntTrain = false, string? HuntName = null, bool IsFateFarm = false);

    private readonly record struct ListColumns(float SeenX, float ClearsX);

    private readonly record struct MapRow(uint TerritoryId, string Name, long LastPlayed, int Matches, string AverageKda, bool IsRanked);

    private readonly record struct ClassRow(uint JobId, int Matches, string AverageKda);

    #endregion
}
