using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Glasswork;
using Glasswork.Backend;
using HaveWeMet.Data;
using HaveWeMet.Domain;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;
using HaveWeMet.Models.Structs;
using HaveWeMet.Resource;
using HaveWeMet.Windows.Components;
using HaveWeMet.Windows.Helpers;
using HaveWeMet.Windows.Main.Presenters;

namespace HaveWeMet.Windows.Main.Components;

public class EncounterPageComponent
{
    #region Fields

    private const string PartyHeaderText = "Update party's display";
    private const string EncounterTabLabel = "Encounter";
    private const string PlayerSettingsTabLabel = "Player Settings";
    private const string PartyFinderTabLabel = "Party Finder";
    private const string EventsTabLabel = "Events";
    private const string RunTabLabel = "Run";
    private const string FarmTabLabel = "Farm";
    private const string TimesClearedLabel = "Times Cleared";
    private const string ReturnToFarmLabel = "Return to farm";
    private const string ReturnToFocusedLabel = "Return to all runs";
    private const string ReturnToFarmTooltip = "Go back to all the runs with this group.";
    private const string FloorSetsTabLabel = "Floor Sets";
    private const string FloorSetTabLabel = "Floor Set";
    private const string StartedLabel = "Started";
    private const string CompletedLabel = "Completed";
    private const string LastPlayedLabel = "Last Played";
    private const string FloorReachedLabel = "Floor Reached";
    private const string StatusLabel = "Status";
    private const string YourTeamLabel = "Your Team";
    private const string BrawlerScoreLabel = "Your Score";
    private const string BestBrawlerScoreLabel = "Your Best Score";
    private const string ScoreHeading = "Score";
    private const string YourScoreLabel = "Your K / D / A";
    private const string TierHeading = "Tier";
    private const string WinnerLabel = "Winner";
    private const string WinnersLabel = "Winners";
    private const string DrawLabel = "Draw";
    private static readonly string[] LeftBeforeResultsLines = ["Left Before", "Results Screen"];
    private const string MissingMatchDataText = "Could not collect match data";
    private const int DrawCutLetters = 2;
    private const string SecondLabel = "2nd";
    private const string ThirdLabel = "3rd";
    private const int MaxPlaces = 2;
    private const float TwoFlagOverlap = 40f;
    private const float ThreeFlagOverlap = 140f;
    private const float SideFlagDrop = 90f;
    private const float ThreeWayLift = 50f;
    private const float ThreeWayBottomTrim = 40f;
    private const int AllTeamsTied = 3;
    private const float DrawLabelHeightShare = 0.4f;
    private const float ThreeWayDrawLabelShare = 0.47f;
    private const string BannerScoreSpacing = "   ";
    private const float PlaceLabelWidth = 40f;
    private const float WinnerBannerHeight = 240f;
    private const float StandingsCenterShare = 0.75f;
    private const float FlagPoleShare = 0.26f;
    private static readonly float[] PlaceOffsets = [-80f, 80f];
    private static readonly float[] SinglePlaceOffset = [0f];
    private const float TeamBannerHeight = 210f;
    private const float PlaceRaise = 75f;
    private const string MissingStat = "-";
    private const float PlaceCrestSize = 48f;
    private const string SortLabel = "Sort By";
    private const string ParticipantListId = "EncounterPagePlayer";
    private const string HuntMarksLabel = "Marks";
    private const string TeleportsLabel = "Teleports";
    private const string TeleportedToText = "Teleported to";
    private const string EnteredGateText = "Went into a gate";
    private const string CameThroughText = "Came through";
    private const string StartLabel = "Start";
    private const string FinishLabel = "Finish";
    private const string VisitMapId = "###EncounterPageVisitMap";
    private const string FateHeading = "FATE";
    private const string FateBeatenHeading = "Beaten";
    private const string FatesBeatenLabel = "FATEs Beaten";
    private const string VisitHeadingSeparator = " · ";
    private readonly ZoneVisitMap VisitMap = new();
    private float MapPickerDrawnWidth;
    private string VisitHeading = string.Empty;
    private const string VisitPlayersTabLabel = "Players";
    private const string MapInfoTabLabel = "Map Info";
    private const string TrainTabLabel = "Train";
    private const string LongestPullLabel = "Longest Pull";
    private const string HuntersTabLabel = "Hunters";
    private const string SRankTabLabel = "S Rank";
    private const float ConductorNameGap = 20f;
    private const float TrainBillScale = 0.9f;
    private const string RouteDateHeading = "Date";
    private const string RouteHuntHeading = "Hunt";
    private const string RouteLocationHeading = "Location";
    private const string RouteCoordinatesHeading = "Coordinates";
    private const string HuntMapId = "###EncounterPageHuntMap";
    private const int PathSamples = 40;
    private const string HuntZoneKey = "HuntMapZone";
    private const int HuntZonePickerWidth = 220;
    private const string PreviousHuntLabel = "Previous hunt";
    private const string NextHuntLabel = "Next hunt";
    private const string PreviousMapLabel = "Previous map";
    private const string NextMapLabel = "Next map";
    private readonly ZoneVisitMap HuntMap = new();
    private List<uint> HuntZones = [];
    private int HuntZoneIndex;
    private bool IsFateFarm;
    private List<FateTally> FateTallies = [];
    private int LoadedFatesVersion;
    private Dictionary<uint, List<HuntBills.MapBill>> MapBills = [];
    private bool AllBillsOnMap;
    private LongestPull? Pull;
    private const string BackToSessionLabel = "Back to session";
    private const string BackToSessionTooltip = "Go back to the session this came from.";
    private const int SortPickerWidth = 150;
    private const float SortLabelGap = 10f;
    private const int MissingScoreLast = 1;
    private static readonly PlayerSort[] SortPriority = [PlayerSort.Kills, PlayerSort.Deaths, PlayerSort.Assists, PlayerSort.Team, PlayerSort.DamageDealt, PlayerSort.DamageToOther, PlayerSort.HpRestored, PlayerSort.DamageTaken, PlayerSort.Objective];
    private static readonly PlayerSort[] ScoreSorts = [PlayerSort.Team, PlayerSort.Kills, PlayerSort.Deaths, PlayerSort.Assists];
    private static readonly PlayerSort[] StatisticSorts = [PlayerSort.DamageDealt, PlayerSort.HpRestored, PlayerSort.DamageTaken];
    private const string DamageDealtLabel = "Damage Dealt";
    private const string DamageToPcsLabel = "Damage to PCs";
    private const string DamageToOtherLabel = "Damage to Other";
    private const string DamageTakenLabel = "Damage Taken";
    private const string HpRestoredLabel = "HP Restored";
    private const string StatNumberFormat = "N0";
    private static readonly Vector4 WinnerColor = new(0.95f, 0.78f, 0.25f, 1f);
    private static readonly Vector4 DrawLabelColor = new(1f, 1f, 1f, 1f);
    private static readonly Vector4 BlueTeamColor = new(0.25f, 0.45f, 0.95f, 1f);
    private static readonly Vector4 RedTeamColor = new(0.85f, 0.2f, 0.2f, 1f);
    private static readonly Vector4 LeftBeforeResultsColor = new(0.9f, 0.15f, 0.15f, 1f);
    private static readonly Vector4 YourTeamTint = new(0.6f, 0.75f, 1f, 1f);
    private static readonly Vector4 EnemyTeamTint = new(1f, 0.6f, 0.6f, 1f);
    private static readonly Vector4 PlaceColor = new(0.75f, 0.8f, 0.9f, 1f);
    private const string ReturnToPrefix = "Return to ";
    private const string ReturnToVisitTooltip = "Go back to the whole visit.";
    private const string ReturnToRunTooltip = "Go back to the whole run.";
    private const string MergeVisitLabel = "Merge with Previous Visit";
    private const string MergeVisitTooltip = "Join this visit and the one before it into a single visit.";
    private const string MergeLabel = "Merge";
    private const string MergeQuestionFormat = "Merge this visit to {0} with the one before it? This can't be undone.";
    private const int EncounterTabIndex = 0;
    private const int EventsTabIndex = 1;
    private const string ColorLabel = "Color";
    private const string IconLabel = "Icon";
    private const string PartyColorKey = "EncounterPartyColor";
    private const int PartySlotComboWidth = 80;
    private const string ParticipantMenuPopupId = "###EncounterPagePlayerMenu";
    private const string AssignMarkerLabel = "Assign Marker";
    private const string MarkerMenuPopupId = "###AssignMarkerMenu";
    private static readonly EncounterMarker[] PlayerMarkers = [EncounterMarker.FirstTimeClear, EncounterMarker.LeftEarly, EncounterMarker.FirstToLeave];
    private static readonly EncounterMarker[] MemoryMarkers = [EncounterMarker.Goat, EncounterMarker.StarPlayer, EncounterMarker.Toxic];
    private const string PinRunLabel = "Pin this run";
    private const string NotesTabLabel = "Notes";
    private const string EncounterNotesHint = "What made this run memorable";
    private const int MinEncounterNotesLines = 4;
    private int MemoryEncounterId;
    private EncounterRating Rating;
    private string Notes = string.Empty;
    private static readonly EncounterMarker[] BaldesionArsenalMarkers = [EncounterMarker.Soup];
    private const string GroupsLabel = "Groups";
    private const string TagsLabel = "Tags";
    private const string SaveGroupsAndTagsLabel = "Save";
    private const string GroupsHelp = "Groups to add everyone in this party to when you press Save.";
    private const string TagsHelp = "Tags to give everyone in this party when you press Save.";
    private readonly IMainPresenter Presenter;
    private readonly EncounterEventsComponent Events;
    private readonly TagIconPicker PartyIconPicker = new("##PartyIconPicker");
    private Encounter? OpenedEncounter;
    private EncounterEvent? OpenedEvent;
    private string OpenedEventName = string.Empty;
    private FarmRuns? OpenedFarm;
    private FarmParty? ParentFarm;
    private IReadOnlyList<uint> YourEventMarkers = [];
    private string Title = string.Empty;
    private string YourCharacterName = string.Empty;
    private bool IsHighEnd;
    private bool HasEvents;
    private bool IsRun;
    private long RunDuration;
    private long RunLastPlayed;
    private List<Participant> Participants = [];
    private PvpMode? MatchMode;
    private int? YourTeam;
    private int? WinningTeam;
    private List<int> Winners = [];
    private List<int> TeamOrder = [];
    private PlayerSort SortBy;
    private string? ObjectiveName;
    private bool SplitsDamage;
    private List<PlayerSort> VisibleSorts = [];
    private List<StatColumn> StatColumns = [];
    private uint PartyColorId;
    private ListIconSlot[] PartySlots = [];
    private int PartySlotIndex;
    private int MenuPlayerId;
    private readonly ScrollCanvas ContentCanvas = new("###EncounterPageContent");
    private readonly HashSet<int> PartyGroupIds = [];
    private readonly HashSet<int> PartyTagIds = [];
    private bool MedalsHidden;
    private readonly ConfirmPrompt MergePrompt = new("##EncounterPageMergePrompt");
    private int? EarlierVisitId;
    private bool IsMerging;
    private bool IsHuntTrain;
    private bool IsZoneVisit;
    private bool IsInteraction;
    private List<MapDot> VisitDots = [];
    private const string InteractionsTabLabel = "Interactions";
    private readonly InteractionTable EncounterInteractions = new(encounterId => RepositoryContext.InteractionRepository.GetByEncounter(encounterId));
    private readonly InteractionTable VisitInteractions = new(visitId => RepositoryContext.InteractionRepository.GetDuringVisit(visitId));
    private int? InteractionVisitId;
    private List<HuntTrainMark> RouteMarks = [];
    private List<HuntTeleport> Teleports = [];
    private List<RouteLeg> RouteLegs = [];
    private Dictionary<HuntTrainMark, HuntTeleport> TeleportsFrom = [];

    #endregion

    #region Properties

    public PillTabs Tabs { get; } = new("EncounterPageTabs");

    public int OpenedEventId => OpenedEvent?.Id ?? 0;

    public EncounterEvent? CurrentEvent => OpenedEvent;

    public bool IsFarmOpen => OpenedFarm != null;

    private string FirstTabLabel => IsInteraction ? InteractionsTabLabel : IsHuntTrain ? IsTrainHunt ? TrainTabLabel : SRankTabLabel : IsRun ? RunTabLabel : EncounterTabLabel;

    private bool IsTrainHunt => IsHuntTrain && HuntNames.IsTrain(OpenedEncounter?.HuntLabel);

    private bool IsDraw => Winners.Count > 1;

    private bool ShowsDeaths => OpenedEvent is { Type: EncounterEventType.FieldOpRaid } raid
        ? DutySettings.ForRaid(raid.GameId).ShowDeaths
        : OpenedEncounter is { } encounter && DutySettings.ShowsDeaths(encounter.TerritoryTypeId);

    private IEnumerable<int> PartyPlayerIds => Participants.Select(participant => participant.PlayerId);

    #endregion

    #region Constructors

    public EncounterPageComponent(IMainPresenter presenter)
    {
        Presenter = presenter;
        Events = new EncounterEventsComponent(OpenEvent, AfterEventDeleted);
    }

    #endregion

    #region Methods

    private void AfterEventDeleted(bool encounterRemains)
    {
        if (!encounterRemains)
        {
            Presenter.HidePanel();
        }
        else if (OpenedEncounter != null)
        {
            Open(OpenedEncounter.Id);
        }
    }

    public void Open(int encounterId)
    {
        if (OpenedEncounter?.Id != encounterId || IsFarmOpen)
        {
            Tabs.Select(0);
        }

        MedalsHidden = false;
        OpenedEvent = null;
        OpenedFarm = null;
        ParentFarm = FarmParties.Find(encounterId);
        OpenedEncounter = PlayerEncounterService.GetEncounter(encounterId);
        (Title, IsHighEnd) = DescribeLocation(OpenedEncounter);
        Pull = IsHighEnd ? RepositoryContext.EncounterRepository.GetLongestPull(encounterId) : null;
        IsHuntTrain = OpenedEncounter?.IsHuntTrain == true;
        RouteMarks = IsHuntTrain ? RepositoryContext.HuntTrainRepository.GetMarks(encounterId) : [];
        Teleports = IsHuntTrain ? RepositoryContext.HuntTrainRepository.GetTeleports(encounterId) : [];
        RouteLegs = IsTrainHunt ? HuntRoute.Legs(RouteMarks, Teleports) : [];
        TeleportsFrom = IsTrainHunt ? HuntRoute.TeleportsFrom(RouteMarks, Teleports) : [];
        HuntZones = HuntRoute.Zones(RouteMarks, Teleports, RouteLegs).Where(ZoneVisitMap.CanDraw).ToList();
        HuntZoneIndex = 0;
        ShowHuntZone();
        PlaceBills();
        if (IsHuntTrain)
        {
            Title = OpenedEncounter!.HuntLabel ?? HuntTrainLabel.Name;
        }

        IsZoneVisit = OpenedEncounter?.IsZoneVisit == true;
        VisitDots = IsZoneVisit ? LoadVisitDots(encounterId) : [];
        IsInteraction = OpenedEncounter?.IsInteraction == true;
        InteractionVisitId = IsInteraction ? RepositoryContext.InteractionRepository.FindVisitId(encounterId) : null;
        IsFateFarm = OpenedEncounter?.IsFateFarm == true;
        LoadFates();

        if (IsZoneVisit || IsInteraction)
        {
            Title = ZoneVisitNames.Name(OpenedEncounter!.TerritoryTypeId, OpenedEncounter.Ward);
            VisitHeading = BuildVisitHeading(OpenedEncounter, Title);
            VisitMap.Reset();
        }
        YourCharacterName = CharacterName(OpenedEncounter?.YourContentId);
        Participants = LoadParticipants(encounterId);
        IsRun = OpenedEncounter != null && DeepDungeonSets.IsSet(OpenedEncounter.TerritoryTypeId);
        HasEvents = IsRun || (OpenedEncounter != null && DutyCategories.IsFieldOpVisit(OpenedEncounter.TerritoryTypeId));
        EarlierVisitId = HasEvents && !IsRun ? FieldOpVisits.EarlierVisit(encounterId) : null;
        IsMerging = false;
        RunDuration = IsRun ? DeepDungeonRun.TotalDuration(encounterId) : 0;
        RunLastPlayed = IsRun ? DeepDungeonRun.LastPlayed(encounterId) : 0;
        LoadMatch(OpenedEncounter);
        Events.Load(encounterId, IsRun);
        LoadPartyStyle();
        ClearPartyAssignments();
    }

    public void OpenFarm(FarmParty farm)
    {
        Open(farm.Latest.EncounterId);
        if (OpenedEncounter == null)
        {
            return;
        }

        OpenedFarm = new FarmRuns(farm);
        Participants = LoadFarmParticipants(OpenedFarm);
        Tabs.Select(EncounterTabIndex);
        LoadPartyStyle();
    }

    private List<Participant> LoadFarmParticipants(FarmRuns farm) => WithGoats(WithYouInParty(farm.Players));

    private void LoadMatch(Encounter? encounter)
    {
        MatchMode = encounter == null ? null : PvpModes.Of(encounter.TerritoryTypeId);
        YourTeam = encounter == null ? null : PvpStats.YourTeam(encounter);
        WinningTeam = encounter == null ? null : PvpStats.WinningTeam(encounter);
        var teams = Participants.Select(participant => participant.Team).Append(YourTeam).OfType<int>();
        TeamOrder = encounter == null || WinningTeam == null ? [] : PvpStats.TeamOrder(encounter, teams);
        Winners = encounter == null || WinningTeam is not { } winner ? [] : WinnersOf(encounter, winner);
        LoadStatistics(encounter);
    }

    private void LoadStatistics(Encounter? encounter)
    {
        var showsStatistics = encounter != null
            && PvpSettings.ForTerritory(encounter.TerritoryTypeId).ShowMatchStatistics
            && Participants.Any(participant => participant.Statistics != null);
        ObjectiveName = encounter == null ? null : PvpStats.ObjectiveName(encounter.TerritoryTypeId);
        SplitsDamage = Participants.Any(participant => participant.Statistics?.DamageToOther != null);
        var showsObjective = showsStatistics && ObjectiveName != null && Participants.Any(participant => participant.Statistics?.Objective != null);
        VisibleSorts = [.. ScoreSorts];
        if (showsStatistics)
        {
            VisibleSorts.AddRange(StatisticSorts);
        }

        if (showsStatistics && SplitsDamage)
        {
            VisibleSorts.Insert(VisibleSorts.IndexOf(PlayerSort.DamageDealt) + 1, PlayerSort.DamageToOther);
        }

        if (showsObjective)
        {
            VisibleSorts.Add(PlayerSort.Objective);
        }

        StatColumns = VisibleSorts.Where(IsStatisticSort)
            .Select(sort => new StatColumn(SortName(sort), participant => StatText(sort, StatValue(sort, participant))))
            .ToList();
        if (Participants.Any(participant => participant.Tier != null))
        {
            StatColumns.Insert(0, new StatColumn(TierHeading, participant => participant.Tier?.ToString() ?? string.Empty));
        }

        if (!VisibleSorts.Contains(SortBy))
        {
            SortBy = PlayerSort.Team;
        }
    }

    private static bool IsStatisticSort(PlayerSort sort) => sort is PlayerSort.Objective or PlayerSort.DamageToOther || StatisticSorts.Contains(sort);

    private string SortName(PlayerSort sort) => sort switch
    {
        PlayerSort.DamageDealt => SplitsDamage ? DamageToPcsLabel : DamageDealtLabel,
        PlayerSort.DamageToOther => DamageToOtherLabel,
        PlayerSort.DamageTaken => DamageTakenLabel,
        PlayerSort.HpRestored => HpRestoredLabel,
        PlayerSort.Objective => ObjectiveName ?? string.Empty,
        _ => sort.ToString(),
    };

    private static int? StatValue(PlayerSort sort, Participant participant) => sort switch
    {
        PlayerSort.DamageDealt => participant.Statistics?.DamageDealt,
        PlayerSort.DamageToOther => participant.Statistics?.DamageToOther,
        PlayerSort.DamageTaken => participant.Statistics?.DamageTaken,
        PlayerSort.HpRestored => participant.Statistics?.HpRestored,
        PlayerSort.Objective => participant.Statistics?.Objective,
        _ => null,
    };

    private string StatText(PlayerSort sort, int? value) => value switch
    {
        null => string.Empty,
        { } objective when sort == PlayerSort.Objective && OpenedEncounter is { } encounter => PvpStats.ObjectiveText(encounter.TerritoryTypeId, objective),
        { } number => number.ToString(StatNumberFormat, CultureInfo.CurrentCulture),
    };

    public void Draw()
    {
        OpenMergedVisit();
        MergePrompt.Draw();
        using var child = ImRaii.Child("###EncounterPage", new Vector2(-1, 0), false, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
        if (!child.Success)
        {
            return;
        }

        var canReturnToVisit = OpenedEvent != null;
        var canReturnToFarm = ParentFarm != null && !IsFarmOpen;
        var canReturn = Presenter.CanReturnToPlayer || Presenter.CanReturnToSession;
        var showsMedalToggle = OpenedEvent == null && OpenedEncounter is { } encounter && MedalToggle.IsAvailable(encounter.TerritoryTypeId);
        var showsMerge = OpenedEvent == null && EarlierVisitId != null;
        var showsMapPicker = OpenedEvent == null && IsZoneVisit && OpenedEncounter is { } visit && ZoneVisitMap.HasMapChoice(visit.TerritoryTypeId);
        var hasFooter = canReturnToVisit || canReturnToFarm || canReturn || showsMedalToggle || showsMerge || showsMapPicker;
        var footerHeight = hasFooter ? Helper.FooterHeight * ImGuiHelpers.GlobalScale : 0f;
        ContentCanvas.Draw(new Vector2(-1, -footerHeight), DrawContent);

        if (canReturnToVisit)
        {
            DrawReturnToVisit();
        }

        if (canReturnToFarm && Helper.FooterButtonLeft(ParentFarm!.IsFocused ? ReturnToFocusedLabel : ReturnToFarmLabel, ReturnToFarmTooltip))
        {
            ReturnToFarm();
        }

        if (canReturn && DrawBackButton(canReturnToVisit || canReturnToFarm))
        {
            GoBack();
        }

        if (showsMedalToggle && MedalToggle.DrawFooterButton(canReturn, MedalsHidden))
        {
            MedalsHidden = !MedalsHidden;
        }

        if (showsMerge)
        {
            DrawMergeButton(canReturn);
        }

        if (showsMapPicker)
        {
            DrawMapPicker(canReturnToVisit || canReturn);
        }
    }

    private void DrawMapPicker(bool besideOtherButton)
    {
        if (besideOtherButton)
        {
            ImGui.SameLine();
        }

        var width = MapPickerDrawnWidth > 0 ? MapPickerDrawnWidth : ZoneVisitMap.MapPickerWidth * ImGuiHelpers.GlobalScale;
        ImGui.SetCursorPosX(ImGui.GetContentRegionMax().X - width);
        VisitMap.DrawMapPicker(OpenedEncounter!.TerritoryTypeId, VisitDots);
        MapPickerDrawnWidth = ImGui.GetItemRectSize().X;
    }

    private bool DrawBackButton(bool afterOtherButton)
    {
        var (label, tooltip) = Presenter.CanReturnToSession ? (BackToSessionLabel, BackToSessionTooltip) : (PanelLabels.BackToPlayer, PanelLabels.BackToPlayerTooltip);
        return afterOtherButton ? Helper.FooterButtonAfter(label, tooltip) : Helper.FooterButtonLeft(label, tooltip);
    }

    private void ReturnToFarm()
    {
        if (ParentFarm is not { } farm)
        {
            return;
        }

        Presenter.ShowFarmInPlace(farm);
        Tabs.Select(EventsTabIndex);
    }

    private void GoBack()
    {
        if (Presenter.CanReturnToSession)
        {
            Presenter.ReturnToSession();
        }
        else
        {
            Presenter.ReturnToPlayer();
        }
    }

    private void DrawMergeButton(bool besideOtherButton)
    {
        if (besideOtherButton)
        {
            ImGui.SameLine();
        }

        if (Helper.FooterButton(MergeVisitLabel, MergeVisitTooltip, !IsMerging))
        {
            MergePrompt.AskToConfirm(string.Format(MergeQuestionFormat, Title), MergeLabel, MergeWithEarlierVisit);
        }
    }

    private void MergeWithEarlierVisit()
    {
        if (OpenedEncounter is not { } visit || EarlierVisitId is not { } earlierId)
        {
            return;
        }

        FieldOpVisits.RequestMerge(visit.Id, earlierId);
        IsMerging = true;
    }

    private void OpenMergedVisit()
    {
        if (!IsMerging || FieldOpVisits.IsMergePending || EarlierVisitId is not { } mergedId)
        {
            return;
        }

        IsMerging = false;
        Presenter.OpenEncounter(mergedId);
    }

    private void DrawContent()
    {
        if (OpenedEncounter == null)
        {
            ImGui.TextUnformatted(PanelLabels.EncounterNotFound);
            return;
        }

        var encounter = OpenedEncounter;
        if (OpenedEvent is { } openedEvent)
        {
            DrawEventContent(openedEvent);
            return;
        }

        if (OpenedFarm is { } farm)
        {
            DrawFarmContent(farm, encounter);
            return;
        }

        if (IsHuntTrain)
        {
            HuntTrainLabel.Heading(Title);
        }
        else if (encounter.IsFateFarm)
        {
            FateLabel.AllHeading();
        }
        else if (IsInteraction)
        {
            InteractionLabel.Heading(EncounterFormat.LocalTime(encounter.Created), Participants.Select(participant => participant.Name).ToList());
        }
        else if (IsZoneVisit)
        {
            DefaultTagLabel.AreaHeading(encounter.TerritoryTypeId, VisitHeading);
        }
        else if (encounter.IsRanked)
        {
            DefaultTagLabel.MapHeading(encounter.TerritoryTypeId, Title, encounter.IsRanked);
        }
        else
        {
            DefaultTagLabel.DutyHeading(encounter.TerritoryTypeId, Title);
        }

        RouletteLabel.UnderHeading(encounter.RouletteId);
        PanelText.SectionBreak();
        Tabs.Draw(BuildTabs(FirstTabLabel, () => DrawEncounterTab(encounter), HasEvents), showSingleTab: true);
    }

    private void DrawFarmContent(FarmRuns farm, Encounter latestRun)
    {
        FarmPartyLabel.Heading(farm.Farm, Title);
        PanelText.SectionBreak();
        List<PillTab> tabs =
        [
            new(farm.Farm.IsFocused ? farm.Farm.Name : FarmTabLabel, () => DrawFarmTab(farm, latestRun)),
            new(PanelLabels.Encounters, () => farm.DrawList(Presenter.ShowEncounterInPlace)),
        ];
        if (Participants.Count > 0)
        {
            tabs.Add(new PillTab(PlayerSettingsTabLabel, DrawPlayerSettingsTab));
        }

        Tabs.Draw(tabs, showSingleTab: true);
    }

    private void DrawFarmTab(FarmRuns farm, Encounter latestRun)
    {
        ScrollCanvas.Block(() => DrawFarmDetails(farm, latestRun));
        if (Participants.Count == 0)
        {
            return;
        }

        PanelText.SectionBreak();
        DrawParticipants();
    }

    private void DrawFarmDetails(FarmRuns farm, Encounter latestRun)
    {
        if (PartyFinderPiece(latestRun) is { } piece)
        {
            CollisionRow.Draw(() => DrawFarmSummary(farm), piece);
        }
        else
        {
            DrawFarmSummary(farm);
        }
    }

    private void DrawFarmSummary(FarmRuns farm)
    {
        LabelRow(StartedLabel, EncounterFormat.LocalTime(farm.Farm.First.Created));
        LabelRow(LastPlayedLabel, EncounterFormat.LocalTime(farm.Farm.Latest.Created));
        LabelRow(Language.Duration, farm.Duration.ToDuration());
        DrawYourCharacter();
        DefaultTagLabel.YourJobs(farm.YourJobIds, farm.YourJobPairs);
        if (farm.YourBestScore is { } bestScore)
        {
            LabelRow(BestBrawlerScoreLabel, BrawlerScores.Text(bestScore));
        }

        if (ShowsDeaths && farm.YourDeaths is { } yourDeaths)
        {
            LabelRow(PanelLabels.YourDeaths, yourDeaths.ToString());
        }

        var clears = farm.Farm.Clears;
        if (farm.Wipes is { } wipes && (IsHighEnd || wipes > 0))
        {
            LabelRow(PanelLabels.Pulls, (wipes + clears).ToString(CultureInfo.CurrentCulture));
        }

        if (DutySettings.ShowsClears(farm.Farm.TerritoryId))
        {
            LabelRow(TimesClearedLabel, clears.ToString(CultureInfo.CurrentCulture), clears > 0 ? ClearedMark.Color(farm.Farm.TerritoryId) : null);
        }

        if (IsHighEnd && farm.FurthestPull is { } furthestPull)
        {
            LabelRow(LongestPullLabel, DescribePull(furthestPull));
        }
    }

    private void DrawEventContent(EncounterEvent openedEvent)
    {
        DefaultTagLabel.EventHeading(openedEvent, OpenedEventName);
        PanelText.SectionBreak();
        Tabs.Draw(BuildTabs(IsRun ? FloorSetTabLabel : EncounterTabLabel, () => DrawEventTab(openedEvent), false), showSingleTab: true);
    }

    private List<PillTab> BuildTabs(string firstTabLabel, Action drawFirstTab, bool showsEvents)
    {
        var tabs = new List<PillTab>();
        if (IsHuntTrain && OpenedEvent == null && HuntZones.Count > 0)
        {
            tabs.Add(new PillTab(MapInfoTabLabel, DrawHuntMap));
        }

        if (IsFateFarm && OpenedEncounter is { } farm)
        {
            AddFateTabs(tabs, farm);
        }
        else if (!IsHuntTrain || IsTrainHunt || OpenedEvent != null || !AllBillsOnMap)
        {
            tabs.Add(new PillTab(firstTabLabel, drawFirstTab));
        }

        if (((IsZoneVisit && Participants.Count > 0) || (IsInteraction && Participants.Count > 1)) && OpenedEvent == null)
        {
            tabs.Add(new PillTab(VisitPlayersTabLabel, DrawParticipants));
        }

        if (!IsHuntTrain && !IsInteraction && !IsFateFarm && OpenedEvent == null && OpenedEncounter is { } visit && VisitInteractions.HasRows(visit.Id))
        {
            tabs.Add(new PillTab(InteractionsTabLabel, () => VisitInteractions.DrawEncounterList(false, Presenter.OpenEncounter)));
        }

        if (IsHuntTrain && OpenedEvent == null && OpenedEncounter is { } hunt)
        {
            tabs.Add(new PillTab(HuntersTabLabel, () => DrawHuntPlayersTab(hunt)));
        }

        if (showsEvents)
        {
            tabs.Add(new PillTab(IsRun ? FloorSetsTabLabel : EventsTabLabel, Events.Draw));
        }

        if (PartyFinderListingWithoutRoom() is { } listing)
        {
            tabs.Add(new PillTab(PartyFinderTabLabel, () => DrawPartyFinderTab(listing)));
        }

        if (Participants.Count > 0)
        {
            tabs.Add(new PillTab(PlayerSettingsTabLabel, DrawPlayerSettingsTab));
        }

        if (OpenedEvent == null && OpenedEncounter is { } remembered)
        {
            tabs.Add(new PillTab(NotesTabLabel, () => DrawNotesTab(remembered)));
        }

        return tabs;
    }

    private void AddFateTabs(List<PillTab> tabs, Encounter farm)
    {
        RefreshFates(farm);
        if (HuntZones.Count > 0)
        {
            tabs.Add(new PillTab(MapInfoTabLabel, DrawHuntMap));
        }

        if (FateTallies.Count > 0)
        {
            tabs.Add(new PillTab(FateLabel.AllName, () => ScrollCanvas.Block(() => DrawCenteredTable(FateColumns(), FateTallies))));
        }

        tabs.Add(new PillTab(VisitPlayersTabLabel, () => DrawHuntPlayersTab(farm)));
    }

    private void RefreshFates(Encounter farm)
    {
        if (LoadedFatesVersion == FateFarms.Version)
        {
            return;
        }

        LoadFates();
        Participants = LoadParticipants(farm.Id);
    }

    private void LoadFates()
    {
        LoadedFatesVersion = FateFarms.Version;
        FateTallies = IsFateFarm ? FateFarms.Tallies(OpenedEncounter!.Id) : [];
        if (!IsFateFarm)
        {
            return;
        }

        Title = FateLabel.AllName;
        HuntZones = FateTallies.Select(tally => tally.TerritoryId).Distinct().Where(ZoneVisitMap.CanDraw).ToList();
        FateTallies = FateTallies.OrderBy(tally => HuntZones.IndexOf(tally.TerritoryId)).ThenByDescending(tally => tally.Beaten).ToList();
    }

    private void DrawNotesTab(Encounter encounter)
    {
        LoadMemory(encounter.Id);
        var rating = Rating;
        if (RatingMark.DrawCycleRow(ref rating))
        {
            Rating = rating;
            RepositoryContext.EncounterRepository.SetRating(encounter.Id, Rating);
            EncounterRatings.Forget();
        }

        var notes = Notes;
        ImGui.PushID("EncounterNotesText");
        var changed = WrappingTextBox.Draw(ref notes, EncounterNotesHint, MinEncounterNotesLines);
        ImGui.PopID();
        if (changed)
        {
            Notes = notes;
            RepositoryContext.EncounterRepository.SetNotes(encounter.Id, notes);
        }
    }

    private void LoadMemory(int encounterId)
    {
        if (MemoryEncounterId == encounterId)
        {
            return;
        }

        MemoryEncounterId = encounterId;
        (Rating, Notes) = RepositoryContext.EncounterRepository.GetMemory(encounterId);
    }

    public void Close()
    {
        OpenedEvent = null;
        OpenedFarm = null;
        ParentFarm = null;
        OpenedEncounter = null;
    }

    public void OpenEvent(EncounterEvent encounterEvent)
    {
        OpenedEvent = encounterEvent;
        OpenedEventName = FieldOpEvents.Name(encounterEvent);
        YourEventMarkers = YourMarkers(encounterEvent);
        Participants = LoadEventParticipants(encounterEvent);
        Tabs.Select(EncounterTabIndex);
        LoadPartyStyle();
        ClearPartyAssignments();
    }

    private void DrawReturnToVisit()
    {
        if (OpenedEncounter is not { } encounter)
        {
            return;
        }

        ImGui.SetCursorPosX(ImGui.GetWindowContentRegionMin().X);
        var clicked = DefaultTagLabel.ClickableDuty("###ReturnToVisit", encounter.TerritoryTypeId, Title, ReturnToPrefix);
        Gw.TooltipFor(ImGui.IsItemHovered(), IsRun ? ReturnToRunTooltip : ReturnToVisitTooltip);
        if (clicked)
        {
            ReturnToVisit();
        }
    }

    private void ReturnToVisit()
    {
        if (OpenedEncounter == null)
        {
            return;
        }

        OpenedEvent = null;
        Participants = LoadParticipants(OpenedEncounter.Id);
        Tabs.Select(EventsTabIndex);
        LoadPartyStyle();
        ClearPartyAssignments();
    }

    private void DrawEventTab(EncounterEvent openedEvent)
    {
        ScrollCanvas.Block(() => DrawEventSummary(openedEvent));
        if (Participants.Count == 0)
        {
            return;
        }

        PanelText.SectionBreak();
        DrawParticipants();
    }

    private void DrawEventSummary(EncounterEvent openedEvent)
    {
        LabelRow(PanelLabels.Date, EncounterFormat.LocalTime(openedEvent.Started));
        LabelRow(PanelLabels.TimeAgo, openedEvent.Started.ToTimeSpan());
        if (openedEvent.Ended > 0)
        {
            LabelRow(Language.Duration, EncounterFormat.Duration(openedEvent.Started, openedEvent.Ended));
        }

        DrawYourCharacter();
        DefaultTagLabel.YourJobs(openedEvent.YourJobIds, openedEvent.YourJobPairs);
        if (ShowsDeaths && openedEvent.YourDeaths is { } yourDeaths)
        {
            LabelRow(PanelLabels.YourDeaths, yourDeaths.ToString());
        }

        DefaultTagLabel.YourMarkers(YourEventMarkers);
    }

    private IReadOnlyList<uint> YourMarkers(EncounterEvent encounterEvent) =>
        OpenedEncounter?.YourContentId is { } contentId && ServiceContext.PlayerCacheService.GetPlayer(contentId) is { } you
            ? PlayerEncounterService.RaidMarkers(encounterEvent, you.Id)
            : [];

    private List<Participant> LoadEventParticipants(EncounterEvent encounterEvent) =>
        WithPreviousMarkers(WithYouInParty(FieldOpEvents.Players(encounterEvent.Id)
            .Select(eventPlayer => Participant.Create(eventPlayer.PlayerId, eventPlayer.AllJobIds, eventPlayer.JobPairs, eventPlayer.Deaths, PlayerEncounterService.RaidMarkers(encounterEvent, eventPlayer.PlayerId)) with { InParty = eventPlayer.InParty })),
            IsRaidEvent(encounterEvent) ? LeadMarkers.RaidMarkers : []);

    private void ReloadParticipants()
    {
        if (OpenedEvent != null)
        {
            Participants = LoadEventParticipants(OpenedEvent);
        }
        else if (OpenedFarm != null)
        {
            Participants = LoadFarmParticipants(OpenedFarm = new FarmRuns(OpenedFarm.Farm));
        }
        else if (OpenedEncounter != null)
        {
            Participants = LoadParticipants(OpenedEncounter.Id);
        }
    }

    private void DrawEncounterTab(Encounter encounter)
    {
        if (IsHuntTrain)
        {
            DrawHuntTrainTab(encounter);
            return;
        }

        if (IsInteraction)
        {
            DrawInteractionTab(encounter);
            return;
        }

        if (IsZoneVisit)
        {
            DrawZoneVisitTab(encounter);
            return;
        }

        ScrollCanvas.Block(() => DrawSummary(encounter));
        if (Participants.Count == 0)
        {
            return;
        }

        PanelText.SectionBreak();
        DrawParticipants();
    }

    private void DrawInteractionTab(Encounter encounter)
    {
        if (!EncounterInteractions.HasRows(encounter.Id))
        {
            return;
        }

        if (EncounterInteractions.PlayerCount != Participants.Count)
        {
            Participants = LoadParticipants(encounter.Id);
        }

        Action? openVisit = InteractionVisitId is { } visitId ? () => Presenter.OpenEncounter(visitId) : null;
        Action? openSession = openVisit != null && encounter.SessionStarted is { } started ? () => Presenter.OpenSession(started) : null;
        EncounterInteractions.DrawEncounter(encounter.WorldId, OpenPlayer, openSession, openVisit);
    }

    private void DrawZoneVisitTab(Encounter encounter)
    {
        if (ZoneVisitMap.CanDraw(encounter.TerritoryTypeId))
        {
            VisitMap.Draw(VisitMapId, encounter.TerritoryTypeId, VisitDots, OpenPlayer);
        }
    }

    private static string BuildVisitHeading(Encounter encounter, string area)
    {
        var place = encounter.WorldId is { } worldId ? $"{area} [{Sheets.GetWorldNameById(worldId)}]" : area;
        return string.Join(VisitHeadingSeparator, EncounterFormat.LocalTime(encounter.Created), place);
    }

    private static List<MapDot> LoadVisitDots(int encounterId) =>
        PlayerEncounterService.GetPlayerEncountersByEncounter(encounterId)
            .Where(playerEncounter => playerEncounter.X != null && playerEncounter.Z != null)
            .Select(ToMapDot)
            .ToList();

    private static MapDot ToMapDot(PlayerEncounter playerEncounter)
    {
        var player = ServiceContext.PlayerDataService.GetPlayer(playerEncounter.PlayerId);
        return new MapDot(playerEncounter.PlayerId, player, player?.Name ?? string.Empty, playerEncounter.X!.Value, playerEncounter.Z!.Value, playerEncounter.Created, playerEncounter.MapId);
    }

    private void DrawHuntMap()
    {
        if (HuntZones.Count > 1)
        {
            DrawHuntZoneStepper();
        }

        var territoryId = HuntZones[Math.Clamp(HuntZoneIndex, 0, HuntZones.Count - 1)];
        if (IsFateFarm)
        {
            HuntMap.Draw(HuntMapId, territoryId, [], _ => { }, FateTallies.Where(tally => tally.TerritoryId == territoryId).Select(FatePin).ToList());
            return;
        }

        var markPins = LabeledMarks().Where(entry => entry.Mark.TerritoryId == territoryId)
            .Select(entry => new MapPin(entry.Mark.X, entry.Mark.Z, HuntMarks.Name(entry.Mark.MarkId), HuntTrainLabel.HuntIconId, entry.Label, TeleportNote(entry.Mark)));
        var pins = TeleportPins(territoryId).Concat(DeparturePins(territoryId)).Concat(markPins).ToList();
        var bills = MapBills.GetValueOrDefault(territoryId) ?? [];
        HuntMap.Draw(HuntMapId, territoryId, [], _ => { }, pins, (mapMin, mapSize) => HuntBills.DrawOnMap(bills, mapMin, mapSize), RouteLegs.Where(leg => leg.TerritoryId == territoryId).ToList());
    }

    private IEnumerable<MapPin> TeleportPins(uint territoryId) => Teleports
        .Where(teleport => teleport.TerritoryId == territoryId)
        .GroupBy(teleport => (teleport.ByGate, Name: ArrivalName(teleport)))
        .Select(group => new MapPin(group.First().X, group.First().Z, $"{(group.Key.ByGate ? CameThroughText : TeleportedToText)} {group.Key.Name}\n{string.Join('\n', group.Select(teleport => EncounterFormat.LocalTime(teleport.Landed)))}", group.Key.ByGate ? Aetherytes.GateIconId : Aetherytes.IconId));

    private PinNote? TeleportNote(HuntTrainMark mark)
    {
        if (!TeleportsFrom.TryGetValue(mark, out var teleport))
        {
            return null;
        }

        var name = Aetherytes.NearestName(teleport.TerritoryId, teleport.X, teleport.Z);
        return new PinNote(Aetherytes.TeleportIconId, name, $"{TeleportedToText} {name}\n{ZoneName(teleport.TerritoryId)}\n{EncounterFormat.LocalTime(teleport.Landed)}");
    }

    private IEnumerable<MapPin> DeparturePins(uint territoryId) => RouteLegs
        .Where(leg => leg.TerritoryId == territoryId && leg.LeavesFor != null)
        .Select(leg => new MapPin(leg.To.X, leg.To.Y, DepartureLabel(leg), Aetherytes.GateIconId));

    private static string DepartureLabel(RouteLeg leg) =>
        leg.LeavesFor == leg.TerritoryId ? EnteredGateText : $"Left for {ZoneName(leg.LeavesFor!.Value)}";

    private static string ArrivalName(HuntTeleport arrival) => arrival.ByGate
        ? Aetherytes.NearestGateName(arrival.TerritoryId, arrival.X, arrival.Z)
        : Aetherytes.NearestName(arrival.TerritoryId, arrival.X, arrival.Z);

    private static MapPin FatePin(FateTally tally) =>
        new(tally.X, tally.Z, $"{FateLabel.Name(tally.FateId)}\nBeaten {TimesText(tally.Beaten)}", DutyCategories.FateIconId, tally.Beaten.ToString(CultureInfo.CurrentCulture));

    private static string TimesText(int count) => count == 1 ? "once" : $"{count} times";

    private static List<RowTable.RowColumn<FateTally>> FateColumns() =>
    [
        new(FateHeading, tally => FateLabel.Width(tally.FateId), tally => FateLabel.Pill(tally.FateId)),
        RowTable.TextColumn<FateTally>(RouteLocationHeading, tally => ZoneName(tally.TerritoryId)),
        RowTable.TextColumn<FateTally>(FateBeatenHeading, tally => tally.Beaten.ToString(CultureInfo.CurrentCulture)),
    ];

    private void DrawHuntZoneStepper()
    {
        var (previousLabel, nextLabel) = IsFateFarm ? (PreviousMapLabel, NextMapLabel) : (PreviousHuntLabel, NextHuntLabel);
        var start = ImGui.GetCursorPosX();
        var available = ScrollCanvas.VisibleWidth() - start;
        if (GlassControls.Button(previousLabel))
        {
            StepHuntZone(-1);
        }

        var spacing = ImGui.GetStyle().ItemSpacing.X;
        var previousEnd = start + ImGui.GetItemRectSize().X + spacing;
        var buttonPadding = ImGui.GetItemRectSize().X - ImGui.CalcTextSize(previousLabel).X;
        var pickerWidth = HuntZonePickerWidth * ImGuiHelpers.GlobalScale;
        var pickerStart = Math.Max(start + ((available - pickerWidth) / 2f), previousEnd);
        ImGui.SameLine(pickerStart);
        if (Helper.Combo(HuntZoneKey, ref HuntZoneIndex, HuntZones.Select(ZoneName), HuntZonePickerWidth, false, false))
        {
            ShowHuntZone();
        }

        var nextWidth = ImGui.CalcTextSize(nextLabel).X + buttonPadding;
        ImGui.SameLine(Math.Max(start + available - nextWidth, pickerStart + pickerWidth + spacing));
        if (GlassControls.Button(nextLabel))
        {
            StepHuntZone(1);
        }
    }

    private void StepHuntZone(int step)
    {
        HuntZoneIndex = (HuntZoneIndex + step + HuntZones.Count) % HuntZones.Count;
        ShowHuntZone();
    }

    private void ShowHuntZone()
    {
        HuntMap.Reset();
        if (HuntZones.Count == 0 || IsFateFarm)
        {
            return;
        }

        var territoryId = HuntZones[Math.Clamp(HuntZoneIndex, 0, HuntZones.Count - 1)];
        if (RouteMarks.All(mark => mark.TerritoryId != territoryId))
        {
            HuntMap.FocusOn(territoryId, RouteLegs.Where(leg => leg.TerritoryId == territoryId).SelectMany(leg => leg.Points).ToList());
        }
    }

    private IEnumerable<(HuntTrainMark Mark, string? Label)> LabeledMarks() => IsTrainHunt
        ? NumberedRoute()
        : RouteMarks.Where(mark => !IsMinion(mark)).Select(mark => (mark, HuntMarks.RankOf(mark.MarkId)?.ToString())).Concat(LabeledMinions());

    private IEnumerable<(HuntTrainMark Mark, string? Label)> LabeledMinions()
    {
        var minions = RouteMarks.Where(IsMinion).ToList();
        return minions.Count > 1 ? Numbered(minions) : minions.Select(minion => (minion, (string?)null));
    }

    private IEnumerable<(HuntTrainMark Mark, string? Label)> NumberedRoute()
    {
        var numbered = Numbered(RouteMarks).ToList();
        if (numbered.Count < 2)
        {
            return numbered;
        }

        numbered[0] = (numbered[0].Mark, StartLabel);
        numbered[^1] = (numbered[^1].Mark, FinishLabel);
        return numbered;
    }

    private static IEnumerable<(HuntTrainMark Mark, string? Label)> Numbered(IEnumerable<HuntTrainMark> marks) =>
        marks.Select((mark, index) => (mark, (string?)(index + 1).ToString(CultureInfo.CurrentCulture)));

    private static List<HuntTrainMark> BillMarks(IEnumerable<HuntTrainMark> marks) =>
        marks.DistinctBy(mark => IsMinion(mark) ? null : (HuntTrainMark?)mark).ToList();

    private static bool IsMinion(HuntTrainMark mark) => HuntMarks.RankOf(mark.MarkId) == HuntRank.Minion;

    private void PlaceBills()
    {
        MapBills = [];
        var billCount = HuntZones.Sum(territoryId => BillMarks(RouteMarks.Where(mark => mark.TerritoryId == territoryId)).Count);
        foreach (var territoryId in HuntZones)
        {
            var zoneMarks = RouteMarks.Where(mark => mark.TerritoryId == territoryId).ToList();
            var markers = zoneMarks.Select(mark => ZoneVisitMap.MapShareOf(territoryId, mark.X, mark.Z)).OfType<Vector2>().ToList();
            var aetherytes = Teleports.Where(teleport => teleport.TerritoryId == territoryId).Select(teleport => ZoneVisitMap.MapShareOf(territoryId, teleport.X, teleport.Z)).OfType<Vector2>().ToList();
            var bills = BillMarks(zoneMarks);
            var (placed, _) = HuntBills.PlaceOnMap(bills, markers, aetherytes, PathPoints(territoryId).Concat(NoteSpots(zoneMarks)).ToList(), mark => ZoneVisitMap.MapShareOf(territoryId, mark.X, mark.Z));
            MapBills[territoryId] = placed;
        }

        AllBillsOnMap = MapBills.Values.Sum(placed => placed.Count) == billCount;
    }

    private IEnumerable<Vector2> NoteSpots(IEnumerable<HuntTrainMark> zoneMarks) => zoneMarks
        .Where(TeleportsFrom.ContainsKey)
        .Select(mark => ZoneVisitMap.MapShareOf(mark.TerritoryId, mark.X, mark.Z))
        .OfType<Vector2>()
        .SelectMany(ZoneVisitMap.NoteSpots);

    private List<Vector2> PathPoints(uint territoryId) => RouteLegs
        .Where(leg => leg.TerritoryId == territoryId)
        .SelectMany(leg => leg.Points.Zip(leg.Points.Skip(1)))
        .SelectMany(line => Enumerable.Range(0, PathSamples + 1).Select(step => Vector2.Lerp(line.First, line.Second, step / (float)PathSamples)))
        .Select(point => ZoneVisitMap.MapShareOf(territoryId, point.X, point.Y))
        .OfType<Vector2>()
        .ToList();

    private static string ZoneName(uint territoryId) =>
        ZoneVisitNames.Name(territoryId, null);

    private void DrawHuntTrainTab(Encounter encounter)
    {
        if (DrawConductors())
        {
            PanelText.SectionBreak();
        }

        HuntBills.Draw(BillMarks(RouteMarks), TrainBillScale);
        if (!IsTrainHunt)
        {
            return;
        }

        PanelText.SectionBreak();
        ScrollCanvas.Block(DrawHuntRoute);
    }

    private void DrawHuntPlayersTab(Encounter encounter)
    {
        ScrollCanvas.Block(() => DrawHuntTrainSummary(encounter));
        if (Participants.Count == 0)
        {
            return;
        }

        PanelText.SectionBreak();
        DrawParticipants();
    }

    private void DrawHuntTrainSummary(Encounter encounter)
    {
        LabelRow(PanelLabels.Date, EncounterFormat.LocalTime(encounter.Created));
        LabelRow(PanelLabels.TimeAgo, encounter.Created.ToTimeSpan());
        LabelRow(Language.Duration, EncounterFormat.Duration(encounter.Created, encounter.Ended));
        DrawYourCharacter();
        DefaultTagLabel.YourJobs(encounter.YourJobIds, encounter.YourJobPairs);
        if (IsTrainHunt)
        {
            LabelRow(HuntMarksLabel, RouteMarks.Count.ToString(CultureInfo.CurrentCulture));
        }

        var teleportCount = Teleports.Count(teleport => !teleport.ByGate);
        if (teleportCount > 0)
        {
            LabelRow(TeleportsLabel, teleportCount.ToString(CultureInfo.CurrentCulture));
        }

        if (IsFateFarm)
        {
            LabelRow(FatesBeatenLabel, FateTallies.Sum(tally => tally.Beaten).ToString(CultureInfo.CurrentCulture));
        }
    }

    private bool DrawConductors()
    {
        var conductors = Participants.Where(IsConductor).ToList();
        if (conductors.Count == 0)
        {
            return false;
        }

        var marker = conductors.Count == 1 ? EncounterMarker.Conductor : EncounterMarker.CoConductor;
        var tag = ServiceContext.TagService.GetDefaultTag(TagType.Marker, (uint)marker);
        var gap = ConductorNameGap * ImGuiHelpers.GlobalScale;
        var start = ImGui.GetCursorPosX();
        var pillWidth = tag == null ? 0f : TagPill.Width(tag, PillSize.Large);
        float namesWidth;
        using (Plugin.Fonts.Heading.Push())
        {
            namesWidth = conductors.Sum(conductor => gap + ConductorNameWidth(conductor));
        }

        ImGui.SetCursorPosX(start + Math.Max(0f, (ScrollCanvas.VisibleWidth() - start - pillWidth - namesWidth) / 2f));
        var top = ImGui.GetCursorPosY();
        var rowHeight = 0f;
        if (tag != null)
        {
            TagPill.DrawStatic(tag, PillSize.Large);
            rowHeight = ImGui.GetItemRectSize().Y;
        }

        using var font = Plugin.Fonts.Heading.Push();
        rowHeight = Math.Max(rowHeight, ImGui.GetTextLineHeight());
        foreach (var (conductor, index) in conductors.Select((conductor, index) => (conductor, index)))
        {
            if (tag != null || index > 0)
            {
                ImGui.SameLine(0f, gap);
            }

            ImGui.SetCursorPosY(top);
            DrawConductorName(conductor, rowHeight);
        }

        return true;
    }

    private static float ConductorNameWidth(Participant conductor)
    {
        var lineHeight = ImGui.GetTextLineHeight();
        var iconsWidth = conductor.Player is { } player ? ListIconStrip.Width(player.ListIcons.Count, lineHeight) : 0f;
        var iconsGap = iconsWidth > 0f ? ImGui.GetStyle().ItemSpacing.X : 0f;
        return iconsWidth + iconsGap + ImGui.CalcTextSize(conductor.Name).X;
    }

    private void DrawConductorName(Participant conductor, float rowHeight)
    {
        ImGui.BeginGroup();
        var color = conductor.Player?.PlayerListNameColor ?? ImGui.GetStyle().Colors[(int)ImGuiCol.Text];
        if (conductor.Player is { } player && ListIconStrip.Draw(player.ListIcons, color, rowHeight, ImGui.GetTextLineHeight()))
        {
            ImGui.SameLine();
        }

        var min = ImGui.GetCursorScreenPos();
        ImGui.GetWindowDrawList().AddText(min + new Vector2(0f, TextCentering.TopForCentredCapitals(rowHeight)), ImGui.GetColorU32(color), conductor.Name);
        ImGui.Dummy(new Vector2(ImGui.CalcTextSize(conductor.Name).X, rowHeight));
        ImGui.EndGroup();
        if (!ImGui.IsItemHovered())
        {
            return;
        }

        ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        if (ImGui.IsItemClicked())
        {
            OpenPlayer(conductor.PlayerId);
        }
    }

    private static bool IsConductor(Participant participant) =>
        participant.MarkerIds.Contains((uint)EncounterMarker.CoConductor) || participant.MarkerIds.Contains((uint)EncounterMarker.Conductor);

    private void DrawHuntRoute() => DrawCenteredTable(RouteColumns(), RouteMarks);

    private static void DrawCenteredTable<T>(List<RowTable.RowColumn<T>> columns, List<T> rows)
    {
        var layout = RowTable.LayOut(columns, rows);
        var start = ImGui.GetCursorPosX();
        var tableWidth = layout.EndX - (RowTable.RowColumnGap * ImGuiHelpers.GlobalScale);
        var left = start + Math.Max(0f, (ScrollCanvas.VisibleWidth() - start - tableWidth) / 2f);
        ImGui.SetCursorPosX(left);
        RowTable.DrawHeadings(layout);
        foreach (var row in rows)
        {
            ImGui.SetCursorPosX(left);
            ImGui.Dummy(Vector2.Zero);
            ImGui.SameLine();
            RowTable.DrawCells(layout, row, left);
        }
    }

    private static List<RowTable.RowColumn<HuntTrainMark>> RouteColumns() =>
    [
        RowTable.TextColumn<HuntTrainMark>(RouteDateHeading, mark => EncounterFormat.LocalTime(mark.Ended)),
        new(RouteHuntHeading, HuntTrainLabel.MarkWidth, HuntTrainLabel.MarkPill),
        RowTable.TextColumn<HuntTrainMark>(RouteLocationHeading, HuntTrainPlaces.Zone),
        RowTable.TextColumn<HuntTrainMark>(RouteCoordinatesHeading, HuntTrainPlaces.Coordinates),
    ];

    private static void LabelRow(string label, string value, Vector4? color = null) => PanelText.LabelValue(label, value, color);

    private void DrawYourCharacter()
    {
        if (ServiceContext.ConfigService.GetConfig().ShowYourCharacterOnEncounters && YourCharacterName.Length > 0)
        {
            LabelRow(PanelLabels.Character, YourCharacterName);
        }
    }

    private static string CharacterName(ulong? contentId) =>
        contentId is { } id ? LocalPlayerService.CharacterDisplayName(id) : string.Empty;

    private static (string Title, bool IsHighEnd) DescribeLocation(Encounter? encounter)
    {
        if (encounter == null || !Sheets.Locations.TryGetValue(encounter.TerritoryTypeId, out var location))
        {
            return (PanelLabels.UnknownDuty, false);
        }

        return (DeepDungeonSets.RunName(encounter.TerritoryTypeId) ?? location.GetName(), location.LocationType == LocationType.HighEndContent);
    }

    private List<Participant> LoadParticipants(int encounterId) =>
        WithGoats(WithPreviousMarkers(WithYouInParty(PlayerEncounterService.GetPlayerEncountersByEncounter(encounterId)
            .Select(playerEncounter => Participant.Create(playerEncounter.PlayerId, playerEncounter.AllJobIds, playerEncounter.JobPairs, playerEncounter.Deaths, PlayerEncounterService.VisitMarkers(playerEncounter.MarkerIds, OpenedEncounter?.TerritoryTypeId ?? 0))
                with { Team = PvpStats.Team(playerEncounter), Score = PvpStats.Score(playerEncounter), Statistics = PvpStats.Statistics(playerEncounter), Tier = PvpStats.Tier(playerEncounter), InParty = playerEncounter.InParty, BrawlerScore = BrawlerScores.Score(OpenedEncounter?.TerritoryTypeId ?? 0, playerEncounter) })),
            OpenedEncounter == null ? [] : LeadMarkers.For(OpenedEncounter.TerritoryTypeId)));

    private List<Participant> WithGoats(List<Participant> participants)
    {
        if (OpenedEncounter == null)
        {
            return participants;
        }

        var goatIds = GoatMarks.PlayerIdsIn(OpenedEncounter, participants.Select(participant => participant.PlayerId));
        return participants
            .Select(participant => goatIds.Contains(participant.PlayerId) ? participant with { MarkerIds = GoatMarks.With(participant.MarkerIds) } : participant)
            .ToList();
    }

    private static bool IsRaidEvent(EncounterEvent encounterEvent) => encounterEvent.Type == EncounterEventType.FieldOpRaid;

    private List<Participant> WithPreviousMarkers(List<Participant> participants, EncounterMarker[] shown)
    {
        if (OpenedEncounter == null)
        {
            return participants;
        }

        var previous = LeadMarkers.PreviousMarkers(shown, OpenedEncounter.TerritoryTypeId, OpenedEncounter.Created, participants.Select(participant => participant.PlayerId));
        return participants
            .Select(participant => previous.TryGetValue(participant.PlayerId, out var markerIds) && markerIds.Count > 0
                ? participant with { MarkerIds = participant.MarkerIds.Concat(markerIds).ToList() }
                : participant)
            .ToList();
    }

    private void DrawSummary(Encounter encounter) => DrawDetails(encounter);

    private RightPiece? PartyFinderPiece(Encounter encounter) =>
        PartyFinderListingView.For(encounter, PartyFinderLeader(), Title, IsHighEnd)?.Piece();

    private PartyFinderListingView? PartyFinderListingWithoutRoom() =>
        OpenedEvent == null && OpenedEncounter is { } encounter && !PartyFinderFitsTopRight(encounter)
            ? PartyFinderListingView.For(encounter, PartyFinderLeader(), Title, IsHighEnd)
            : null;

    private bool PartyFinderFitsTopRight(Encounter encounter) => IsRun || StandingsPiece(encounter) == null;

    private static void DrawPartyFinderTab(PartyFinderListingView listing) => ScrollCanvas.Block(listing.DrawPage);

    private Player? PartyFinderLeader() =>
        Participants.FirstOrDefault(participant => participant.MarkerIds.Contains((uint)EncounterMarker.PartyFinderLeader)).Player;

    private void DrawDetails(Encounter encounter)
    {
        Action drawLeft = IsRun ? () => DrawRunSummary(encounter) : () => DrawDutySummary(encounter);
        var right = IsRun ? PartyFinderPiece(encounter) : StandingsPiece(encounter) ?? PartyFinderPiece(encounter);
        if (right is { } piece)
        {
            CollisionRow.Draw(drawLeft, piece);
        }
        else
        {
            drawLeft();
        }
    }

    private void DrawDutySummary(Encounter encounter)
    {
        LabelRow(PanelLabels.Date, EncounterFormat.LocalTime(encounter.Created));
        LabelRow(PanelLabels.TimeAgo, encounter.Created.ToTimeSpan());
        LabelRow(Language.Duration, EncounterFormat.Duration(encounter.Created, encounter.Ended));
        DrawYourCharacter();
        DrawYourTeam();

        DefaultTagLabel.YourJobs(encounter.YourJobIds, encounter.YourJobPairs);
        DrawYourDeaths(encounter);
        var showsPull = Pull != null && !encounter.Cleared;
        if (!showsPull)
        {
            DrawResult(encounter);
        }

        if (encounter.Wipes is { } wipes && (IsHighEnd || wipes > 0))
        {
            LabelRow(PanelLabels.Pulls, (wipes + (encounter.Cleared ? 1 : 0)).ToString(CultureInfo.CurrentCulture));
        }

        if (showsPull)
        {
            LabelRow(LongestPullLabel, DescribePull(Pull!));
        }
    }

    private static string DescribePull(LongestPull pull)
    {
        var details = PullDetails(pull);
        return pull.Number is { } number ? $"Pull {number} ({details})" : details;
    }

    private static string PullDetails(LongestPull pull)
    {
        var length = TimeSpan.FromMilliseconds(pull.Milliseconds).ToString(@"m\:ss", CultureInfo.CurrentCulture);
        if (pull.BossNameId == 0)
        {
            return length;
        }

        var boss = Plugin.DataManager.GetExcelSheet<Lumina.Excel.Sheets.BNpcName>().GetRowOrDefault(pull.BossNameId) is { } name
            ? DefaultTagCatalog.CapitalizeFirst(name.Singular.ExtractText())
            : string.Empty;
        var hp = (pull.HpTenths / 10f).ToString("0.#", CultureInfo.CurrentCulture);
        return boss.Length == 0 ? $"{length} - {hp}%" : $"{length} - {boss} {hp}%";
    }

    private void DrawYourTeam()
    {
        if (MatchMode is not { } mode || YourTeam is not { } team)
        {
            return;
        }

        PanelText.LabelCenteredOn(YourTeamLabel, DefaultTagLabel.RowHeight);
        PvpTeamStyle.CrestAndName(mode, team);
    }

    private void DrawYourDeaths(Encounter encounter)
    {
        if (BrawlerScores.YourScore(encounter) is { } brawlerScore)
        {
            LabelRow(BrawlerScoreLabel, BrawlerScores.Text(brawlerScore));
        }

        if (!ShowsDeaths)
        {
            if (encounter.IsPvpMatch())
            {
                PanelText.LargeRowSpace();
            }

            return;
        }

        if (encounter.IsPvpMatch())
        {
            LabelRow(YourScoreLabel, YourScoreText(encounter));
        }
        else if (encounter.YourDeaths is { } yourDeaths)
        {
            LabelRow(PanelLabels.YourDeaths, yourDeaths.ToString());
        }
    }

    private static string YourScoreText(Encounter encounter) =>
        PvpStats.YourScore(encounter)?.ToString() ?? $"{MissingStat} / {encounter.YourDeaths?.ToString() ?? MissingStat} / {MissingStat}";

    private RightPiece? StandingsPiece(Encounter encounter)
    {
        if (IsLeftBeforeResults(encounter))
        {
            return LeftBeforeResultsPiece();
        }

        if (MatchMode is not { } mode || Winners.Count == 0 || !PvpSettings.ForTerritory(encounter.TerritoryTypeId).ShowMatchResult)
        {
            return null;
        }

        var art = WinnerArt.For(mode, Winners.Count);
        var titleHalf = WinnerTitleWidth(WinnerTitle()) / 2f;
        var placeReach = PlaceReach(OtherTeams().Count);
        var leftReach = Math.Max(titleHalf, Math.Max(-art.Left, placeReach.Left));
        var rightReach = Math.Max(titleHalf, Math.Max(art.Left + art.Width, placeReach.Right));
        return new RightPiece(leftReach, rightReach, StandingsCenterShare, center => DrawStandings(center, mode, art));
    }

    private bool IsLeftBeforeResults(Encounter encounter) =>
        MatchMode != null && encounter.Ended > 0 && WinningTeam == null && PvpSettings.ForTerritory(encounter.TerritoryTypeId).ShowMatchResult;

    private static RightPiece LeftBeforeResultsPiece()
    {
        float bannerWidth;
        using (Plugin.Fonts.Banner.Push())
        {
            bannerWidth = LeftBeforeResultsLines.Max(line => ImGui.CalcTextSize(line).X);
        }

        float noteWidth;
        using (Plugin.Fonts.Heading.Push())
        {
            noteWidth = ImGui.CalcTextSize(MissingMatchDataText).X;
        }

        var halfWidth = Math.Max(bannerWidth, noteWidth) / 2f;
        return new RightPiece(halfWidth, halfWidth, StandingsCenterShare, DrawLeftBeforeResults);
    }

    private static void DrawLeftBeforeResults(float center)
    {
        var top = ImGui.GetCursorPosY();
        using (Plugin.Fonts.Banner.Push())
        {
            foreach (var line in LeftBeforeResultsLines)
            {
                DrawCentered(line, LeftBeforeResultsColor, center, top);
                top += ImGui.GetTextLineHeight();
            }
        }

        using (Plugin.Fonts.Heading.Push())
        {
            DrawCentered(MissingMatchDataText, LeftBeforeResultsColor, center, top);
        }
    }

    private static (float Left, float Right) PlaceReach(int count)
    {
        if (count == 0)
        {
            return (0f, 0f);
        }

        var offsets = PlaceOffsetsFor(count);
        var placeHalf = PlaceWidth() / 2f;
        var scale = ImGuiHelpers.GlobalScale;
        return ((-offsets[0] * scale) + placeHalf, (offsets[^1] * scale) + placeHalf);
    }

    private void DrawStandings(float center, PvpMode mode, WinnerArt art)
    {
        if (PvpTeamStyle.HasFlag(mode))
        {
            DrawWinnerFlags(center, art);
        }
        else if (IsDraw && StacksDraw(mode))
        {
            DrawStackedDraw(center, mode, art);
        }
        else if (IsDraw)
        {
            DrawDrawBanner(center, mode, art);
        }
        else
        {
            DrawWinnerBanner(center, mode, Winners[0], art);
        }

        var rowTop = ImGui.GetCursorPosY();
        var others = OtherTeams();
        var offsets = PlaceOffsetsFor(others.Count);
        for (var index = 0; index < others.Count; index++)
        {
            var placeCenter = center + (offsets[index] * ImGuiHelpers.GlobalScale);
            ImGui.SetCursorPos(new Vector2(placeCenter - (PlaceWidth() / 2f), rowTop));
            DrawPlace(PlaceLabel(others[index]), mode, others[index], ShownScore(mode, others[index]));
        }
    }

    private void DrawWinnerFlags(float center, WinnerArt art)
    {
        DrawWinnerTitle(center, WinnerTitle());
        var top = ImGui.GetCursorPosY();
        var scale = ImGuiHelpers.GlobalScale;
        var step = PvpTeamStyle.FlagWidth(art.Height) - (FlagOverlap(Winners.Count) * scale);
        foreach (var index in Enumerable.Range(0, Winners.Count).OrderBy(index => FlagDrop(index, Winners.Count)).ThenBy(index => index))
        {
            var drop = (FlagDrop(index, Winners.Count) * scale) - art.Lift;
            ImGui.SetCursorPos(new Vector2(center + art.Left + (index * step), top + drop));
            PvpTeamStyle.Flag(Winners[index], art.Height, art.LayoutHeight - drop, ShownScore(PvpMode.Frontline, Winners[index]));
        }

        if (IsDraw)
        {
            DrawDrawLabel(center, top + DrawLabelOffset(art));
        }

        ImGui.SetCursorPosY(top + art.LayoutHeight);
    }

    private float DrawLabelOffset(WinnerArt art) =>
        Winners.Count >= AllTeamsTied ? ((art.Height + (SideFlagDrop * ImGuiHelpers.GlobalScale)) * ThreeWayDrawLabelShare) - art.Lift : art.Height * DrawLabelHeightShare;

    private static float FlagOverlap(int count) => count >= AllTeamsTied ? ThreeFlagOverlap : TwoFlagOverlap;

    private static float FlagDrop(int index, int count) => count >= AllTeamsTied && index != count / 2 ? SideFlagDrop : 0f;

    private static void DrawDrawLabel(float center, float middle)
    {
        using (Plugin.Fonts.TieTitle.Push())
        {
            DrawCentered(DrawLabel, DrawLabelColor, center, middle - (ImGui.GetTextLineHeight() / 2f));
        }
    }

    private string WinnerTitle() => IsDraw ? WinnersLabel : WinnerLabel;

    private List<int> WinnersOf(Encounter encounter, int winner)
    {
        if (winner == PvpStats.NoWinner || PvpStats.Placing(encounter, winner) == PvpPlacing.Draw)
        {
            return TeamOrder.Order().ToList();
        }

        if (MatchMode is not { } mode || !PvpTeamStyle.HasFlag(mode))
        {
            return [winner];
        }

        var tied = TeamOrder.Where(team => PvpStats.Placing(encounter, team) == PvpPlacing.First).Order().ToList();
        return tied.Count == 0 ? [winner] : tied;
    }

    private string PlaceLabel(int team) =>
        OpenedEncounter is { } encounter && PvpStats.Placing(encounter, team) == PvpPlacing.Third ? ThirdLabel : SecondLabel;

    private void DrawWinnerBanner(float center, PvpMode mode, int winner, WinnerArt art)
    {
        var top = ImGui.GetCursorPosY();
        ImGui.SetCursorPosX(center + art.Left);
        PvpTeamStyle.Banner(mode, winner, art.Width, ShownScore(mode, winner));
        var below = ImGui.GetCursorPosY();
        var titleHeight = TextHeight(Plugin.Fonts.BannerTitle);
        var rowTop = top + ((art.Height - titleHeight - TextHeight(Plugin.Fonts.Banner)) / 2f) + titleHeight;
        using (Plugin.Fonts.BannerTitle.Push())
        {
            DrawCentered(WinnerLabel, WinnerColor, center, rowTop - titleHeight);
        }

        using (Plugin.Fonts.Banner.Push())
        {
            DrawCentered(BannerResultText(mode, winner), IsBlue(mode, winner) ? BlueTeamColor : RedTeamColor, center, rowTop);
        }

        ImGui.SetCursorPosY(below);
    }

    private bool IsBlue(PvpMode mode, int team) => mode == PvpMode.RivalWings ? team == PvpTeams.Falcons : team == YourTeam;

    private static bool StacksDraw(PvpMode mode) => mode == PvpMode.CrystallineConflict;

    private void DrawStackedDraw(float center, PvpMode mode, WinnerArt art)
    {
        var top = ImGui.GetCursorPosY();
        for (var index = 0; index < Winners.Count; index++)
        {
            ImGui.SetCursorPos(new Vector2(center + art.Left, top + (index * art.Height)));
            PvpTeamStyle.Banner(mode, Winners[index], art.Width, ShownScore(mode, Winners[index]), art.Height, Winners[index] == YourTeam ? YourTeamTint : EnemyTeamTint);
        }

        var below = top + art.LayoutHeight;
        using (Plugin.Fonts.DrawBanner.Push())
        {
            DrawCentered(DrawLabel, DrawLabelColor, center, top + ((below - top - ImGui.GetTextLineHeight()) / 2f));
        }

        ImGui.SetCursorPosY(below);
    }

    private void DrawDrawBanner(float center, PvpMode mode, WinnerArt art)
    {
        var top = ImGui.GetCursorPosY();
        ImGui.SetCursorPosX(center + art.Left);
        var bannerLeft = ImGui.GetCursorScreenPos();
        var cut = bannerLeft.X - art.Left + DrawCutOffset();
        var min = new Vector2(cut - (art.Width / 2f), bannerLeft.Y);
        PvpTeamStyle.BannerSlice(mode, Winners[0], min, art.Width, min.X, cut);
        PvpTeamStyle.BannerSlice(mode, Winners[^1], min, art.Width, cut, min.X + art.Width);
        ImGui.Dummy(new Vector2(art.Width, art.Height));
        var below = ImGui.GetCursorPosY();
        using (Plugin.Fonts.DrawBanner.Push())
        {
            DrawCentered(DrawLabel, DrawLabelColor, center, top + ((art.Height - ImGui.GetTextLineHeight()) / 2f));
        }

        ImGui.SetCursorPosY(below);
    }

    private static float DrawCutOffset()
    {
        using var font = Plugin.Fonts.DrawBanner.Push();
        return ImGui.CalcTextSize(DrawLabel[..DrawCutLetters]).X - (ImGui.CalcTextSize(DrawLabel).X / 2f);
    }

    private string BannerResultText(PvpMode mode, int winner) =>
        ShownScore(mode, winner) is { } score ? $"{PvpTeams.Name(mode, winner)}{BannerScoreSpacing}{score}" : PvpTeams.Name(mode, winner);

    private static float TextHeight(IFontHandle font)
    {
        using (font.Push())
        {
            return ImGui.GetTextLineHeight();
        }
    }

    private static void DrawCentered(string text, Vector4 color, float center, float top)
    {
        ImGui.SetCursorPos(new Vector2(center - (ImGui.CalcTextSize(text).X / 2f), top));
        OutlinedText.Draw(text, color);
    }

    private List<int> OtherTeams() => TeamOrder.Where(team => !Winners.Contains(team)).Take(MaxPlaces).ToList();

    private static float[] PlaceOffsetsFor(int count) => count == 1 ? SinglePlaceOffset : PlaceOffsets;

    private static float WinnerTitleWidth(string title)
    {
        using var font = Plugin.Fonts.Heading.Push();
        return ImGui.CalcTextSize(title).X;
    }

    private static float WinnerPoleOffset()
    {
        using var font = Plugin.Fonts.Heading.Push();
        return (ImGui.CalcTextSize(WinnerLabel).X - ImGui.CalcTextSize(WinnerLabel[..1]).X) / 2f;
    }

    private static void DrawWinnerTitle(float center, string title)
    {
        ImGui.SetCursorPosX(center - (WinnerTitleWidth(title) / 2f));
        using (Plugin.Fonts.Heading.Push())
        {
            Helper.TextColored(WinnerColor, title);
        }
    }

    private static float PlaceWidth() => (PlaceLabelWidth + PlaceCrestSize) * ImGuiHelpers.GlobalScale;

    private static void DrawPlace(string label, PvpMode mode, int team, string? scoreText)
    {
        var startX = ImGui.GetCursorPosX();
        var crestSize = PlaceCrestSize * ImGuiHelpers.GlobalScale;
        var top = ImGui.GetCursorPosY();
        ImGui.SetCursorPosY(top + ((crestSize - DefaultTagLabel.RowHeight) / 2f));
        DefaultTagLabel.Text(label, PlaceColor);
        ImGui.SameLine();
        ImGui.SetCursorPos(new Vector2(startX + (PlaceLabelWidth * ImGuiHelpers.GlobalScale), top));
        PvpTeamStyle.Crest(mode, team, crestSize, scoreText);
    }

    private string? ShownScore(PvpMode mode, int team) =>
        OpenedEncounter is { } encounter && PvpStats.TeamScore(encounter, team) is { } score ? PvpTeams.ScoreText(mode, score) : null;

    private void DrawRunSummary(Encounter encounter)
    {
        var status = DeepDungeonRun.Status(encounter);
        LabelRow(StartedLabel, EncounterFormat.LocalTime(encounter.Created));
        if (RunLastPlayed > 0)
        {
            LabelRow(status == RunStatus.Cleared ? CompletedLabel : LastPlayedLabel, EncounterFormat.LocalTime(RunLastPlayed));
        }

        LabelRow(Language.Duration, RunDuration.ToDuration());
        if (DeepDungeonRun.FloorReached(encounter) is { } floor)
        {
            LabelRow(FloorReachedLabel, floor.ToString());
        }

        if (status is { } runStatus)
        {
            DrawRunStatus(runStatus);
        }

        DrawYourCharacter();

        DefaultTagLabel.YourJobs(encounter.YourJobIds, encounter.YourJobPairs);
        if (ShowsDeaths && encounter.YourDeaths is { } yourDeaths)
        {
            LabelRow(PanelLabels.YourDeaths, yourDeaths.ToString());
        }
    }

    private static void DrawRunStatus(RunStatus status)
    {
        var marker = DeepDungeonRun.StatusMarker(status);
        PanelText.LabelCenteredOn(StatusLabel, DefaultTagLabel.RowHeight);
        DefaultTagLabel.Default(TagType.Marker, (uint)marker, marker.ToString());
    }

    private static void DrawResult(Encounter encounter)
    {
        if (!DutySettings.ShowsClears(encounter.TerritoryTypeId))
        {
            return;
        }

        var result = encounter.Cleared ? PanelLabels.Cleared : PanelLabels.NotCleared;
        LabelRow(PanelLabels.Result, result, encounter.Cleared ? ClearedMark.Color(encounter.TerritoryTypeId) : null);
    }

    private void DrawParticipants()
    {
        if (MatchMode is { } mode && TeamOrder.Count > 0)
        {
            DrawMatchPlayers(mode);
        }
        else
        {
            DrawUnsortedPlayers();
        }

        DrawParticipantMenu();
    }

    private void DrawUnsortedPlayers()
    {
        var marksParty = MarksParty();
        var showsBrawlerScores = Participants.Any(participant => participant.BrawlerScore != null);
        var players = showsBrawlerScores ? HighestScoreFirst(Participants) : marksParty ? PartyFirst(Participants) : Participants;
        IReadOnlyList<StatColumn>? scoreColumns = showsBrawlerScores ? [new StatColumn(ScoreHeading, participant => BrawlerScores.Text(participant.BrawlerScore))] : null;
        var heading = IsHuntTrain ? PanelLabels.Hunters(players.Count) : null;
        ParticipantList.Draw(ParticipantListId, players, ShowsDeaths, OpenPlayer, OpenParticipantMenu, statColumns: OpenedFarm?.PlayerColumns ?? scoreColumns, marksParty: marksParty, heading: heading);
    }

    private static List<Participant> HighestScoreFirst(IEnumerable<Participant> participants) =>
        participants.OrderByDescending(participant => participant.BrawlerScore ?? 0).ToList();

    private static List<Participant> PartyFirst(IEnumerable<Participant> participants) =>
        participants.OrderByDescending(participant => participant.InParty).ToList();

    private bool MarksParty() =>
        Participants.Any(participant => participant.InParty && !IsYou(participant)) && Participants.Any(participant => !participant.InParty && IsAlly(participant));

    private bool IsAlly(Participant participant) => YourTeam == null || participant.Team == YourTeam;

    private bool IsYou(Participant participant) => participant.Player?.ContentId is { } contentId && contentId == OpenedEncounter?.YourContentId;

    private List<Participant> WithYouInParty(IEnumerable<Participant> participants) =>
        ParticipantList.Sort(participants.Select(participant => IsYou(participant) ? participant with { InParty = true } : participant));

    private void DrawMatchPlayers(PvpMode mode)
    {
        ScrollCanvas.Block(DrawSortPicker);
        ParticipantList.Draw(ParticipantListId, WithVisibleMedals(SortedMatchPlayers()), ShowsDeaths, OpenPlayer, OpenParticipantMenu, participant => DrawTeamCell(mode, participant), StatColumns, MarksParty());
    }

    private void DrawSortPicker()
    {
        var start = ImGui.GetCursorPos();
        var sortIndex = VisibleSorts.IndexOf(SortBy);
        ImGui.SetCursorPosX(start.X + PanelText.HeadingWidth(SortLabel) + (SortLabelGap * ImGuiHelpers.GlobalScale));
        if (Helper.Combo(SortLabel, ref sortIndex, VisibleSorts.Select(SortName), SortPickerWidth, false, false))
        {
            SortBy = VisibleSorts[sortIndex];
        }

        var comboHeight = ImGui.GetItemRectSize().Y;
        var below = ImGui.GetCursorPosY();
        ImGui.SetCursorPos(new Vector2(start.X, start.Y + ((comboHeight - PanelText.HeadingHeight()) / 2f)));
        PanelText.Heading(SortLabel);
        ImGui.SetCursorPosY(below);
    }

    private static void DrawTeamCell(PvpMode mode, Participant participant)
    {
        if (participant.Team is { } team)
        {
            PvpTeamStyle.RowCrest(mode, team);
        }
    }

    private List<Participant> WithVisibleMedals(List<Participant> participants) =>
        OpenedEncounter is { } encounter
            ? participants.Select(participant => participant with { MarkerIds = MedalToggle.Visible(participant.MarkerIds, encounter.TerritoryTypeId, MedalsHidden) }).ToList()
            : participants;

    private List<Participant> SortedMatchPlayers()
    {
        var keys = SortPriority.Where(sort => sort != SortBy).Prepend(SortBy).ToList();
        var ordered = Participants.OrderBy(participant => SortKey(keys[0], participant));
        foreach (var key in keys.Skip(1))
        {
            ordered = ordered.ThenBy(participant => SortKey(key, participant));
        }

        return ordered.ToList();
    }

    private int SortKey(PlayerSort sort, Participant participant) => sort switch
    {
        PlayerSort.Kills => participant.Score is { } score ? -score.Kills : MissingScoreLast,
        PlayerSort.Deaths => participant.Score is { } score ? score.Deaths : int.MaxValue,
        PlayerSort.Assists => participant.Score is { } score ? -score.Assists : MissingScoreLast,
        _ when IsStatisticSort(sort) => StatValue(sort, participant) is { } value ? -value : MissingScoreLast,
        _ => TeamRank(participant),
    };

    private int TeamRank(Participant participant) =>
        participant.Team is { } team && TeamOrder.Contains(team) ? TeamOrder.IndexOf(team) : TeamOrder.Count;

    private void OpenParticipantMenu(int playerId)
    {
        MenuPlayerId = playerId;
        ImGui.OpenPopup(ParticipantMenuPopupId);
    }

    private void DrawParticipantMenu()
    {
        using var popup = GlassMenu.Begin(ParticipantMenuPopupId);
        if (!popup.Success)
        {
            return;
        }

        var player = ServiceContext.PlayerCacheService.GetPlayer(MenuPlayerId);
        if (player == null)
        {
            ImGui.CloseCurrentPopup();
            return;
        }

        if (GlassMenu.Item(Language.OpenPlayer, FontAwesomeIcon.User))
        {
            Presenter.OpenPlayerFromEncounter(player);
        }

        PlayerAssignMenus.Draw(player);
        DrawPinItem(player.Id);
        DrawMarkerMenu();
    }

    private void DrawPinItem(int playerId)
    {
        if (OpenedEncounter == null || OpenedEvent != null || IsFarmOpen)
        {
            return;
        }

        if (GlassMenu.CheckItem(PinRunLabel, PinnedRuns.IsPinned(playerId, OpenedEncounter.Id)))
        {
            PinnedRuns.Toggle(playerId, OpenedEncounter.Id);
        }
    }

    private void DrawMarkerMenu()
    {
        var markers = AssignableMarkers();
        if (OpenedEncounter == null || markers.Length == 0)
        {
            return;
        }

        GlassMenu.Submenu(AssignMarkerLabel, FontAwesomeIcon.Flag, MarkerMenuPopupId);
        using var menu = GlassMenu.Begin(MarkerMenuPopupId);
        if (!menu.Success)
        {
            return;
        }

        var markerIds = Participants.FirstOrDefault(participant => participant.PlayerId == MenuPlayerId).MarkerIds ?? [];
        foreach (var marker in markers)
        {
            var clicked = GlassMenu.CheckItem(MarkerName(marker), markerIds.Contains((uint)marker));
            ShowMarkerDescription(marker);
            if (!clicked)
            {
                continue;
            }

            PlayerEncounterService.ToggleMarker(OpenedEncounter.Id, MenuPlayerId, marker);
            ReloadParticipants();
            Presenter.RefreshSelectedPlayer(MenuPlayerId);
        }
    }

    private EncounterMarker[] AssignableMarkers()
    {
        if (OpenedEvent != null)
        {
            return FieldOpRaids.IsBaldesionArsenal(OpenedEvent) ? [.. BaldesionArsenalMarkers, .. LeadMarkers.RaidMarkers] : IsRaidEvent(OpenedEvent) ? LeadMarkers.RaidMarkers : [];
        }

        if (OpenedEncounter == null || IsFarmOpen)
        {
            return [];
        }

        var leadMarkers = LeadMarkers.For(OpenedEncounter.TerritoryTypeId);
        return DutyCategories.AllowsMarkers(OpenedEncounter.TerritoryTypeId) ? [.. PlayerMarkers, .. leadMarkers, CalloutMarker(), .. MemoryMarkers] : [.. leadMarkers, CalloutMarker(), .. MemoryMarkers];
    }

    private EncounterMarker CalloutMarker()
    {
        var participant = Participants.FirstOrDefault(participant => participant.PlayerId == MenuPlayerId);
        EncounterMarker[] given = [.. (participant.MarkerIds ?? []).Select(markerId => (EncounterMarker)markerId).Where(marker => marker is EncounterMarker.CalloutKing or EncounterMarker.CalloutQueen)];
        if (given.Length > 0)
        {
            return given[0];
        }

        return participant.Player is { IsFemale: true } ? EncounterMarker.CalloutQueen : EncounterMarker.CalloutKing;
    }

    private static void ShowMarkerDescription(EncounterMarker marker)
    {
        if (ImGui.IsItemHovered() && ServiceContext.TagService.GetDefaultTag(TagType.Marker, (uint)marker)?.Description is { Length: > 0 } description)
        {
            ImGui.SetTooltip(description);
        }
    }

    private static string MarkerName(EncounterMarker marker) =>
        ServiceContext.TagService.GetDefaultTag(TagType.Marker, (uint)marker)?.Name ?? marker.ToString();

    private void LoadPartyStyle()
    {
        var first = Participants.Select(participant => participant.Player).FirstOrDefault(player => player != null);
        if (first == null)
        {
            return;
        }

        PartyColorId = PlayerConfigService.GetNameColor(first);
        PartySlots = PlayerConfigService.GetListIcons(first);
    }

    private void DrawPlayerSettingsTab()
    {
        if (Participants.Count == 0)
        {
            return;
        }

        using var section = SettingsSection.Begin(PartyHeaderText);
        DrawPartyColorRow();
        DrawPartyIconRow();
        DrawPartyAssignments();
    }

    private void DrawPartyAssignments()
    {
        Helper.CheckCombo(GroupsLabel, GroupOptions(), PartyGroupIds, GroupsHelp);
        Helper.CheckCombo(TagsLabel, TagOptions(), PartyTagIds, TagsHelp);

        using (ImRaii.Disabled(PartyGroupIds.Count == 0 && PartyTagIds.Count == 0))
        {
            if (GlassControls.Button(SaveGroupsAndTagsLabel))
            {
                SavePartyAssignments();
            }
        }
    }

    private static List<Helper.CheckOption> GroupOptions() =>
        ServiceContext.CategoryService.GetCategories(false)
            .Select(group => new Helper.CheckOption(group.Id, group.Name))
            .ToList();

    private static List<Helper.CheckOption> TagOptions() =>
        PlayerAssignMenus.CustomTags()
            .Select(tag => new Helper.CheckOption(tag.Id, tag.Name, new TagIconChoice(tag.IconType, tag.IconId)))
            .ToList();

    private void SavePartyAssignments()
    {
        PlayerBatch.Assign(PartyPlayerIds, PartyGroupIds.ToList(), PartyTagIds.ToList(), GroupSource.Manual);

        ClearPartyAssignments();
    }

    private void ClearPartyAssignments()
    {
        PartyGroupIds.Clear();
        PartyTagIds.Clear();
    }

    private void DrawPartyColorRow()
    {
        using var row = Helper.BeginSettingRow(ColorLabel, "###PartyColorRow");

        var color = Sheets.GetUiColorAsVector4(PartyColorId);
        if (Helper.SimpleUiColorPicker(PartyColorKey, ref color, false))
        {
            ApplyPartyColor(Sheets.FindClosestUiColor(color).Id);
        }
    }

    private void DrawPartyIconRow()
    {
        using var row = Helper.BeginSettingRow(IconLabel, "###PartyIconRow");

        Helper.Combo("###PartyIconSlot", ref PartySlotIndex, ListIconStrip.SlotNames, PartySlotComboWidth, false, false);
        ImGui.SameLine();
        if (TagIconPicker.DrawButton("##PartyIconButton", PartyCustomIcon()))
        {
            PartyIconPicker.Open();
        }

        if (PartyIconPicker.Draw() is { } choice)
        {
            ApplyPartyIcon(new ListIconSlot(ListIconSource.Custom, choice));
        }
    }

    private TagIconChoice PartyCustomIcon()
    {
        if (PartySlotIndex >= PartySlots.Length)
        {
            return default;
        }

        var slot = PartySlots[PartySlotIndex];
        return slot.Source == ListIconSource.Custom ? slot.CustomIcon : default;
    }

    private void ApplyPartyColor(uint colorId)
    {
        PartyColorId = colorId;
        PlayerBatch.SetNameColor(PartyPlayerIds, colorId);
        ReloadParticipants();
    }

    private void ApplyPartyIcon(ListIconSlot slot)
    {
        var slotIndex = PartySlotIndex;
        if (slotIndex < PartySlots.Length)
        {
            PartySlots[slotIndex] = slot;
        }

        PlayerBatch.SetListIcon(PartyPlayerIds, slotIndex, slot);
        ReloadParticipants();
    }

    private void OpenPlayer(int playerId)
    {
        var player = ServiceContext.PlayerCacheService.GetPlayer(playerId);
        if (player != null)
        {
            Presenter.OpenPlayerFromEncounter(player);
        }
    }

    #endregion

    #region Nested Classes

    private enum PlayerSort
    {
        Team,
        Kills,
        Deaths,
        Assists,
        DamageDealt,
        DamageToOther,
        DamageTaken,
        HpRestored,
        Objective,
    }

    private readonly record struct WinnerArt(float Left, float Width, float Height, float LayoutHeight, float Lift = 0f)
    {
        #region Methods

        public static WinnerArt For(PvpMode mode, int flagCount)
        {
            var scale = ImGuiHelpers.GlobalScale;
            if (!PvpTeamStyle.HasFlag(mode))
            {
                var bannerHeight = TeamBannerHeight * scale;
                if (flagCount > 1 && StacksDraw(mode))
                {
                    var stackHeight = bannerHeight + (PlaceCrestSize * scale);
                    var stripHeight = stackHeight / flagCount;
                    var fullWidth = PvpTeamStyle.BannerWidth(bannerHeight);
                    return new WinnerArt(-fullWidth / 2f, fullWidth, stripHeight, stackHeight);
                }

                var bannerWidth = PvpTeamStyle.BannerWidth(bannerHeight);
                return new WinnerArt(-bannerWidth / 2f, bannerWidth, bannerHeight, bannerHeight);
            }

            var height = WinnerBannerHeight * scale;
            var width = PvpTeamStyle.FlagWidth(height);
            if (flagCount > 1)
            {
                var groupWidth = (width * flagCount) - (FlagOverlap(flagCount) * scale * (flagCount - 1));
                if (flagCount >= AllTeamsTied)
                {
                    return new WinnerArt(-groupWidth / 2f, groupWidth, height, height + ((SideFlagDrop - ThreeWayLift - ThreeWayBottomTrim) * scale), ThreeWayLift * scale);
                }

                return new WinnerArt(-groupWidth / 2f, groupWidth, height, height - (PlaceRaise * scale));
            }

            return new WinnerArt(-WinnerPoleOffset() - (width * FlagPoleShare), width, height, height - (PlaceRaise * scale));
        }

        #endregion
    }

    #endregion
}
