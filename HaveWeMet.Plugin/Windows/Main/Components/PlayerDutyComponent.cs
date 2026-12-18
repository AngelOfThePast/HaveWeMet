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
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;
using HaveWeMet.Resource;
using HaveWeMet.Windows.Components;
using HaveWeMet.Windows.Helpers;
using HaveWeMet.Windows.Main.Presenters;
using HaveWeMet.Windows.ViewModels;
using static HaveWeMet.Windows.Components.RowTable;

namespace HaveWeMet.Windows.Main.Components;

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

    private string SeenHeading => DutyType == LocationType.Overworld ? PanelLabels.TimesMetInOverworld : PanelLabels.TimesSeenInDuty;

    private bool ListShowsClears => Summaries.Any(ShowsClears);

    private bool OpenedDutyShowsClears => OpenedDuty is { } duty && ShowsClears(duty);

    private uint OpenedTerritoryId => OpenedDuty?.TerritoryId ?? 0;

    private PvpTrackingSettings? OpenedPvpSettings => OpenedDuty?.Mode is { } mode ? PvpSettings.For(mode) : null;

    private bool ShowsMapColumn => OpenedDuty is { Mode: not null } && OpenedMap == null;

    private bool ShowsMapList => OpenedDuty is { Mode: not null } && OpenedMap == null && PvpSettings.SplitsModesByMap;

    private bool CanFilterToYourTeam => OpenedDuty is { Mode: not null } && Presenter.GetSelectedPlayer() is { IsYourCharacter: false };

    private bool FiltersToYourTeam => ShowsOnlyYourTeam && CanFilterToYourTeam;

    private bool HasInteractions => DutyType == LocationType.Overworld && PlayerInteractions.HasRows(LastPlayerId);

    private static string InteractionsName => DutyCategories.Name(DutyCategory.Interaction);

    public bool HasFooter => OpenedDuty != null || IsInteractionsOpen;

    private bool ShowsMedals => OpenedDuty is { Mode: not null } duty && MedalToggle.IsAvailable(duty.TerritoryId);

    #endregion

    #region Constructors

    public PlayerDutyComponent(IMainPresenter presenter, LocationType dutyType)
    {
        Presenter = presenter;
        DutyType = dutyType;
        IdPrefix = dutyType.ToString();
        DeletePrompt = new ConfirmPrompt($"##DutyDeletePrompt_{IdPrefix}");
    }

    #endregion

    #region Methods

    private static bool ShowsClears(DutySummary summary) =>
        !summary.IsHuntTrain && summary.RaidGameId is { } raidId ? DutySettings.ForRaid(raidId).ShowClears : DutySettings.ShowsClears(summary.TerritoryId);

    public override void Draw()
    {
        DeletePrompt.Draw();
        var player = Presenter.GetSelectedPlayer();
        if (player == null)
        {
            return;
        }

        ResetWhenPlayerChanged(player);

        using var child = ImRaii.Child($"###PlayerDuty_{IdPrefix}", new Vector2(-1, 0), false);
        if (!child.Success)
        {
            return;
        }

        SummarizeDuties(player);

        if (IsInteractionsOpen && HasInteractions)
        {
            DrawInteractions();
        }
        else if (OpenedDuty == null)
        {
            this.DrawDutyList(player);
        }
        else
        {
            DrawDutyDetails(player);
        }
    }

    private void ResetWhenPlayerChanged(PlayerView player)
    {
        if (player.Id == LastPlayerId)
        {
            return;
        }

        LastPlayerId = player.Id;
        CloseDuty();
        RebuildSummaries();
    }

    private void RebuildSummaries() => SummarizedEncounterCount = -1;

    private void SummarizeDuties(PlayerView player)
    {
        var rowCount = player.Encounters.Count + player.FieldOpRaids.Count;
        if (SummarizedEncounterCount == rowCount)
        {
            return;
        }

        SummarizedEncounterCount = rowCount;
        Summaries = DutyRows(player)
            .Where(encounter => encounter.LocationType == DutyType)
            .GroupBy(KeyOf)
            .Select(Summarize)
            .OrderBy(summary => summary.Category == DutyCategory.Other)
            .ThenBy(summary => summary.Category)
            .ThenBy(summary => summary.Mode)
            .ThenBy(summary => summary.IsRanked)
            .ThenBy(summary => DutyCategories.FinderOrder(summary.TerritoryId))
            .ThenBy(summary => summary.RaidGameId)
            .ToList();
    }

    private static DutyKey KeyOf(PlayerEncounterView encounter) => encounter.IsFateFarm
        ? new DutyKey(0, null, null, false, IsFateFarm: true)
        : encounter.IsHuntTrain
        ? new DutyKey(0, null, null, false, true, HuntKind(encounter))
        : PvpModes.Of(encounter.TerritoryTypeId) is { } mode
        ? new DutyKey(0, null, mode, encounter.IsRanked)
        : new DutyKey(DeepDungeonSets.DutyTerritory(encounter.TerritoryTypeId), encounter.RaidGameId, null, false);

    private static DutySummary Summarize(IGrouping<DutyKey, PlayerEncounterView> group)
    {
        var first = group.First();
        var name = group.Key.IsFateFarm ? FateLabel.AllName : group.Key.HuntName ?? (group.Key.Mode is { } mode ? PvpModes.WithRanked(PvpModes.Name(mode), group.Key.IsRanked) : first.LocationName);
        var category = group.Key.IsFateFarm ? DutyCategory.Fate : group.Key.IsHuntTrain ? DutyCategory.HuntTrain : first.LocationType == LocationType.Overworld ? DutyCategory.ZoneVisit : group.Key.Mode.HasValue ? DutyCategory.PvP : CategoryOf(group.Key.TerritoryId, group.Key.RaidGameId);
        return new DutySummary(first.TerritoryTypeId, group.Key.RaidGameId, name, category, ClassBreakdown.MeetingCount(group), group.Count(encounter => encounter.Cleared), group.Key.Mode, group.Key.IsRanked, group.Key.IsHuntTrain, group.Key.IsFateFarm);
    }

    private void CloseDuty()
    {
        OpenedDuty = null;
        OpenedMap = null;
        IsInteractionsOpen = false;
    }

    private void GoBack()
    {
        if (OpenedMap != null)
        {
            OpenedMap = null;
        }
        else
        {
            CloseDuty();
        }
    }

    private static IEnumerable<PlayerEncounterView> DutyRows(PlayerView player) => player.Encounters.Concat(player.FieldOpRaids);

    private static DutyCategory CategoryOf(uint territoryId, uint? raidGameId) =>
        raidGameId.HasValue ? DutyCategory.FieldOperationRaid : DutyCategories.Of(territoryId);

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
        if (Summaries.Count == 0 && !HasInteractions)
        {
            ImGui.TextUnformatted(Language.NoEncountersMessage);
            return;
        }

        var columns = CalculateListColumns(ListShowsClears);
        DrawListHeadings(columns, ListShowsClears);

        var interactionsIndex = InteractionsIndex();
        for (var index = 0; index < Summaries.Count; index++)
        {
            if (index == interactionsIndex)
            {
                DrawInteractionsRow(columns, index > 0);
            }

            if (StartsNewCategory(index))
            {
                DrawCategoryLabel(index, index > 0 || index == interactionsIndex);
            }

            var summary = Summaries[index];
            var areaMenuId = $"###AreaPopup_{IdPrefix}_{index}";
            if (this.DrawSummaryRow(summary, $"###DutyRow_{IdPrefix}_{index}", columns, summary.Category == DutyCategory.ZoneVisit ? areaMenuId : null))
            {
                OpenedDuty = summary;
            }

            if (summary.Category == DutyCategory.ZoneVisit)
            {
                this.DrawAreaMenu(player, summary, areaMenuId);
            }
        }

        if (interactionsIndex == Summaries.Count)
        {
            DrawInteractionsRow(columns, Summaries.Count > 0);
        }
    }

    private int InteractionsIndex()
    {
        if (!HasInteractions)
        {
            return -1;
        }

        var firstPasserbyIndex = Summaries.FindIndex(summary => summary.Category == DutyCategory.ZoneVisit);
        return firstPasserbyIndex < 0 ? Summaries.Count : firstPasserbyIndex;
    }

    private void DrawInteractionsRow(ListColumns columns, bool hasRowAbove)
    {
        DrawCategoryLabel(InteractionsName, hasRowAbove);
        if (DefaultTagLabel.Row($"###DutyRow_{IdPrefix}_Interactions"))
        {
            IsInteractionsOpen = true;
        }

        InteractionLabel.Pill(InteractionsName);
        ImGui.SameLine(columns.SeenX);
        DefaultTagLabel.TextCenteredUnder(SeenHeading, PlayerInteractions.EncounterCount.ToString());
    }

    private void DrawInteractions()
    {
        InteractionLabel.Heading(InteractionsName);
        PanelText.SectionBreak();
        PlayerInteractions.DrawEncounterList(true, Presenter.OpenEncounterFromPlayer);
    }

    private bool StartsNewCategory(int index) => index == 0 || Summaries[index].Category != Summaries[index - 1].Category;

    private void DrawCategoryLabel(int index, bool hasRowAbove) => DrawCategoryLabel(DutyCategories.Name(Summaries[index].Category), hasRowAbove);

    private static void DrawCategoryLabel(string name, bool hasRowAbove)
    {
        if (hasRowAbove)
        {
            ImGuiHelpers.ScaledDummy(CategorySpacing);
        }

        ImGui.TextDisabled(name);
    }

    private ListColumns CalculateListColumns(bool showsClears)
    {
        var seenWidth = ColumnWidth(SeenHeading);
        var clearsWidth = ColumnWidth(PanelLabels.DutyCompletions);
        var rightEdge = ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X;
        var clearsX = rightEdge - clearsWidth;
        var seenX = showsClears ? clearsX - seenWidth : rightEdge - seenWidth;

        seenX = Math.Max(seenX, MinNameColumnWidth * ImGuiHelpers.GlobalScale);
        clearsX = Math.Max(clearsX, seenX + seenWidth);
        return new ListColumns(seenX, clearsX);
    }

    private static float ColumnWidth(string heading) =>
        Math.Max(CountColumnWidth * ImGuiHelpers.GlobalScale, PanelText.HeadingWidth(heading) + (ColumnGap * ImGuiHelpers.GlobalScale));

    private void DrawListHeadings(ListColumns columns, bool showsClears)
    {
        PanelText.Heading(Language.Location);
        ImGui.SameLine(columns.SeenX);
        PanelText.Heading(SeenHeading);

        if (!showsClears)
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
        DefaultTagLabel.TextCenteredUnder(SeenHeading, summary.Seen.ToString());

        if (ShowsClears(summary))
        {
            ImGui.SameLine(columns.ClearsX);
            DefaultTagLabel.TextCenteredUnder(PanelLabels.DutyCompletions, summary.Clears.ToString());
        }

        return clicked;
    }

    public void DrawFooter(bool besideOtherButton)
    {
        var goBack = besideOtherButton
            ? Helper.FooterButtonAfter(PanelLabels.BackToDuties, PanelLabels.BackToDutiesTooltip)
            : Helper.FooterButtonLeft(PanelLabels.BackToDuties, PanelLabels.BackToDutiesTooltip);
        if (goBack)
        {
            GoBack();
        }

        if (!CanFilterToYourTeam)
        {
            return;
        }

        ImGui.SameLine();
        if (Helper.FooterButton(ShowsOnlyYourTeam ? AllMatchesLabel : YourTeamOnlyLabel, ShowsOnlyYourTeam ? AllMatchesTooltip : YourTeamOnlyTooltip))
        {
            ShowsOnlyYourTeam = !ShowsOnlyYourTeam;
        }
    }

    private void DrawDutyDetails(PlayerView player)
    {
        if (OpenedDuty is not { } duty)
        {
            return;
        }

        DrawDutyHeading(OpenedMap ?? duty);
        var encounters = EncountersInOpenedDuty(player);
        PanelText.SectionBreak();
        DrawTotals(encounters);
        DrawClasses(encounters);
        PanelText.SectionBreak();
        if (ShowsMapList)
        {
            DrawMapRows(encounters);
        }
        else
        {
            DrawEncounters(player, encounters);
        }
    }

    private void DrawClasses(List<PlayerEncounterView> encounters)
    {
        if (DutyType == LocationType.Overworld)
        {
            return;
        }

        if (OpenedPvpSettings is not { ShowKda: true })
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

    private static List<ClassRow> ClassRows(List<PlayerEncounterView> encounters) => encounters
        .Where(StayedOnOneClass)
        .GroupBy(encounter => JobRoleData.ResolveJob(encounter.AllJobIds[0]))
        .Select(group => new ClassRow(group.Key, group.Count(), AverageText(group.Select(encounter => encounter.Pvp).OfType<PvpMatchResult>()) ?? string.Empty))
        .OrderByDescending(row => row.Matches)
        .ThenBy(row => row.JobId)
        .ToList();

    private static bool StayedOnOneClass(PlayerEncounterView encounter) =>
        encounter.AllJobIds.Select(JobRoleData.ResolveJob).Distinct().Count() == 1;

    private static List<RowColumn<ClassRow>> ClassColumns() =>
    [
        new(Language.Job, row => DefaultTagLabel.JobWidth(row.JobId), row => DefaultTagLabel.Job(row.JobId), HoldsPills: true),
        TextColumn<ClassRow>(MatchesPlayedLabel, row => row.Matches.ToString()),
        TextColumn<ClassRow>(AverageKdaLabel, row => row.AverageKda),
    ];

    private void DrawEncounters(PlayerView player, List<PlayerEncounterView> runs)
    {
        var encounters = Meetings.Of(runs).ToList();
        var layout = LayOut(OpenedRowColumns(encounters.Any(encounter => encounter.Farm != null)), encounters);
        if (ShowsMedals || encounters.Any(HasVisibleMarkers))
        {
            layout = layout with { MarkersX = MarkersX(layout, encounters) };
        }

        if (layout.MarkersX is { } markersX)
        {
            DrawHeadings(layout, (layout.EndX, Language.Job), (markersX, ShowsMedals ? MedalsHeading : MarkersHeading));
        }
        else
        {
            DrawHeadings(layout, (layout.EndX, Language.Job));
        }

        DrawEncounterRows(player, encounters, layout);
    }

    private static IReadOnlyList<uint> VisibleMarkerIds(PlayerEncounterView encounter) => MedalToggle.Visible(encounter.MarkerIds, encounter.TerritoryTypeId);

    private static bool HasVisibleMarkers(PlayerEncounterView encounter) => DefaultTagLabel.HasVisibleMarkers(VisibleMarkerIds(encounter));

    private float MarkersX(RowLayout<PlayerEncounterView> layout, List<PlayerEncounterView> encounters) =>
        layout.EndX + encounters.Select(JobCellWidth).Append(PanelText.HeadingWidth(Language.Job)).Max() + (RowColumnGap * ImGuiHelpers.GlobalScale);

    private float JobCellWidth(PlayerEncounterView encounter)
    {
        var floorWidth = encounter.FloorReached is { } floor ? ImGui.GetStyle().ItemSpacing.X + DefaultTagLabel.TextWidth(string.Format(FloorFormat, floor)) : 0f;
        var clearedWidth = OpenedDutyShowsClears && encounter.Cleared ? ClearedMark.WidthInPillRow(OpenedTerritoryId) : 0f;
        return DefaultTagLabel.JobsWidth(encounter.AllJobIds) + floorWidth + clearedWidth;
    }

    private void DrawMapRows(List<PlayerEncounterView> encounters)
    {
        var maps = MapRows(encounters);
        var layout = LayOut(MapColumns(), maps);
        DrawHeadings(layout);
        for (var index = 0; index < maps.Count; index++)
        {
            var left = ImGui.GetCursorPosX();
            if (DefaultTagLabel.Row($"###MapRow_{IdPrefix}_{index}"))
            {
                OpenedMap = new DutySummary(maps[index].TerritoryId, null, maps[index].Name, DutyCategory.PvP, maps[index].Matches, 0, IsRanked: maps[index].IsRanked);
            }

            DrawCells(layout, maps[index], left);
        }
    }

    private static List<MapRow> MapRows(List<PlayerEncounterView> encounters) => encounters
        .GroupBy(encounter => (encounter.TerritoryTypeId, encounter.IsRanked))
        .Select(group => new MapRow(group.Key.TerritoryTypeId, group.First().LocationName, group.Max(encounter => encounter.CreatedAt), group.Count(), AverageText(group.Select(encounter => encounter.Pvp).OfType<PvpMatchResult>()) ?? string.Empty, group.Key.IsRanked))
        .OrderByDescending(map => map.LastPlayed)
        .ToList();

    private List<RowColumn<MapRow>> MapColumns()
    {
        var columns = new List<RowColumn<MapRow>>
        {
            new(MapHeading, map => DefaultTagLabel.MapWidth(map.TerritoryId, map.Name, map.IsRanked), map => DefaultTagLabel.Map(map.TerritoryId, map.Name, map.IsRanked), HoldsPills: true),
            TextColumn<MapRow>(LastPlayedHeading, map => EncounterFormat.LocalTime(map.LastPlayed)),
            TextColumn<MapRow>(MatchesPlayedLabel, map => map.Matches.ToString()),
        };
        if (OpenedPvpSettings is { ShowKda: true })
        {
            columns.Add(TextColumn<MapRow>(AverageKdaLabel, map => map.AverageKda));
        }

        return columns;
    }

    private List<PlayerEncounterView> EncountersInOpenedDuty(PlayerView player) => DutyRows(player)
        .Where(encounter => encounter.LocationType == DutyType && IsInOpenedDuty(encounter) && encounter.RaidGameId == OpenedDuty?.RaidGameId && IsShownForTeamFilter(encounter))
        .OrderByDescending(encounter => encounter.CreatedAt)
        .ToList();

    private bool IsShownForTeamFilter(PlayerEncounterView encounter) => !FiltersToYourTeam || encounter.Pvp is { OnYourTeam: true };

    private bool IsInOpenedDuty(PlayerEncounterView encounter) => OpenedDuty switch
    {
        { Mode: { } mode } pvpDuty => PvpModes.Of(encounter.TerritoryTypeId) == mode && encounter.IsRanked == pvpDuty.IsRanked && (OpenedMap is not { } map || encounter.TerritoryTypeId == map.TerritoryId),
        { IsFateFarm: true } => encounter.IsFateFarm,
        { IsHuntTrain: true } duty => encounter.IsHuntTrain && HuntKind(encounter) == duty.Name,
        { } duty => !encounter.IsHuntTrain && !encounter.IsFateFarm && DeepDungeonSets.DutyTerritory(encounter.TerritoryTypeId) == DeepDungeonSets.DutyTerritory(duty.TerritoryId),
        _ => false,
    };

    private void DrawTotals(List<PlayerEncounterView> encounters)
    {
        var start = ImGui.GetCursorPos();
        var markersBottom = DrawMarkerTotals(encounters);
        ImGui.SetCursorPos(start);
        DrawCounts(encounters);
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
        if (ShowsMedals && MedalTotals(encounters) is { Count: > 0 } medals)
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
        if (OpenedDuty?.Mode is { } mode)
        {
            DrawPvpTotals(mode, encounters);
            return;
        }

        PanelText.LabelValue(SeenHeading, ClassBreakdown.MeetingCount(encounters).ToString());

        if (OpenedDutyShowsClears)
        {
            PanelText.LabelValue(PanelLabels.DutyCompletions, encounters.Count(encounter => encounter.Cleared).ToString());
        }
    }

    private static void DrawPvpTotals(PvpMode mode, List<PlayerEncounterView> encounters)
    {
        var settings = PvpSettings.For(mode);
        var results = encounters.Select(encounter => encounter.Pvp).OfType<PvpMatchResult>().ToList();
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

    private static List<MarkerCount> MedalTotals(List<PlayerEncounterView> encounters) =>
        PvpMarkers.Medals
            .Select(medal => new MarkerCount((uint)medal, encounters.Count(encounter => encounter.MarkerIds.Contains((uint)medal))))
            .Where(total => total.Count > 0 && IsShown(total.MarkerId))
            .ToList();

    private static List<MarkerCount> MarkerTotals(List<PlayerEncounterView> encounters) =>
        encounters
            .SelectMany(encounter => encounter.MarkerIds.Distinct().Select(markerId => (MarkerId: markerId, JobId: StarJob(encounter, markerId))))
            .Where(given => !PvpMarkers.IsMedal(given.MarkerId) && IsShown(given.MarkerId))
            .GroupBy(given => (given.MarkerId, Role: JobRoleData.RoleOf(given.JobId)))
            .OrderByDescending(group => group.Key.MarkerId == GoatMarks.MarkerId)
            .ThenByDescending(group => group.Count())
            .ThenBy(group => group.Key.MarkerId)
            .ThenBy(group => group.Key.Role)
            .Select(group => new MarkerCount(group.Key.MarkerId, group.Key.MarkerId == GoatMarks.MarkerId ? null : group.Count(), group.First().JobId))
            .ToList();

    private static bool IsShown(uint markerId) => DefaultTagLabel.HasVisibleMarkers([markerId]);

    private static uint StarJob(PlayerEncounterView encounter, uint markerId) =>
        markerId == (uint)EncounterMarker.StarPlayer ? encounter.AllJobIds[^1] : 0;

    private static string PlacementText(PvpMode mode, List<PvpMatchResult> results)
    {
        var placings = mode == PvpMode.Frontline ? FrontlinePlacings : TwoTeamPlacings;
        return string.Join(PlacementSeparator, placings.Select(placing => $"{SummaryName(placing)} - {results.Count(result => result.Placing == placing)}"));
    }

    private static string SummaryName(PvpPlacing placing) => placing == PvpPlacing.Draw ? DrawsLabel : PlacingNames[placing];

    private static void DrawAverageKda(List<PvpMatchResult> results)
    {
        if (AverageText(results) is not { } total)
        {
            return;
        }

        PanelText.LabelValue(AverageKdaLabel, total);
        if (AverageText(results.Where(result => !result.OnYourTeam)) is not { } enemy || AverageText(results.Where(result => result.OnYourTeam)) is not { } yours)
        {
            return;
        }

        using var indent = ImRaii.PushIndent();
        PanelText.LabelValue(EnemyTeamLabel, enemy);
        PanelText.LabelValue(YourTeamLabel, yours);
    }

    private static string? AverageText(IEnumerable<PvpMatchResult> results) =>
        PvpScore.AverageText(results.Select(result => result.Score).OfType<PvpScore>().ToList());

    private static string HuntKind(PlayerEncounterView encounter) =>
        HuntNames.IsTrain(encounter.LocationName) ? HuntNames.Trains : HuntNames.SRanks;

    private static RowColumn<PlayerEncounterView> HuntColumn() =>
        new(HuntHeading, encounter => HuntTrainLabel.Width(encounter.LocationName), encounter => HuntTrainLabel.Pill(encounter.LocationName), HoldsPills: true);

    private static RowColumn<PlayerEncounterView> FateZonesColumn() =>
        TextColumn<PlayerEncounterView>(FateZonesHeading, encounter => FateFarms.ZoneNames(encounter.EncounterId));

    private RowColumn<PlayerEncounterView> FatesTogetherColumn() =>
        TextColumn<PlayerEncounterView>(FatesTogetherHeading, encounter => FatesTogether(encounter).ToString());

    private int FatesTogether(PlayerEncounterView encounter) => FateFarms.BeatenWith(encounter.EncounterId, LastPlayerId);

    private static RowColumn<PlayerEncounterView> MapColumn() =>
        new(MapHeading, encounter => DefaultTagLabel.MapWidth(encounter.TerritoryTypeId, encounter.LocationName, encounter.IsRanked), encounter => DefaultTagLabel.Map(encounter.TerritoryTypeId, encounter.LocationName, encounter.IsRanked), HoldsPills: true);

    private static RowColumn<PlayerEncounterView> GroupColumn() =>
        new(GroupHeading, GroupWidth, DrawGroup, HoldsPills: true);

    private static float GroupWidth(PlayerEncounterView encounter) =>
        encounter.Farm is { } farm ? FarmPartyLabel.NameWidth(farm, encounter.FarmRunCount) : 0f;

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

    private List<RowColumn<PlayerEncounterView>> OpenedRowColumns(bool showsGroups)
    {
        var columns = new List<RowColumn<PlayerEncounterView>> { TextColumn<PlayerEncounterView>(PanelLabels.Date, encounter => EncounterFormat.LocalTime(encounter.CreatedAt)) };
        if (OpenedDuty is { IsHuntTrain: true })
        {
            columns.Add(HuntColumn());
        }

        if (OpenedDuty is { IsFateFarm: true })
        {
            columns.AddRange([FateZonesColumn(), FatesTogetherColumn()]);
        }

        if (OpenedPvpSettings is { } settings)
        {
            if (settings.ShowKda)
            {
                columns.Add(TextColumn<PlayerEncounterView>(KdaHeading, encounter => encounter.Pvp?.Score?.ToString() ?? string.Empty));
            }

            if (ShowsMapColumn)
            {
                columns.Add(MapColumn());
            }

            if (settings.ShowMatchResult)
            {
                columns.Add(TextColumn<PlayerEncounterView>(PlacementHeading, encounter => encounter.Pvp?.Placing is { } placing ? PlacingNames[placing] : string.Empty));
            }
        }

        columns.Add(TextColumn<PlayerEncounterView>(PanelLabels.TimeAgo, encounter => encounter.CreatedAt.ToTimeSpan()));
        if (OpenedDuty is not { IsHuntTrain: true })
        {
            columns.Add(TextColumn<PlayerEncounterView>(Language.Duration, encounter => encounter.Duration));
        }

        if (showsGroups)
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
            DrawEncounterRow(encounter, layout);
            if (encounter.Raid == null && encounter.Farm == null)
            {
                DrawEncounterMenu(player, encounter, encounter.EncounterId == inProgressEncounterId);
            }
        }
    }

    private void DrawEncounterRow(PlayerEncounterView encounter, RowLayout<PlayerEncounterView> layout)
    {
        using var rowColor = ImRaii.PushColor(ImGuiCol.Text, ClearedMark.Color(OpenedTerritoryId), OpenedDutyShowsClears && encounter.Cleared);

        var left = ImGui.GetCursorPosX();
        if (DefaultTagLabel.Row($"###EncounterRow_{IdPrefix}_{encounter.RaidGameId}_{encounter.Id}"))
        {
            OpenRow(encounter);
        }

        if (encounter.Raid == null && encounter.Farm == null)
        {
            GlassMenu.OpenOnRightClick(MenuId(encounter));
        }

        DrawCells(layout, encounter, left);
        MoveTo(left, layout.EndX, false);
        DefaultTagLabel.Jobs(encounter.AllJobIds);
        if (encounter.FloorReached is { } floor)
        {
            ImGui.SameLine();
            DefaultTagLabel.Text(string.Format(FloorFormat, floor));
        }

        if (OpenedDutyShowsClears && encounter.Cleared)
        {
            ClearedMark.DrawInPillRow(OpenedTerritoryId);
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
            Presenter.OpenEventFromPlayer(raid);
        }
        else if (encounter.Farm is { } farm)
        {
            Presenter.OpenFarmFromPlayer(farm);
        }
        else
        {
            Presenter.OpenEncounterFromPlayer(encounter.EncounterId);
        }
    }

    private string MenuId(PlayerEncounterView encounter) => $"###EncounterPopup_{IdPrefix}_{encounter.Id}";

    private void DrawEncounterMenu(PlayerView player, PlayerEncounterView encounter, bool isInProgress)
    {
        using var popup = GlassMenu.Begin(MenuId(encounter));
        if (!popup.Success)
        {
            return;
        }

        if (OpenedDutyShowsClears)
        {
            DrawClearedToggle(player, encounter, isInProgress);
        }

        if (!player.IsYourCharacter && GlassMenu.Item(PanelLabels.DeleteForThisPlayer, FontAwesomeIcon.UserMinus))
        {
            AskToDeleteForThisPlayer(player, encounter);
        }

        using var disabled = ImRaii.Disabled(isInProgress);
        if (GlassMenu.Item(player.IsYourCharacter ? PanelLabels.DeleteEncounter : PanelLabels.DeleteForEveryone, FontAwesomeIcon.Trash))
        {
            AskToDeleteForEveryone(player, encounter);
        }
    }

    private void DrawClearedToggle(PlayerView player, PlayerEncounterView encounter, bool isInProgress)
    {
        using var disabled = ImRaii.Disabled(isInProgress);
        var label = encounter.Cleared ? PanelLabels.MarkAsNotCleared : PanelLabels.MarkAsCleared;
        if (GlassMenu.Item(label, encounter.Cleared ? FontAwesomeIcon.Times : FontAwesomeIcon.Check))
        {
            SetCleared(player, encounter, !encounter.Cleared);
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
        {
            row.Cleared = cleared;
        }
    }

    private void AskToDeleteForThisPlayer(PlayerView player, PlayerEncounterView encounter) =>
        DeletePrompt.AskToDeleteOrBatch(string.Format(DeleteForThisPlayerQuestion, player.Name), ConfirmPrompt.EncountersName, () => DeleteForThisPlayer(player, encounter), () => Presenter.OpenBatchDelete(DataActionType.DeleteEncounters));

    private void AskToDeleteForEveryone(PlayerView player, PlayerEncounterView encounter) =>
        DeletePrompt.AskToDeleteOrBatch(player.IsYourCharacter ? DeleteEncounterQuestion : DeleteForEveryoneQuestion, ConfirmPrompt.EncountersName, () => DeleteForEveryone(player, encounter), () => Presenter.OpenBatchDelete(DataActionType.DeleteEncounters));

    private void DeleteForThisPlayer(PlayerView player, PlayerEncounterView encounter)
    {
        if (PlayerEncounterService.DeletePlayerEncounter(encounter.Id))
        {
            RemoveFromView(player, e => e.Id == encounter.Id);
        }
    }

    private void DeleteForEveryone(PlayerView player, PlayerEncounterView encounter)
    {
        if (!PlayerEncounterService.DeleteEncounterForEveryone(encounter.EncounterId))
        {
            return;
        }

        player.FieldOpRaids.RemoveAll(raid => raid.EncounterId == encounter.EncounterId);
        RemoveFromView(player, e => e.EncounterId == encounter.EncounterId);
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
            if (!player.IsYourCharacter && GlassMenu.Item(DeleteAreaForThisPlayerLabel, FontAwesomeIcon.UserMinus))
            {
                DeletePrompt.AskToDelete(string.Format(DeleteAreaForThisPlayerQuestion, player.Name, visits.Count, area.Name), () => this.DeleteAreaForThisPlayer(player, visits));
            }

            if (GlassMenu.Item(player.IsYourCharacter ? DeleteAreaLabel : DeleteAreaForEveryoneLabel, FontAwesomeIcon.Trash))
            {
                DeletePrompt.AskToDelete(string.Format(DeleteAreaForEveryoneQuestion, visits.Count, area.Name), () => this.DeleteAreaForEveryone(player, visits));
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

    private void RemoveFromView(PlayerView player, Predicate<PlayerEncounterView> isDeleted)
    {
        ServiceContext.PlayerCacheService.InvalidatePlayerGroups();
        player.Encounters.RemoveAll(isDeleted);

        while (OpenedDuty != null && EncountersInOpenedDuty(player).Count == 0)
        {
            GoBack();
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
