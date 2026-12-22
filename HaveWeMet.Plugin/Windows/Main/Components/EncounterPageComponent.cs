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

namespace HaveWeMet;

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
    private const string FateFailedHeading = "Failed";
    private const string FatesBeatenLabel = "FATEs Beaten";
    private const string FatesFailedLabel = "FATEs Failed";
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
    private List<TreasureSummon> Summons = [];
    private int? ChamberReached;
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

    public int OpenedEventId => this.OpenedEvent?.Id ?? 0;

    public EncounterEvent? CurrentEvent => this.OpenedEvent;

    public bool IsFarmOpen => this.OpenedFarm != null;

    private string FirstTabLabel => this.IsInteraction ? InteractionsTabLabel : this.IsHuntTrain ? this.IsTrainHunt ? TrainTabLabel : SRankTabLabel : this.IsRun ? RunTabLabel : EncounterTabLabel;

    private bool IsTrainHunt => this.IsHuntTrain &&
                                HuntNames.IsTrain(this.OpenedEncounter?.HuntLabel);

    private bool IsDraw => this.Winners.Count > 1;

    private bool ShowsDeaths => this.OpenedEvent is { Type: EncounterEventType.FieldOpRaid } raid
        ? DutySettings.ForRaid(raid.GameId).ShowDeaths
        : this.OpenedEncounter is { } encounter &&
          DutySettings.ShowsDeaths(encounter.TerritoryTypeId);

    private IEnumerable<int> PartyPlayerIds => this.Participants.Select(p => p.PlayerId);

    #endregion

    #region Constructors

    public EncounterPageComponent(IMainPresenter presenter)
    {
        this.Presenter = presenter;
        this.Events = new EncounterEventsComponent(this.OpenEvent, this.AfterEventDeleted);
    }

    #endregion

    #region Methods

    private void AfterEventDeleted(bool encounter_remains)
    {
        if (!encounter_remains)
        {
            this.Presenter.HidePanel();
        }
        else if (this.OpenedEncounter != null)
        {
            this.Open(this.OpenedEncounter.Id);
        }
    }

    public void Open(int encounter_id)
    {
        if (this.OpenedEncounter?.Id != encounter_id ||
            this.IsFarmOpen)
        {
            this.Tabs.Select(0);
        }

        this.MedalsHidden = false;
        this.OpenedEvent = null;
        this.OpenedFarm = null;
        this.ParentFarm = FarmParties.Find(encounter_id);
        this.OpenedEncounter = PlayerEncounterService.GetEncounter(encounter_id);
        (this.Title, this.IsHighEnd) = DescribeLocation(this.OpenedEncounter);
        this.Pull = this.IsHighEnd ? RepositoryContext.EncounterRepository.GetLongestPull(encounter_id) : null;
        this.Summons = RepositoryContext.TreasureDungeonRepository.GetSummons(encounter_id);
        this.ChamberReached = RepositoryContext.TreasureDungeonRepository.GetChamberReached(encounter_id);
        this.IsHuntTrain = this.OpenedEncounter?.IsHuntTrain == true;
        this.RouteMarks = this.IsHuntTrain ? RepositoryContext.HuntTrainRepository.GetMarks(encounter_id) : [];
        this.Teleports = this.IsHuntTrain ? RepositoryContext.HuntTrainRepository.GetTeleports(encounter_id) : [];
        this.RouteLegs = this.IsTrainHunt ? HuntRoute.Legs(this.RouteMarks, this.Teleports) : [];
        this.TeleportsFrom = this.IsTrainHunt ? HuntRoute.TeleportsFrom(this.RouteMarks, this.Teleports) : [];
        this.HuntZones = HuntRoute.Zones(this.RouteMarks, this.Teleports, this.RouteLegs).Where(ZoneVisitMap.CanDraw)
                                                                                         .ToList();
        this.HuntZoneIndex = 0;
        this.ShowHuntZone();
        this.PlaceBills();
        if (this.IsHuntTrain)
        {
            this.Title = this.OpenedEncounter!.HuntLabel ?? HuntTrainLabel.Name;
        }

        this.IsZoneVisit = this.OpenedEncounter?.IsZoneVisit == true;
        this.VisitDots = this.IsZoneVisit ? LoadVisitDots(encounter_id) : [];
        this.IsInteraction = this.OpenedEncounter?.IsInteraction == true;
        this.InteractionVisitId = this.IsInteraction ? RepositoryContext.InteractionRepository.FindVisitId(encounter_id) : null;
        this.IsFateFarm = this.OpenedEncounter?.IsFateFarm == true;
        this.LoadFates();

        if (this.IsZoneVisit ||
            this.IsInteraction)
        {
            this.Title = ZoneVisitNames.Name(this.OpenedEncounter!.TerritoryTypeId, this.OpenedEncounter.Ward);
            this.VisitHeading = BuildVisitHeading(this.OpenedEncounter, this.Title);
            this.VisitMap.Reset();
        }
        this.YourCharacterName = CharacterName(this.OpenedEncounter?.YourContentId);
        this.Participants = this.LoadParticipants(encounter_id);
        this.IsRun = this.OpenedEncounter != null &&
                     DeepDungeonSets.IsSet(this.OpenedEncounter.TerritoryTypeId);
        this.HasEvents = this.IsRun ||
                         (this.OpenedEncounter != null &&
                          DutyCategories.IsFieldOpVisit(this.OpenedEncounter.TerritoryTypeId));
        this.EarlierVisitId = this.HasEvents &&
                              !this.IsRun ? FieldOpVisits.EarlierVisit(encounter_id) : null;
        this.IsMerging = false;
        this.RunDuration = this.IsRun ? DeepDungeonRun.TotalDuration(encounter_id) : 0;
        this.RunLastPlayed = this.IsRun ? DeepDungeonRun.LastPlayed(encounter_id) : 0;
        this.LoadMatch(this.OpenedEncounter);
        this.Events.Load(encounter_id, this.IsRun);
        this.LoadPartyStyle();
        this.ClearPartyAssignments();
    }

    public void OpenFarm(FarmParty farm)
    {
        this.Open(farm.Latest.EncounterId);
        if (this.OpenedEncounter == null)
        {
            return;
        }

        this.OpenedFarm = new FarmRuns(farm);
        this.Participants = this.LoadFarmParticipants(this.OpenedFarm);
        this.Tabs.Select(EncounterTabIndex);
        this.LoadPartyStyle();
    }

    private List<Participant> LoadFarmParticipants(FarmRuns farm)
    {
        return this.WithGoats(this.WithYouInParty(farm.Players));
    }

    private void LoadMatch(Encounter? encounter)
    {
        this.MatchMode = encounter == null ? null : PvpModes.Of(encounter.TerritoryTypeId);
        this.YourTeam = encounter == null ? null : PvpStats.YourTeam(encounter);
        this.WinningTeam = encounter == null ? null : PvpStats.WinningTeam(encounter);
        var teams = this.Participants.Select(p => p.Team)
                                     .Append(this.YourTeam)
                                     .OfType<int>();
        this.TeamOrder = encounter == null ||
                         this.WinningTeam == null ? [] : PvpStats.TeamOrder(encounter, teams);
        this.Winners = encounter == null ||
                       this.WinningTeam is not { } winner ? [] : this.WinnersOf(encounter, winner);
        this.LoadStatistics(encounter);
    }

    private void LoadStatistics(Encounter? encounter)
    {
        var showsStatistics = encounter != null &&
                              PvpSettings.ForTerritory(encounter.TerritoryTypeId).ShowMatchStatistics &&
                              this.Participants.Any(p => p.Statistics != null);
        this.ObjectiveName = encounter == null ? null : PvpStats.ObjectiveName(encounter.TerritoryTypeId);
        this.SplitsDamage = this.Participants.Any(p => p.Statistics?.DamageToOther != null);
        var showsObjective = showsStatistics &&
                             this.ObjectiveName != null &&
                             this.Participants.Any(p => p.Statistics?.Objective != null);
        this.VisibleSorts = [.. ScoreSorts];
        if (showsStatistics)
        {
            this.VisibleSorts.AddRange(StatisticSorts);
        }

        if (showsStatistics &&
            this.SplitsDamage)
        {
            this.VisibleSorts.Insert(this.VisibleSorts.IndexOf(PlayerSort.DamageDealt) + 1, PlayerSort.DamageToOther);
        }

        if (showsObjective)
        {
            this.VisibleSorts.Add(PlayerSort.Objective);
        }

        this.StatColumns = this.VisibleSorts.Where(IsStatisticSort)
                                            .Select(s => new StatColumn(this.SortName(s), p => this.StatText(s, StatValue(s, p))))
                                            .ToList();
        if (this.Participants.Any(p => p.Tier != null))
        {
            this.StatColumns.Insert(0, new StatColumn(TierHeading, participant => participant.Tier?.ToString() ?? string.Empty));
        }

        if (!this.VisibleSorts.Contains(this.SortBy))
        {
            this.SortBy = PlayerSort.Team;
        }
    }

    private static bool IsStatisticSort(PlayerSort sort)
    {
        return sort is PlayerSort.Objective or PlayerSort.DamageToOther ||
               StatisticSorts.Contains(sort);
    }

    private string SortName(PlayerSort sort)
    {
        return sort switch
        {
            PlayerSort.DamageDealt => this.SplitsDamage ? DamageToPcsLabel : DamageDealtLabel,
            PlayerSort.DamageToOther => DamageToOtherLabel,
            PlayerSort.DamageTaken => DamageTakenLabel,
            PlayerSort.HpRestored => HpRestoredLabel,
            PlayerSort.Objective => this.ObjectiveName ?? string.Empty,
            _ => sort.ToString(),
        };
    }

    private static int? StatValue(PlayerSort sort, Participant participant)
    {
        return sort switch
        {
            PlayerSort.DamageDealt => participant.Statistics?.DamageDealt,
            PlayerSort.DamageToOther => participant.Statistics?.DamageToOther,
            PlayerSort.DamageTaken => participant.Statistics?.DamageTaken,
            PlayerSort.HpRestored => participant.Statistics?.HpRestored,
            PlayerSort.Objective => participant.Statistics?.Objective,
            _ => null,
        };
    }

    private string StatText(PlayerSort sort, int? value)
    {
        return value switch
        {
            null => string.Empty,
            { } objective when sort == PlayerSort.Objective &&
                               this.OpenedEncounter is { } encounter => PvpStats.ObjectiveText(encounter.TerritoryTypeId, objective),
            { } number => number.ToString(StatNumberFormat, CultureInfo.CurrentCulture),
        };
    }

    public void Draw()
    {
        this.OpenMergedVisit();
        this.MergePrompt.Draw();
        using var child = ImRaii.Child("###EncounterPage", new Vector2(-1, 0), false, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
        if (!child.Success)
        {
            return;
        }

        var canReturnToVisit = this.OpenedEvent != null;
        var canReturnToFarm = this.ParentFarm != null &&
                              !this.IsFarmOpen;
        var canReturn = this.Presenter.CanReturnToPlayer ||
                        this.Presenter.CanReturnToSession;
        var showsMedalToggle = this.OpenedEvent == null &&
                               this.OpenedEncounter is { } encounter &&
                               MedalToggle.IsAvailable(encounter.TerritoryTypeId);
        var showsMerge = this.OpenedEvent == null &&
                         this.EarlierVisitId != null;
        var showsMapPicker = this.OpenedEvent == null &&
                             this.IsZoneVisit &&
                             this.OpenedEncounter is { } visit &&
                             ZoneVisitMap.HasMapChoice(visit.TerritoryTypeId);
        var hasFooter = canReturnToVisit ||
                        canReturnToFarm ||
                        canReturn ||
                        showsMedalToggle ||
                        showsMerge ||
                        showsMapPicker;
        var footerHeight = hasFooter ? Helper.FooterHeight * ImGuiHelpers.GlobalScale : 0f;
        this.ContentCanvas.Draw(new Vector2(-1, -footerHeight), this.DrawContent);

        if (canReturnToVisit)
        {
            this.DrawReturnToVisit();
        }

        if (canReturnToFarm &&
            Helper.FooterButtonLeft(this.ParentFarm!.IsFocused ? ReturnToFocusedLabel : ReturnToFarmLabel, ReturnToFarmTooltip))
        {
            this.ReturnToFarm();
        }

        if (canReturn &&
            this.DrawBackButton(canReturnToVisit ||
                                canReturnToFarm))
        {
            this.GoBack();
        }

        if (showsMedalToggle &&
            MedalToggle.DrawFooterButton(canReturn, this.MedalsHidden))
        {
            this.MedalsHidden = !this.MedalsHidden;
        }

        if (showsMerge)
        {
            this.DrawMergeButton(canReturn);
        }

        if (showsMapPicker)
        {
            this.DrawMapPicker(canReturnToVisit ||
                               canReturn);
        }
    }

    private void DrawMapPicker(bool beside_other_button)
    {
        if (beside_other_button)
        {
            ImGui.SameLine();
        }

        var width = this.MapPickerDrawnWidth > 0 ? this.MapPickerDrawnWidth : ZoneVisitMap.MapPickerWidth * ImGuiHelpers.GlobalScale;
        ImGui.SetCursorPosX(ImGui.GetContentRegionMax().X - width);
        this.VisitMap.DrawMapPicker(this.OpenedEncounter!.TerritoryTypeId, this.VisitDots);
        this.MapPickerDrawnWidth = ImGui.GetItemRectSize().X;
    }

    private bool DrawBackButton(bool after_other_button)
    {
        var (label, tooltip) = this.Presenter.CanReturnToSession ? (BackToSessionLabel, BackToSessionTooltip) : (PanelLabels.BackToPlayer, PanelLabels.BackToPlayerTooltip);
        return after_other_button ? Helper.FooterButtonAfter(label, tooltip) : Helper.FooterButtonLeft(label, tooltip);
    }

    private void ReturnToFarm()
    {
        if (this.ParentFarm is not { } farm)
        {
            return;
        }

        this.Presenter.ShowFarmInPlace(farm);
        this.Tabs.Select(EventsTabIndex);
    }

    private void GoBack()
    {
        if (this.Presenter.CanReturnToSession)
        {
            this.Presenter.ReturnToSession();
        }
        else
        {
            this.Presenter.ReturnToPlayer();
        }
    }

    private void DrawMergeButton(bool beside_other_button)
    {
        if (beside_other_button)
        {
            ImGui.SameLine();
        }

        if (Helper.FooterButton(MergeVisitLabel, MergeVisitTooltip, !this.IsMerging))
        {
            this.MergePrompt.AskToConfirm(string.Format(MergeQuestionFormat, this.Title), MergeLabel, this.MergeWithEarlierVisit);
        }
    }

    private void MergeWithEarlierVisit()
    {
        if (this.OpenedEncounter is not { } visit ||
            this.EarlierVisitId is not { } earlierId)
        {
            return;
        }

        FieldOpVisits.RequestMerge(visit.Id, earlierId);
        this.IsMerging = true;
    }

    private void OpenMergedVisit()
    {
        if (!this.IsMerging ||
            FieldOpVisits.IsMergePending ||
            this.EarlierVisitId is not { } mergedId)
        {
            return;
        }

        this.IsMerging = false;
        this.Presenter.OpenEncounter(mergedId);
    }

    private void DrawContent()
    {
        if (this.OpenedEncounter == null)
        {
            ImGui.TextUnformatted(PanelLabels.EncounterNotFound);
            return;
        }

        var encounter = this.OpenedEncounter;
        if (this.OpenedEvent is { } openedEvent)
        {
            this.DrawEventContent(openedEvent);
            return;
        }

        if (this.OpenedFarm is { } farm)
        {
            this.DrawFarmContent(farm, encounter);
            return;
        }

        if (this.IsHuntTrain)
        {
            HuntTrainLabel.Heading(this.Title);
        }
        else if (encounter.IsFateFarm)
        {
            FateLabel.AllHeading();
        }
        else if (this.IsInteraction)
        {
            InteractionLabel.Heading(EncounterFormat.LocalTime(encounter.Created), this.Participants.Select(p => p.Name)
                                                                                                    .ToList());
        }
        else if (this.IsZoneVisit)
        {
            DefaultTagLabel.AreaHeading(encounter.TerritoryTypeId, this.VisitHeading);
        }
        else if (encounter.IsRanked)
        {
            DefaultTagLabel.MapHeading(encounter.TerritoryTypeId, this.Title, encounter.IsRanked);
        }
        else
        {
            DefaultTagLabel.DutyHeading(encounter.TerritoryTypeId, this.Title);
        }

        RouletteLabel.UnderHeading(encounter.RouletteId);
        PanelText.SectionBreak();
        this.Tabs.Draw(this.BuildTabs(this.FirstTabLabel, () => this.DrawEncounterTab(encounter), this.HasEvents), show_single_tab: true);
    }

    private void DrawFarmContent(FarmRuns farm, Encounter latest_run)
    {
        FarmPartyLabel.Heading(farm.Farm, this.Title);
        PanelText.SectionBreak();
        List<PillTab> tabs =
        [
            new(farm.Farm.IsFocused ? farm.Farm.Name : FarmTabLabel, () => this.DrawFarmTab(farm, latest_run)),
            new(PanelLabels.Encounters, () => farm.DrawList(this.Presenter.ShowEncounterInPlace)),
        ];
        if (this.Participants.Count > 0)
        {
            tabs.Add(new PillTab(PlayerSettingsTabLabel, this.DrawPlayerSettingsTab));
        }

        this.Tabs.Draw(tabs, show_single_tab: true);
    }

    private void DrawFarmTab(FarmRuns farm, Encounter latest_run)
    {
        ScrollCanvas.Block(() => this.DrawFarmDetails(farm, latest_run));
        if (this.Participants.Count == 0)
        {
            return;
        }

        PanelText.SectionBreak();
        this.DrawParticipants();
    }

    private void DrawFarmDetails(FarmRuns farm, Encounter latest_run)
    {
        if (this.PartyFinderPiece(latest_run) is { } piece)
        {
            CollisionRow.Draw(() => this.DrawFarmSummary(farm), piece);
        }
        else
        {
            this.DrawFarmSummary(farm);
        }
    }

    private void DrawFarmSummary(FarmRuns farm)
    {
        LabelRow(StartedLabel, EncounterFormat.LocalTime(farm.Farm.First.Created));
        LabelRow(LastPlayedLabel, EncounterFormat.LocalTime(farm.Farm.Latest.Created));
        LabelRow(Language.Duration, farm.Duration.ToDuration());
        this.DrawYourCharacter();
        DefaultTagLabel.YourJobs(farm.YourJobIds, farm.YourJobPairs);
        if (farm.YourBestScore is { } bestScore)
        {
            LabelRow(BestBrawlerScoreLabel, BrawlerScores.Text(bestScore));
        }

        if (this.ShowsDeaths &&
            farm.YourDeaths is { } yourDeaths)
        {
            LabelRow(PanelLabels.YourDeaths, yourDeaths.ToString());
        }

        var clears = farm.Farm.Clears;
        if (farm.Wipes is { } wipes &&
            (this.IsHighEnd ||
             wipes > 0))
        {
            LabelRow(PanelLabels.Pulls, (wipes + clears).ToString(CultureInfo.CurrentCulture));
        }

        if (DutySettings.ShowsClears(farm.Farm.TerritoryId))
        {
            LabelRow(TimesClearedLabel, clears.ToString(CultureInfo.CurrentCulture), clears > 0 ? ClearedMark.Color(farm.Farm.TerritoryId) : null);
        }

        if (this.IsHighEnd &&
            farm.FurthestPull is { } furthestPull)
        {
            LabelRow(LongestPullLabel, DescribePull(furthestPull));
        }
    }

    private void DrawEventContent(EncounterEvent opened_event)
    {
        DefaultTagLabel.EventHeading(opened_event, this.OpenedEventName);
        PanelText.SectionBreak();
        this.Tabs.Draw(this.BuildTabs(this.IsRun ? FloorSetTabLabel : EncounterTabLabel, () => this.DrawEventTab(opened_event), false), show_single_tab: true);
    }

    private List<PillTab> BuildTabs(string first_tab_label, Action draw_first_tab, bool shows_events)
    {
        var tabs = new List<PillTab>();
        if (this.IsHuntTrain &&
            this.OpenedEvent == null &&
            this.HuntZones.Count > 0)
        {
            tabs.Add(new PillTab(MapInfoTabLabel, this.DrawHuntMap));
        }

        if (this.IsFateFarm &&
            this.OpenedEncounter is { } farm)
        {
            this.AddFateTabs(tabs, farm);
        }
        else if (!this.IsHuntTrain ||
                 this.IsTrainHunt ||
                 this.OpenedEvent != null ||
                 !this.AllBillsOnMap)
        {
            tabs.Add(new PillTab(first_tab_label, draw_first_tab));
        }

        if (((this.IsZoneVisit &&
              this.Participants.Count > 0) ||
             (this.IsInteraction &&
              this.Participants.Count > 1)) &&
            this.OpenedEvent == null)
        {
            tabs.Add(new PillTab(VisitPlayersTabLabel, this.DrawParticipants));
        }

        if (!this.IsHuntTrain &&
            !this.IsInteraction &&
            !this.IsFateFarm &&
            this.OpenedEvent == null &&
            this.OpenedEncounter is { } visit &&
            this.VisitInteractions.HasRows(visit.Id))
        {
            tabs.Add(new PillTab(InteractionsTabLabel, () => this.VisitInteractions.DrawEncounterList(false, this.Presenter.OpenEncounter)));
        }

        if (this.IsHuntTrain &&
            this.OpenedEvent == null &&
            this.OpenedEncounter is { } hunt)
        {
            tabs.Add(new PillTab(HuntersTabLabel, () => this.DrawHuntPlayersTab(hunt)));
        }

        if (shows_events)
        {
            tabs.Add(new PillTab(this.IsRun ? FloorSetsTabLabel : EventsTabLabel, this.Events.Draw));
        }

        if (this.PartyFinderListingWithoutRoom() is { } listing)
        {
            tabs.Add(new PillTab(PartyFinderTabLabel, () => DrawPartyFinderTab(listing)));
        }

        if (this.Participants.Count > 0)
        {
            tabs.Add(new PillTab(PlayerSettingsTabLabel, this.DrawPlayerSettingsTab));
        }

        if (this.OpenedEvent == null &&
            this.OpenedEncounter is { } remembered)
        {
            tabs.Add(new PillTab(NotesTabLabel, () => this.DrawNotesTab(remembered)));
        }

        return tabs;
    }

    private void AddFateTabs(List<PillTab> tabs, Encounter farm)
    {
        this.RefreshFates(farm);
        if (this.HuntZones.Count > 0)
        {
            tabs.Add(new PillTab(MapInfoTabLabel, this.DrawHuntMap));
        }

        if (this.FateTallies.Count > 0)
        {
            tabs.Add(new PillTab(FateLabel.AllName, () => ScrollCanvas.Block(() => DrawCenteredTable(this.FateColumns(), this.FateTallies))));
        }

        tabs.Add(new PillTab(VisitPlayersTabLabel, () => this.DrawHuntPlayersTab(farm)));
    }

    private void RefreshFates(Encounter farm)
    {
        if (this.LoadedFatesVersion == FateFarms.Version)
        {
            return;
        }

        this.LoadFates();
        this.Participants = this.LoadParticipants(farm.Id);
    }

    private void LoadFates()
    {
        this.LoadedFatesVersion = FateFarms.Version;
        this.FateTallies = this.IsFateFarm ? FateFarms.Tallies(this.OpenedEncounter!.Id) : [];
        if (!this.IsFateFarm)
        {
            return;
        }

        this.Title = FateLabel.AllName;
        this.HuntZones = this.FateTallies.Select(t => t.TerritoryId)
                                         .Distinct()
                                         .Where(ZoneVisitMap.CanDraw)
                                         .ToList();
        this.FateTallies = this.FateTallies.OrderBy(t => this.HuntZones.IndexOf(t.TerritoryId))
                                           .ThenByDescending(t => t.Attempts)
                                           .ToList();
    }

    private void DrawNotesTab(Encounter encounter)
    {
        this.LoadMemory(encounter.Id);
        var rating = this.Rating;
        if (RatingMark.DrawCycleRow(ref rating))
        {
            this.Rating = rating;
            RepositoryContext.EncounterRepository.SetRating(encounter.Id, this.Rating);
            EncounterRatings.Forget();
        }

        var notes = this.Notes;
        ImGui.PushID("EncounterNotesText");
        var changed = WrappingTextBox.Draw(ref notes, EncounterNotesHint, MinEncounterNotesLines);
        ImGui.PopID();
        if (changed)
        {
            this.Notes = notes;
            RepositoryContext.EncounterRepository.SetNotes(encounter.Id, notes);
        }
    }

    private void LoadMemory(int encounter_id)
    {
        if (this.MemoryEncounterId == encounter_id)
        {
            return;
        }

        this.MemoryEncounterId = encounter_id;
        (this.Rating, this.Notes) = RepositoryContext.EncounterRepository.GetMemory(encounter_id);
    }

    public void Close()
    {
        this.OpenedEvent = null;
        this.OpenedFarm = null;
        this.ParentFarm = null;
        this.OpenedEncounter = null;
    }

    public void OpenEvent(EncounterEvent encounter_event)
    {
        this.OpenedEvent = encounter_event;
        this.OpenedEventName = FieldOpEvents.Name(encounter_event);
        this.YourEventMarkers = this.YourMarkers(encounter_event);
        this.Participants = this.LoadEventParticipants(encounter_event);
        this.Tabs.Select(EncounterTabIndex);
        this.LoadPartyStyle();
        this.ClearPartyAssignments();
    }

    private void DrawReturnToVisit()
    {
        if (this.OpenedEncounter is not { } encounter)
        {
            return;
        }

        ImGui.SetCursorPosX(ImGui.GetWindowContentRegionMin().X);
        var clicked = DefaultTagLabel.ClickableDuty("###ReturnToVisit", encounter.TerritoryTypeId, this.Title, ReturnToPrefix);
        Gw.TooltipFor(ImGui.IsItemHovered(), this.IsRun ? ReturnToRunTooltip : ReturnToVisitTooltip);
        if (clicked)
        {
            this.ReturnToVisit();
        }
    }

    private void ReturnToVisit()
    {
        if (this.OpenedEncounter == null)
        {
            return;
        }

        this.OpenedEvent = null;
        this.Participants = this.LoadParticipants(this.OpenedEncounter.Id);
        this.Tabs.Select(EventsTabIndex);
        this.LoadPartyStyle();
        this.ClearPartyAssignments();
    }

    private void DrawEventTab(EncounterEvent opened_event)
    {
        ScrollCanvas.Block(() => this.DrawEventSummary(opened_event));
        if (this.Participants.Count == 0)
        {
            return;
        }

        PanelText.SectionBreak();
        this.DrawParticipants();
    }

    private void DrawEventSummary(EncounterEvent opened_event)
    {
        LabelRow(PanelLabels.Date, EncounterFormat.LocalTime(opened_event.Started));
        LabelRow(PanelLabels.TimeAgo, opened_event.Started.ToTimeSpan());
        if (opened_event.Ended > 0)
        {
            LabelRow(Language.Duration, EncounterFormat.Duration(opened_event.Started, opened_event.Ended));
        }

        this.DrawYourCharacter();
        DefaultTagLabel.YourJobs(opened_event.YourJobIds, opened_event.YourJobPairs);
        if (this.ShowsDeaths &&
            opened_event.YourDeaths is { } yourDeaths)
        {
            LabelRow(PanelLabels.YourDeaths, yourDeaths.ToString());
        }

        DefaultTagLabel.YourMarkers(this.YourEventMarkers);
    }

    private IReadOnlyList<uint> YourMarkers(EncounterEvent encounter_event)
    {
        return this.OpenedEncounter?.YourContentId is { } contentId &&
               ServiceContext.PlayerCacheService.GetPlayer(contentId) is { } you
            ? PlayerEncounterService.RaidMarkers(encounter_event, you.Id)
            : [];
    }

    private List<Participant> LoadEventParticipants(EncounterEvent encounter_event)
    {
        return this.WithPreviousMarkers(this.WithYouInParty(FieldOpEvents.Players(encounter_event.Id)
            .Select(e => Participant.Create(e.PlayerId, e.AllJobIds, e.JobPairs, e.Deaths, PlayerEncounterService.RaidMarkers(encounter_event, e.PlayerId)) with { InParty = e.InParty })),
            IsRaidEvent(encounter_event) ? LeadMarkers.RaidMarkers : []);
    }

    private void ReloadParticipants()
    {
        if (this.OpenedEvent != null)
        {
            this.Participants = this.LoadEventParticipants(this.OpenedEvent);
        }
        else if (this.OpenedFarm != null)
        {
            this.Participants = this.LoadFarmParticipants(this.OpenedFarm = new FarmRuns(this.OpenedFarm.Farm));
        }
        else if (this.OpenedEncounter != null)
        {
            this.Participants = this.LoadParticipants(this.OpenedEncounter.Id);
        }
    }

    private void DrawEncounterTab(Encounter encounter)
    {
        if (this.IsHuntTrain)
        {
            this.DrawHuntTrainTab(encounter);
            return;
        }

        if (this.IsInteraction)
        {
            this.DrawInteractionTab(encounter);
            return;
        }

        if (this.IsZoneVisit)
        {
            this.DrawZoneVisitTab(encounter);
            return;
        }

        ScrollCanvas.Block(() => this.DrawSummary(encounter));
        if (this.Participants.Count == 0)
        {
            return;
        }

        PanelText.SectionBreak();
        this.DrawParticipants();
    }

    private void DrawInteractionTab(Encounter encounter)
    {
        if (!this.EncounterInteractions.HasRows(encounter.Id))
        {
            return;
        }

        if (this.EncounterInteractions.PlayerCount != this.Participants.Count)
        {
            this.Participants = this.LoadParticipants(encounter.Id);
        }

        Action? openVisit = this.InteractionVisitId is { } visitId ? () => this.Presenter.OpenEncounter(visitId) : null;
        Action? openSession = openVisit != null &&
                              encounter.SessionStarted is { } started ? () => this.Presenter.OpenSession(started) : null;
        this.EncounterInteractions.DrawEncounter(encounter.WorldId, this.OpenPlayer, openSession, openVisit);
    }

    private void DrawZoneVisitTab(Encounter encounter)
    {
        if (ZoneVisitMap.CanDraw(encounter.TerritoryTypeId))
        {
            this.VisitMap.Draw(VisitMapId, encounter.TerritoryTypeId, this.VisitDots, this.OpenPlayer);
        }
    }

    private static string BuildVisitHeading(Encounter encounter, string area)
    {
        var place = encounter.WorldId is { } worldId ? $"{area} [{Sheets.GetWorldNameById(worldId)}]" : area;
        return string.Join(VisitHeadingSeparator, EncounterFormat.LocalTime(encounter.Created), place);
    }

    private static List<MapDot> LoadVisitDots(int encounter_id)
    {
        return PlayerEncounterService.GetPlayerEncountersByEncounter(encounter_id)
            .Where(p => p.X != null &&
                        p.Z != null)
            .Select(ToMapDot)
            .ToList();
    }

    private static MapDot ToMapDot(PlayerEncounter player_encounter)
    {
        var player = ServiceContext.PlayerDataService.GetPlayer(player_encounter.PlayerId);
        return new MapDot(player_encounter.PlayerId, player, player?.Name ?? string.Empty, player_encounter.X!.Value, player_encounter.Z!.Value, player_encounter.Created, player_encounter.MapId);
    }

    private void DrawHuntMap()
    {
        if (this.HuntZones.Count > 1)
        {
            this.DrawHuntZoneStepper();
        }

        var territoryId = this.HuntZones[Math.Clamp(this.HuntZoneIndex, 0, this.HuntZones.Count - 1)];
        if (this.IsFateFarm)
        {
            this.HuntMap.Draw(HuntMapId, territoryId, [], _ => { }, this.FateTallies.Where(t => t.TerritoryId == territoryId)
                                                                                    .Select(FatePin)
                                                                                    .ToList());
            return;
        }

        var markPins = this.LabeledMarks().Where(e => e.Mark.TerritoryId == territoryId)
                                          .Select(e => new MapPin(e.Mark.X, e.Mark.Z, HuntMarks.Name(e.Mark.MarkId), HuntTrainLabel.HuntIconId, e.Label, this.TeleportNote(e.Mark)));
        var pins = this.TeleportPins(territoryId).Concat(this.DeparturePins(territoryId))
                                                 .Concat(markPins)
                                                 .ToList();
        var bills = this.MapBills.GetValueOrDefault(territoryId) ?? [];
        this.HuntMap.Draw(HuntMapId, territoryId, [], _ => { }, pins, (mapMin, mapSize) => HuntBills.DrawOnMap(bills, mapMin, mapSize), this.RouteLegs.Where(l => l.TerritoryId == territoryId)
                                                                                                                                                      .ToList());
    }

    private IEnumerable<MapPin> TeleportPins(uint territory_id)
    {
        return this.Teleports
        .Where(t => t.TerritoryId == territory_id)
        .GroupBy(t => (t.ByGate, Name: ArrivalName(t)))
        .Select(g => new MapPin(g.First()
                                 .X, g.First()
                                      .Z, $"{(g.Key.ByGate ? CameThroughText : TeleportedToText)} {g.Key.Name}\n{string.Join('\n', g.Select(t => EncounterFormat.LocalTime(t.Landed)))}", g.Key.ByGate ? Aetherytes.GateIconId : Aetherytes.IconId));
    }

    private PinNote? TeleportNote(HuntTrainMark mark)
    {
        if (!this.TeleportsFrom.TryGetValue(mark, out var teleport))
        {
            return null;
        }

        var name = Aetherytes.NearestName(teleport.TerritoryId, teleport.X, teleport.Z);
        return new PinNote(Aetherytes.TeleportIconId, name, $"{TeleportedToText} {name}\n{ZoneName(teleport.TerritoryId)}\n{EncounterFormat.LocalTime(teleport.Landed)}");
    }

    private IEnumerable<MapPin> DeparturePins(uint territory_id)
    {
        return this.RouteLegs
        .Where(l => l.TerritoryId == territory_id &&
                    l.LeavesFor != null)
        .Select(l => new MapPin(l.To.X, l.To.Y, DepartureLabel(l), Aetherytes.GateIconId));
    }

    private static string DepartureLabel(RouteLeg leg)
    {
        return leg.LeavesFor == leg.TerritoryId ? EnteredGateText : $"Left for {ZoneName(leg.LeavesFor!.Value)}";
    }

    private static string ArrivalName(HuntTeleport arrival)
    {
        return arrival.ByGate
        ? Aetherytes.NearestGateName(arrival.TerritoryId, arrival.X, arrival.Z)
        : Aetherytes.NearestName(arrival.TerritoryId, arrival.X, arrival.Z);
    }

    private static MapPin FatePin(FateTally tally)
    {
        var lines = new List<string> { FateLabel.Name(tally.FateId) };
        if (tally.Beaten > 0)
        {
            lines.Add($"{FateBeatenHeading} {tally.Beaten}");
        }

        if (tally.Failed > 0)
        {
            lines.Add($"{FateFailedHeading} {tally.Failed}");
        }

        return new(tally.X, tally.Z, string.Join('\n', lines), DutyCategories.FateIconId, tally.Attempts.ToString(CultureInfo.CurrentCulture));
    }

    private List<RowTable.RowColumn<FateTally>> FateColumns()
    {
        List<RowTable.RowColumn<FateTally>> columns =
        [
            new(FateHeading, tally => FateLabel.Width(tally.FateId), tally => FateLabel.Pill(tally.FateId)),
            RowTable.TextColumn<FateTally>(RouteLocationHeading, tally => ZoneName(tally.TerritoryId)),
        ];
        if (this.FateTallies.Any(t => t.Beaten > 0))
        {
            columns.Add(RowTable.TextColumn<FateTally>(FateBeatenHeading, tally => CountText(tally.Beaten)));
        }

        if (this.FateTallies.Any(t => t.Failed > 0))
        {
            columns.Add(RowTable.TextColumn<FateTally>(FateFailedHeading, tally => CountText(tally.Failed)));
        }

        return columns;
    }

    private static string CountText(int count)
    {
        if (count == 0)
        {
            return string.Empty;
        }

        return count.ToString(CultureInfo.CurrentCulture);
    }

    private void DrawHuntZoneStepper()
    {
        var (previousLabel, nextLabel) = this.IsFateFarm ? (PreviousMapLabel, NextMapLabel) : (PreviousHuntLabel, NextHuntLabel);
        var start = ImGui.GetCursorPosX();
        var available = ScrollCanvas.VisibleWidth() - start;
        if (GlassControls.Button(previousLabel))
        {
            this.StepHuntZone(-1);
        }

        var spacing = ImGui.GetStyle().ItemSpacing.X;
        var previousEnd = start + ImGui.GetItemRectSize().X + spacing;
        var buttonPadding = ImGui.GetItemRectSize().X - ImGui.CalcTextSize(previousLabel).X;
        var pickerWidth = HuntZonePickerWidth * ImGuiHelpers.GlobalScale;
        var pickerStart = Math.Max(start + ((available - pickerWidth) / 2f), previousEnd);
        ImGui.SameLine(pickerStart);
        if (Helper.Combo(HuntZoneKey, ref this.HuntZoneIndex, this.HuntZones.Select(ZoneName), HuntZonePickerWidth, false, false))
        {
            this.ShowHuntZone();
        }

        var nextWidth = ImGui.CalcTextSize(nextLabel).X + buttonPadding;
        ImGui.SameLine(Math.Max(start + available - nextWidth, pickerStart + pickerWidth + spacing));
        if (GlassControls.Button(nextLabel))
        {
            this.StepHuntZone(1);
        }
    }

    private void StepHuntZone(int step)
    {
        this.HuntZoneIndex = (this.HuntZoneIndex + step + this.HuntZones.Count) % this.HuntZones.Count;
        this.ShowHuntZone();
    }

    private void ShowHuntZone()
    {
        this.HuntMap.Reset();
        if (this.HuntZones.Count == 0 ||
            this.IsFateFarm)
        {
            return;
        }

        var territoryId = this.HuntZones[Math.Clamp(this.HuntZoneIndex, 0, this.HuntZones.Count - 1)];
        if (this.RouteMarks.All(m => m.TerritoryId != territoryId))
        {
            this.HuntMap.FocusOn(territoryId, this.RouteLegs.Where(l => l.TerritoryId == territoryId)
                                                            .SelectMany(l => l.Points)
                                                            .ToList());
        }
    }

    private IEnumerable<(HuntTrainMark Mark, string? Label)> LabeledMarks()
    {
        return this.IsTrainHunt
        ? this.NumberedRoute()
        : this.RouteMarks.Where(m => !IsMinion(m))
                         .Select(m => (m, HuntMarks.RankOf(m.MarkId)?.ToString()))
                         .Concat(this.LabeledMinions());
    }

    private IEnumerable<(HuntTrainMark Mark, string? Label)> LabeledMinions()
    {
        var minions = this.RouteMarks.Where(IsMinion)
                                     .ToList();
        return minions.Count > 1 ? Numbered(minions) : minions.Select(m => (m, (string?)null));
    }

    private IEnumerable<(HuntTrainMark Mark, string? Label)> NumberedRoute()
    {
        var numbered = Numbered(this.RouteMarks).ToList();
        if (numbered.Count < 2)
        {
            return numbered;
        }

        numbered[0] = (numbered[0].Mark, StartLabel);
        numbered[^1] = (numbered[^1].Mark, FinishLabel);
        return numbered;
    }

    private static IEnumerable<(HuntTrainMark Mark, string? Label)> Numbered(IEnumerable<HuntTrainMark> marks)
    {
        return marks.Select((m, i) => (m, (string?)(i + 1).ToString(CultureInfo.CurrentCulture)));
    }

    private static List<HuntTrainMark> BillMarks(IEnumerable<HuntTrainMark> marks)
    {
        return marks.DistinctBy(BillKey)
                    .ToList();
    }

    private static (uint NameId, HuntTrainMark? Mark) BillKey(HuntTrainMark mark)
    {
        var nameId = HuntMarks.NameId(mark.MarkId);
        if (IsMinion(mark))
        {
            return (nameId, null);
        }

        return (nameId, mark);
    }

    private static bool IsMinion(HuntTrainMark mark)
    {
        return HuntMarks.RankOf(mark.MarkId) == HuntRank.Minion;
    }

    private void PlaceBills()
    {
        this.MapBills = [];
        var billCount = this.HuntZones.Sum(t => BillMarks(this.RouteMarks.Where(m => m.TerritoryId == t)).Count);
        foreach (var territoryId in this.HuntZones)
        {
            var zoneMarks = this.RouteMarks.Where(m => m.TerritoryId == territoryId)
                                           .ToList();
            var markers = zoneMarks.Select(m => ZoneVisitMap.MapShareOf(territoryId, m.X, m.Z))
                                   .OfType<Vector2>()
                                   .ToList();
            var aetherytes = this.Teleports.Where(t => t.TerritoryId == territoryId)
                                           .Select(t => ZoneVisitMap.MapShareOf(territoryId, t.X, t.Z))
                                           .OfType<Vector2>()
                                           .ToList();
            var bills = BillMarks(zoneMarks);
            var (placed, _) = HuntBills.PlaceOnMap(bills, markers, aetherytes, this.PathPoints(territoryId).Concat(this.NoteSpots(zoneMarks))
                                                                                                           .ToList(), mark => ZoneVisitMap.MapShareOf(territoryId, mark.X, mark.Z));
            this.MapBills[territoryId] = placed;
        }

        this.AllBillsOnMap = this.MapBills.Values.Sum(p => p.Count) == billCount;
    }

    private IEnumerable<Vector2> NoteSpots(IEnumerable<HuntTrainMark> zone_marks)
    {
        return zone_marks
        .Where(this.TeleportsFrom.ContainsKey)
        .Select(m => ZoneVisitMap.MapShareOf(m.TerritoryId, m.X, m.Z))
        .OfType<Vector2>()
        .SelectMany(ZoneVisitMap.NoteSpots);
    }

    private List<Vector2> PathPoints(uint territory_id)
    {
        return this.RouteLegs
        .Where(l => l.TerritoryId == territory_id)
        .SelectMany(l => l.Points.Zip(l.Points.Skip(1)))
        .SelectMany(l => Enumerable.Range(0, PathSamples + 1)
                                   .Select(s => Vector2.Lerp(l.First, l.Second, s / (float)PathSamples)))
        .Select(p => ZoneVisitMap.MapShareOf(territory_id, p.X, p.Y))
        .OfType<Vector2>()
        .ToList();
    }

    private static string ZoneName(uint territory_id)
    {
        return ZoneVisitNames.Name(territory_id, null);
    }

    private void DrawHuntTrainTab(Encounter encounter)
    {
        if (this.DrawConductors())
        {
            PanelText.SectionBreak();
        }

        HuntBills.Draw(BillMarks(this.RouteMarks), TrainBillScale);
        if (!this.IsTrainHunt)
        {
            return;
        }

        PanelText.SectionBreak();
        ScrollCanvas.Block(this.DrawHuntRoute);
    }

    private void DrawHuntPlayersTab(Encounter encounter)
    {
        ScrollCanvas.Block(() => this.DrawHuntTrainSummary(encounter));
        if (this.Participants.Count == 0)
        {
            return;
        }

        PanelText.SectionBreak();
        this.DrawParticipants();
    }

    private void DrawHuntTrainSummary(Encounter encounter)
    {
        LabelRow(PanelLabels.Date, EncounterFormat.LocalTime(encounter.Created));
        LabelRow(PanelLabels.TimeAgo, encounter.Created.ToTimeSpan());
        LabelRow(Language.Duration, EncounterFormat.Duration(encounter.Created, encounter.Ended));
        this.DrawYourCharacter();
        DefaultTagLabel.YourJobs(encounter.YourJobIds, encounter.YourJobPairs);
        if (this.IsTrainHunt)
        {
            LabelRow(HuntMarksLabel, this.RouteMarks.Count.ToString(CultureInfo.CurrentCulture));
        }

        var teleportCount = this.Teleports.Count(t => !t.ByGate);
        if (teleportCount > 0)
        {
            LabelRow(TeleportsLabel, teleportCount.ToString(CultureInfo.CurrentCulture));
        }

        if (this.IsFateFarm)
        {
            var beatenCount = this.FateTallies.Sum(t => t.Beaten);
            if (beatenCount > 0)
            {
                LabelRow(FatesBeatenLabel, beatenCount.ToString(CultureInfo.CurrentCulture));
            }

            var failedCount = this.FateTallies.Sum(t => t.Failed);
            if (failedCount > 0)
            {
                LabelRow(FatesFailedLabel, failedCount.ToString(CultureInfo.CurrentCulture));
            }
        }
    }

    private bool DrawConductors()
    {
        var conductors = this.Participants.Where(IsConductor)
                                          .ToList();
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
            namesWidth = conductors.Sum(c => gap + ConductorNameWidth(c));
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
        foreach (var (conductor, index) in conductors.Select((c, i) => (c, i)))
        {
            if (tag != null ||
                index > 0)
            {
                ImGui.SameLine(0f, gap);
            }

            ImGui.SetCursorPosY(top);
            this.DrawConductorName(conductor, rowHeight);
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

    private void DrawConductorName(Participant conductor, float row_height)
    {
        ImGui.BeginGroup();
        var color = conductor.Player?.PlayerListNameColor ?? ImGui.GetStyle().Colors[(int)ImGuiCol.Text];
        if (conductor.Player is { } player &&
            ListIconStrip.Draw(player.ListIcons, color, row_height, ImGui.GetTextLineHeight()))
        {
            ImGui.SameLine();
        }

        var min = ImGui.GetCursorScreenPos();
        ImGui.GetWindowDrawList().AddText(min + new Vector2(0f, TextCentering.TopForCentredCapitals(row_height)), ImGui.GetColorU32(color), conductor.Name);
        ImGui.Dummy(new Vector2(ImGui.CalcTextSize(conductor.Name).X, row_height));
        ImGui.EndGroup();
        if (!ImGui.IsItemHovered())
        {
            return;
        }

        ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        if (ImGui.IsItemClicked())
        {
            this.OpenPlayer(conductor.PlayerId);
        }
    }

    private static bool IsConductor(Participant participant)
    {
        return participant.MarkerIds.Contains((uint)EncounterMarker.CoConductor) ||
               participant.MarkerIds.Contains((uint)EncounterMarker.Conductor);
    }

    private void DrawHuntRoute()
    {
        DrawCenteredTable(RouteColumns(), this.RouteMarks);
    }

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

    private static List<RowTable.RowColumn<HuntTrainMark>> RouteColumns()
    {
        return [
        RowTable.TextColumn<HuntTrainMark>(RouteDateHeading, mark => EncounterFormat.LocalTime(mark.Ended)),
        new(RouteHuntHeading, HuntTrainLabel.MarkWidth, HuntTrainLabel.MarkPill),
        RowTable.TextColumn<HuntTrainMark>(RouteLocationHeading, HuntTrainPlaces.Zone),
        RowTable.TextColumn<HuntTrainMark>(RouteCoordinatesHeading, HuntTrainPlaces.Coordinates),
    ];
    }

    private static void LabelRow(string label, string value, Vector4? color = null)
    {
        PanelText.LabelValue(label, value, color);
    }

    private void DrawYourCharacter()
    {
        if (ServiceContext.ConfigService.GetConfig().ShowYourCharacterOnEncounters &&
            this.YourCharacterName.Length > 0)
        {
            LabelRow(PanelLabels.Character, this.YourCharacterName);
        }
    }

    private static string CharacterName(ulong? content_id)
    {
        return content_id is { } id ? LocalPlayerService.CharacterDisplayName(id) : string.Empty;
    }

    private static (string Title, bool IsHighEnd) DescribeLocation(Encounter? encounter)
    {
        if (encounter == null ||
            !Sheets.Locations.TryGetValue(encounter.TerritoryTypeId, out var location))
        {
            return (PanelLabels.UnknownDuty, false);
        }

        return (DeepDungeonSets.RunName(encounter.TerritoryTypeId) ?? location.GetName(), location.LocationType == LocationType.HighEndContent);
    }

    private List<Participant> LoadParticipants(int encounter_id)
    {
        return this.WithGoats(this.WithPreviousMarkers(this.WithYouInParty(PlayerEncounterService.GetPlayerEncountersByEncounter(encounter_id)
            .Select(p => Participant.Create(p.PlayerId, p.AllJobIds, p.JobPairs, p.Deaths, PlayerEncounterService.VisitMarkers(p.MarkerIds, this.OpenedEncounter?.TerritoryTypeId ?? 0))
                with
            { Team = PvpStats.Team(p), Score = PvpStats.Score(p), Statistics = PvpStats.Statistics(p), Tier = PvpStats.Tier(p), InParty = p.InParty, BrawlerScore = BrawlerScores.Score(this.OpenedEncounter?.TerritoryTypeId ?? 0, p) })),
            this.OpenedEncounter == null ? [] : LeadMarkers.For(this.OpenedEncounter.TerritoryTypeId)));
    }

    private List<Participant> WithGoats(List<Participant> participants)
    {
        if (this.OpenedEncounter == null)
        {
            return participants;
        }

        var goatIds = GoatMarks.PlayerIdsIn(this.OpenedEncounter, participants.Select(p => p.PlayerId));
        return participants
            .Select(p => goatIds.Contains(p.PlayerId) ? p with { MarkerIds = GoatMarks.With(p.MarkerIds) } : p)
            .ToList();
    }

    private static bool IsRaidEvent(EncounterEvent encounter_event)
    {
        return encounter_event.Type == EncounterEventType.FieldOpRaid;
    }

    private List<Participant> WithPreviousMarkers(List<Participant> participants, EncounterMarker[] shown)
    {
        if (this.OpenedEncounter == null)
        {
            return participants;
        }

        var previous = LeadMarkers.PreviousMarkers(shown, this.OpenedEncounter.TerritoryTypeId, this.OpenedEncounter.Created, participants.Select(p => p.PlayerId));
        return participants
            .Select(p => previous.TryGetValue(p.PlayerId, out var markerIds) &&
                         markerIds.Count > 0
                ? p with { MarkerIds = p.MarkerIds.Concat(markerIds)
                                                  .ToList() }
                : p)
            .ToList();
    }

    private void DrawSummary(Encounter encounter)
    {
        this.DrawDetails(encounter);
    }

    private RightPiece? PartyFinderPiece(Encounter encounter)
    {
        return PartyFinderListingView.For(encounter, this.PartyFinderLeader(), this.Title, this.IsHighEnd)?.Piece();
    }

    private PartyFinderListingView? PartyFinderListingWithoutRoom()
    {
        return this.OpenedEvent == null &&
               this.OpenedEncounter is { } encounter &&
               !this.PartyFinderFitsTopRight(encounter)
            ? PartyFinderListingView.For(encounter, this.PartyFinderLeader(), this.Title, this.IsHighEnd)
            : null;
    }

    private bool PartyFinderFitsTopRight(Encounter encounter)
    {
        return this.IsRun ||
               this.ResultPiece(encounter) == null;
    }

    private RightPiece? ResultPiece(Encounter encounter)
    {
        return this.StandingsPiece(encounter) ?? TreasureTiles.Piece(encounter.TerritoryTypeId, this.Summons);
    }

    private static void DrawPartyFinderTab(PartyFinderListingView listing)
    {
        ScrollCanvas.Block(listing.DrawPage);
    }

    private Player? PartyFinderLeader()
    {
        return this.Participants.FirstOrDefault(p => p.MarkerIds.Contains((uint)EncounterMarker.PartyFinderLeader))
                                .Player;
    }

    private void DrawDetails(Encounter encounter)
    {
        Action drawLeft = this.IsRun ? () => this.DrawRunSummary(encounter) : () => this.DrawDutySummary(encounter);
        var right = this.IsRun ? this.PartyFinderPiece(encounter) : this.ResultPiece(encounter) ?? this.PartyFinderPiece(encounter);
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
        if (this.ChamberReached is { } chamber)
        {
            LabelRow(Language.TreasureChamberReached, chamber.ToString(CultureInfo.CurrentCulture));
        }

        this.DrawYourCharacter();
        this.DrawYourTeam();

        DefaultTagLabel.YourJobs(encounter.YourJobIds, encounter.YourJobPairs);
        this.DrawYourDeaths(encounter);
        var showsPull = this.Pull != null &&
                        !encounter.Cleared;
        if (!showsPull)
        {
            DrawResult(encounter);
        }

        if (encounter.Wipes is { } wipes &&
            (this.IsHighEnd ||
             wipes > 0))
        {
            LabelRow(PanelLabels.Pulls, (wipes + (encounter.Cleared ? 1 : 0)).ToString(CultureInfo.CurrentCulture));
        }

        if (showsPull)
        {
            LabelRow(LongestPullLabel, DescribePull(this.Pull!));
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
        if (this.MatchMode is not { } mode ||
            this.YourTeam is not { } team)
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

        if (!this.ShowsDeaths)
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

    private static string YourScoreText(Encounter encounter)
    {
        return PvpStats.YourScore(encounter)?.ToString() ?? $"{MissingStat} / {encounter.YourDeaths?.ToString() ?? MissingStat} / {MissingStat}";
    }

    private RightPiece? StandingsPiece(Encounter encounter)
    {
        if (this.IsLeftBeforeResults(encounter))
        {
            return LeftBeforeResultsPiece();
        }

        if (this.MatchMode is not { } mode ||
            this.Winners.Count == 0 ||
            !PvpSettings.ForTerritory(encounter.TerritoryTypeId).ShowMatchResult)
        {
            return null;
        }

        var art = WinnerArt.For(mode, this.Winners.Count);
        var titleHalf = WinnerTitleWidth(this.WinnerTitle()) / 2f;
        var placeReach = PlaceReach(this.OtherTeams().Count);
        var leftReach = Math.Max(titleHalf, Math.Max(-art.Left, placeReach.Left));
        var rightReach = Math.Max(titleHalf, Math.Max(art.Left + art.Width, placeReach.Right));
        return new RightPiece(leftReach, rightReach, StandingsCenterShare, center => this.DrawStandings(center, mode, art));
    }

    private bool IsLeftBeforeResults(Encounter encounter)
    {
        return this.MatchMode != null &&
               encounter.Ended > 0 &&
               this.WinningTeam == null &&
               PvpSettings.ForTerritory(encounter.TerritoryTypeId).ShowMatchResult;
    }

    private static RightPiece LeftBeforeResultsPiece()
    {
        float bannerWidth;
        using (Plugin.Fonts.Banner.Push())
        {
            bannerWidth = LeftBeforeResultsLines.Max(l => ImGui.CalcTextSize(l).X);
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
            this.DrawWinnerFlags(center, art);
        }
        else if (this.IsDraw &&
                 StacksDraw(mode))
        {
            this.DrawStackedDraw(center, mode, art);
        }
        else if (this.IsDraw)
        {
            this.DrawDrawBanner(center, mode, art);
        }
        else
        {
            this.DrawWinnerBanner(center, mode, this.Winners[0], art);
        }

        var rowTop = ImGui.GetCursorPosY();
        var others = this.OtherTeams();
        var offsets = PlaceOffsetsFor(others.Count);
        for (var index = 0; index < others.Count; index++)
        {
            var placeCenter = center + (offsets[index] * ImGuiHelpers.GlobalScale);
            ImGui.SetCursorPos(new Vector2(placeCenter - (PlaceWidth() / 2f), rowTop));
            DrawPlace(this.PlaceLabel(others[index]), mode, others[index], this.ShownScore(mode, others[index]));
        }
    }

    private void DrawWinnerFlags(float center, WinnerArt art)
    {
        DrawWinnerTitle(center, this.WinnerTitle());
        var top = ImGui.GetCursorPosY();
        var scale = ImGuiHelpers.GlobalScale;
        var step = PvpTeamStyle.FlagWidth(art.Height) - (FlagOverlap(this.Winners.Count) * scale);
        foreach (var index in Enumerable.Range(0, this.Winners.Count)
                                        .OrderBy(i => FlagDrop(i, this.Winners.Count))
                                        .ThenBy(i => i))
        {
            var drop = (FlagDrop(index, this.Winners.Count) * scale) - art.Lift;
            ImGui.SetCursorPos(new Vector2(center + art.Left + (index * step), top + drop));
            PvpTeamStyle.Flag(this.Winners[index], art.Height, art.LayoutHeight - drop, this.ShownScore(PvpMode.Frontline, this.Winners[index]));
        }

        if (this.IsDraw)
        {
            DrawDrawLabel(center, top + this.DrawLabelOffset(art));
        }

        ImGui.SetCursorPosY(top + art.LayoutHeight);
    }

    private float DrawLabelOffset(WinnerArt art)
    {
        return this.Winners.Count >= AllTeamsTied ? ((art.Height + (SideFlagDrop * ImGuiHelpers.GlobalScale)) * ThreeWayDrawLabelShare) - art.Lift : art.Height * DrawLabelHeightShare;
    }

    private static float FlagOverlap(int count)
    {
        return count >= AllTeamsTied ? ThreeFlagOverlap : TwoFlagOverlap;
    }

    private static float FlagDrop(int index, int count)
    {
        return count >= AllTeamsTied &&
               index != count / 2 ? SideFlagDrop : 0f;
    }

    private static void DrawDrawLabel(float center, float middle)
    {
        using (Plugin.Fonts.TieTitle.Push())
        {
            DrawCentered(DrawLabel, DrawLabelColor, center, middle - (ImGui.GetTextLineHeight() / 2f));
        }
    }

    private string WinnerTitle()
    {
        return this.IsDraw ? WinnersLabel : WinnerLabel;
    }

    private List<int> WinnersOf(Encounter encounter, int winner)
    {
        if (winner == PvpStats.NoWinner ||
            PvpStats.Placing(encounter, winner) == PvpPlacing.Draw)
        {
            return this.TeamOrder.Order()
                                 .ToList();
        }

        if (this.MatchMode is not { } mode ||
            !PvpTeamStyle.HasFlag(mode))
        {
            return [winner];
        }

        var tied = this.TeamOrder.Where(t => PvpStats.Placing(encounter, t) == PvpPlacing.First)
                                 .Order()
                                 .ToList();
        return tied.Count == 0 ? [winner] : tied;
    }

    private string PlaceLabel(int team)
    {
        return this.OpenedEncounter is { } encounter &&
               PvpStats.Placing(encounter, team) == PvpPlacing.Third ? ThirdLabel : SecondLabel;
    }

    private void DrawWinnerBanner(float center, PvpMode mode, int winner, WinnerArt art)
    {
        var top = ImGui.GetCursorPosY();
        ImGui.SetCursorPosX(center + art.Left);
        PvpTeamStyle.Banner(mode, winner, art.Width, this.ShownScore(mode, winner));
        var below = ImGui.GetCursorPosY();
        var titleHeight = TextHeight(Plugin.Fonts.BannerTitle);
        var rowTop = top + ((art.Height - titleHeight - TextHeight(Plugin.Fonts.Banner)) / 2f) + titleHeight;
        using (Plugin.Fonts.BannerTitle.Push())
        {
            DrawCentered(WinnerLabel, WinnerColor, center, rowTop - titleHeight);
        }

        using (Plugin.Fonts.Banner.Push())
        {
            DrawCentered(this.BannerResultText(mode, winner), this.IsBlue(mode, winner) ? BlueTeamColor : RedTeamColor, center, rowTop);
        }

        ImGui.SetCursorPosY(below);
    }

    private bool IsBlue(PvpMode mode, int team)
    {
        return mode == PvpMode.RivalWings ? team == PvpTeams.Falcons : team == this.YourTeam;
    }

    private static bool StacksDraw(PvpMode mode)
    {
        return mode == PvpMode.CrystallineConflict;
    }

    private void DrawStackedDraw(float center, PvpMode mode, WinnerArt art)
    {
        var top = ImGui.GetCursorPosY();
        for (var index = 0; index < this.Winners.Count; index++)
        {
            ImGui.SetCursorPos(new Vector2(center + art.Left, top + (index * art.Height)));
            PvpTeamStyle.Banner(mode, this.Winners[index], art.Width, this.ShownScore(mode, this.Winners[index]), art.Height, this.Winners[index] == this.YourTeam ? YourTeamTint : EnemyTeamTint);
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
        PvpTeamStyle.BannerSlice(mode, this.Winners[0], min, art.Width, min.X, cut);
        PvpTeamStyle.BannerSlice(mode, this.Winners[^1], min, art.Width, cut, min.X + art.Width);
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

    private string BannerResultText(PvpMode mode, int winner)
    {
        return this.ShownScore(mode, winner) is { } score ? $"{PvpTeams.Name(mode, winner)}{BannerScoreSpacing}{score}" : PvpTeams.Name(mode, winner);
    }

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

    private List<int> OtherTeams()
    {
        return this.TeamOrder.Where(t => !this.Winners.Contains(t))
                             .Take(MaxPlaces)
                             .ToList();
    }

    private static float[] PlaceOffsetsFor(int count)
    {
        return count == 1 ? SinglePlaceOffset : PlaceOffsets;
    }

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

    private static float PlaceWidth()
    {
        return (PlaceLabelWidth + PlaceCrestSize) * ImGuiHelpers.GlobalScale;
    }

    private static void DrawPlace(string label, PvpMode mode, int team, string? score_text)
    {
        var startX = ImGui.GetCursorPosX();
        var crestSize = PlaceCrestSize * ImGuiHelpers.GlobalScale;
        var top = ImGui.GetCursorPosY();
        ImGui.SetCursorPosY(top + ((crestSize - DefaultTagLabel.RowHeight) / 2f));
        DefaultTagLabel.Text(label, PlaceColor);
        ImGui.SameLine();
        ImGui.SetCursorPos(new Vector2(startX + (PlaceLabelWidth * ImGuiHelpers.GlobalScale), top));
        PvpTeamStyle.Crest(mode, team, crestSize, score_text);
    }

    private string? ShownScore(PvpMode mode, int team)
    {
        return this.OpenedEncounter is { } encounter &&
               PvpStats.TeamScore(encounter, team) is { } score ? PvpTeams.ScoreText(mode, score) : null;
    }

    private void DrawRunSummary(Encounter encounter)
    {
        var status = DeepDungeonRun.Status(encounter);
        LabelRow(StartedLabel, EncounterFormat.LocalTime(encounter.Created));
        if (this.RunLastPlayed > 0)
        {
            LabelRow(status == RunStatus.Cleared ? CompletedLabel : LastPlayedLabel, EncounterFormat.LocalTime(this.RunLastPlayed));
        }

        LabelRow(Language.Duration, this.RunDuration.ToDuration());
        if (DeepDungeonRun.FloorReached(encounter) is { } floor)
        {
            LabelRow(FloorReachedLabel, floor.ToString());
        }

        if (status is { } runStatus)
        {
            DrawRunStatus(runStatus);
        }

        this.DrawYourCharacter();

        DefaultTagLabel.YourJobs(encounter.YourJobIds, encounter.YourJobPairs);
        if (this.ShowsDeaths &&
            encounter.YourDeaths is { } yourDeaths)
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
        if (this.MatchMode is { } mode &&
            this.TeamOrder.Count > 0)
        {
            this.DrawMatchPlayers(mode);
        }
        else
        {
            this.DrawUnsortedPlayers();
        }

        this.DrawParticipantMenu();
    }

    private void DrawUnsortedPlayers()
    {
        var marksParty = this.MarksParty();
        var showsBrawlerScores = this.Participants.Any(p => p.BrawlerScore != null);
        var players = showsBrawlerScores ? HighestScoreFirst(this.Participants) : marksParty ? PartyFirst(this.Participants) : this.Participants;
        IReadOnlyList<StatColumn>? scoreColumns = showsBrawlerScores ? [new StatColumn(ScoreHeading, participant => BrawlerScores.Text(participant.BrawlerScore))] : null;
        var heading = this.IsHuntTrain ? PanelLabels.Hunters(players.Count) : null;
        ParticipantList.Draw(ParticipantListId, players, this.ShowsDeaths, this.OpenPlayer, this.OpenParticipantMenu, stat_columns: this.OpenedFarm?.PlayerColumns ?? scoreColumns, marks_party: marksParty, heading: heading);
    }

    private static List<Participant> HighestScoreFirst(IEnumerable<Participant> participants)
    {
        return participants.OrderByDescending(p => p.BrawlerScore ?? 0)
                           .ToList();
    }

    private static List<Participant> PartyFirst(IEnumerable<Participant> participants)
    {
        return participants.OrderByDescending(p => p.InParty)
                           .ToList();
    }

    private bool MarksParty()
    {
        return this.Participants.Any(p => p.InParty &&
                                          !this.IsYou(p)) &&
               this.Participants.Any(p => !p.InParty &&
                                          this.IsAlly(p));
    }

    private bool IsAlly(Participant participant)
    {
        return this.YourTeam == null ||
               participant.Team == this.YourTeam;
    }

    private bool IsYou(Participant participant)
    {
        return participant.Player?.ContentId is { } contentId &&
               contentId == this.OpenedEncounter?.YourContentId;
    }

    private List<Participant> WithYouInParty(IEnumerable<Participant> participants)
    {
        return ParticipantList.Sort(participants.Select(p => this.IsYou(p) ? p with { InParty = true } : p));
    }

    private void DrawMatchPlayers(PvpMode mode)
    {
        ScrollCanvas.Block(this.DrawSortPicker);
        ParticipantList.Draw(ParticipantListId, this.WithVisibleMedals(this.SortedMatchPlayers()), this.ShowsDeaths, this.OpenPlayer, this.OpenParticipantMenu, participant => DrawTeamCell(mode, participant), this.StatColumns, this.MarksParty());
    }

    private void DrawSortPicker()
    {
        var start = ImGui.GetCursorPos();
        var sortIndex = this.VisibleSorts.IndexOf(this.SortBy);
        ImGui.SetCursorPosX(start.X + PanelText.HeadingWidth(SortLabel) + (SortLabelGap * ImGuiHelpers.GlobalScale));
        if (Helper.Combo(SortLabel, ref sortIndex, this.VisibleSorts.Select(this.SortName), SortPickerWidth, false, false))
        {
            this.SortBy = this.VisibleSorts[sortIndex];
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

    private List<Participant> WithVisibleMedals(List<Participant> participants)
    {
        return this.OpenedEncounter is { } encounter
            ? participants.Select(p => p with { MarkerIds = MedalToggle.Visible(p.MarkerIds, encounter.TerritoryTypeId, this.MedalsHidden) })
                          .ToList()
            : participants;
    }

    private List<Participant> SortedMatchPlayers()
    {
        var keys = SortPriority.Where(s => s != this.SortBy)
                               .Prepend(this.SortBy)
                               .ToList();
        var ordered = this.Participants.OrderBy(p => this.SortKey(keys[0], p));
        foreach (var key in keys.Skip(1))
        {
            ordered = ordered.ThenBy(p => this.SortKey(key, p));
        }

        return ordered.ToList();
    }

    private int SortKey(PlayerSort sort, Participant participant)
    {
        return sort switch
        {
            PlayerSort.Kills => participant.Score is { } score ? -score.Kills : MissingScoreLast,
            PlayerSort.Deaths => participant.Score is { } score ? score.Deaths : int.MaxValue,
            PlayerSort.Assists => participant.Score is { } score ? -score.Assists : MissingScoreLast,
            _ when IsStatisticSort(sort) => StatValue(sort, participant) is { } value ? -value : MissingScoreLast,
            _ => this.TeamRank(participant),
        };
    }

    private int TeamRank(Participant participant)
    {
        return participant.Team is { } team &&
               this.TeamOrder.Contains(team) ? this.TeamOrder.IndexOf(team) : this.TeamOrder.Count;
    }

    private void OpenParticipantMenu(int player_id)
    {
        this.MenuPlayerId = player_id;
        ImGui.OpenPopup(ParticipantMenuPopupId);
    }

    private void DrawParticipantMenu()
    {
        using var popup = GlassMenu.Begin(ParticipantMenuPopupId);
        if (!popup.Success)
        {
            return;
        }

        var player = ServiceContext.PlayerCacheService.GetPlayer(this.MenuPlayerId);
        if (player == null)
        {
            ImGui.CloseCurrentPopup();
            return;
        }

        if (GlassMenu.Item(Language.OpenPlayer, FontAwesomeIcon.User))
        {
            this.Presenter.OpenPlayerFromEncounter(player);
        }

        PlayerAssignMenus.Draw(player);
        this.DrawPinItem(player.Id);
        this.DrawMarkerMenu();
    }

    private void DrawPinItem(int player_id)
    {
        if (this.OpenedEncounter == null ||
            this.OpenedEvent != null ||
            this.IsFarmOpen)
        {
            return;
        }

        if (GlassMenu.CheckItem(PinRunLabel, PinnedRuns.IsPinned(player_id, this.OpenedEncounter.Id)))
        {
            PinnedRuns.Toggle(player_id, this.OpenedEncounter.Id);
        }
    }

    private void DrawMarkerMenu()
    {
        var markers = this.AssignableMarkers();
        if (this.OpenedEncounter == null ||
            markers.Length == 0)
        {
            return;
        }

        GlassMenu.Submenu(AssignMarkerLabel, FontAwesomeIcon.Flag, MarkerMenuPopupId);
        using var menu = GlassMenu.Begin(MarkerMenuPopupId);
        if (!menu.Success)
        {
            return;
        }

        var markerIds = this.Participants.FirstOrDefault(p => p.PlayerId == this.MenuPlayerId)
                                         .MarkerIds ?? [];
        foreach (var marker in markers)
        {
            var clicked = GlassMenu.CheckItem(MarkerName(marker), markerIds.Contains((uint)marker));
            ShowMarkerDescription(marker);
            if (!clicked)
            {
                continue;
            }

            PlayerEncounterService.ToggleMarker(this.OpenedEncounter.Id, this.MenuPlayerId, marker);
            this.ReloadParticipants();
            this.Presenter.RefreshSelectedPlayer(this.MenuPlayerId);
        }
    }

    private EncounterMarker[] AssignableMarkers()
    {
        if (this.OpenedEvent != null)
        {
            return FieldOpRaids.IsBaldesionArsenal(this.OpenedEvent) ? [.. BaldesionArsenalMarkers, .. LeadMarkers.RaidMarkers] : IsRaidEvent(this.OpenedEvent) ? LeadMarkers.RaidMarkers : [];
        }

        if (this.OpenedEncounter == null ||
            this.IsFarmOpen)
        {
            return [];
        }

        var leadMarkers = LeadMarkers.For(this.OpenedEncounter.TerritoryTypeId);
        var playerMarkers = PlayerMarkers.Where(m => m != EncounterMarker.FirstToLeave ||
                                                     DutyCategories.AllowsFirstToLeave(this.OpenedEncounter.TerritoryTypeId));
        return DutyCategories.AllowsMarkers(this.OpenedEncounter.TerritoryTypeId) ? [.. playerMarkers, .. leadMarkers, this.CalloutMarker(), .. MemoryMarkers] : [.. leadMarkers, this.CalloutMarker(), .. MemoryMarkers];
    }

    private EncounterMarker CalloutMarker()
    {
        var participant = this.Participants.FirstOrDefault(p => p.PlayerId == this.MenuPlayerId);
        EncounterMarker[] given = [.. (participant.MarkerIds ?? []).Select(m => (EncounterMarker)m)
                                                                   .Where(m => m is EncounterMarker.CalloutKing or EncounterMarker.CalloutQueen)];
        if (given.Length > 0)
        {
            return given[0];
        }

        return participant.Player is { IsFemale: true } ? EncounterMarker.CalloutQueen : EncounterMarker.CalloutKing;
    }

    private static void ShowMarkerDescription(EncounterMarker marker)
    {
        if (ImGui.IsItemHovered() &&
            ServiceContext.TagService.GetDefaultTag(TagType.Marker, (uint)marker)?.Description is { Length: > 0 } description)
        {
            ImGui.SetTooltip(description);
        }
    }

    private static string MarkerName(EncounterMarker marker)
    {
        return ServiceContext.TagService.GetDefaultTag(TagType.Marker, (uint)marker)?.Name ?? marker.ToString();
    }

    private void LoadPartyStyle()
    {
        var first = this.Participants.Select(p => p.Player)
                                     .FirstOrDefault(p => p != null);
        if (first == null)
        {
            return;
        }

        this.PartyColorId = PlayerConfigService.GetNameColor(first);
        this.PartySlots = PlayerConfigService.GetListIcons(first);
    }

    private void DrawPlayerSettingsTab()
    {
        if (this.Participants.Count == 0)
        {
            return;
        }

        using var section = SettingsSection.Begin(PartyHeaderText);
        this.DrawPartyColorRow();
        this.DrawPartyIconRow();
        this.DrawPartyAssignments();
    }

    private void DrawPartyAssignments()
    {
        Helper.CheckCombo(GroupsLabel, GroupOptions(), this.PartyGroupIds, GroupsHelp);
        Helper.CheckCombo(TagsLabel, TagOptions(), this.PartyTagIds, TagsHelp);

        using (ImRaii.Disabled(this.PartyGroupIds.Count == 0 &&
                               this.PartyTagIds.Count == 0))
        {
            if (GlassControls.Button(SaveGroupsAndTagsLabel))
            {
                this.SavePartyAssignments();
            }
        }
    }

    private static List<Helper.CheckOption> GroupOptions()
    {
        return ServiceContext.CategoryService.GetCategories(false)
            .Select(g => new Helper.CheckOption(g.Id, g.Name))
            .ToList();
    }

    private static List<Helper.CheckOption> TagOptions()
    {
        return PlayerAssignMenus.CustomTags()
            .Select(t => new Helper.CheckOption(t.Id, t.Name, new TagIconChoice(t.IconType, t.IconId)))
            .ToList();
    }

    private void SavePartyAssignments()
    {
        PlayerBatch.Assign(this.PartyPlayerIds, this.PartyGroupIds.ToList(), this.PartyTagIds.ToList(), GroupSource.Manual);

        this.ClearPartyAssignments();
    }

    private void ClearPartyAssignments()
    {
        this.PartyGroupIds.Clear();
        this.PartyTagIds.Clear();
    }

    private void DrawPartyColorRow()
    {
        using var row = Helper.BeginSettingRow(ColorLabel, "###PartyColorRow");

        var color = Sheets.GetUiColorAsVector4(this.PartyColorId);
        if (Helper.SimpleUiColorPicker(PartyColorKey, ref color, false))
        {
            this.ApplyPartyColor(Sheets.FindClosestUiColor(color).Id);
        }
    }

    private void DrawPartyIconRow()
    {
        using var row = Helper.BeginSettingRow(IconLabel, "###PartyIconRow");

        Helper.Combo("###PartyIconSlot", ref this.PartySlotIndex, ListIconStrip.SlotNames, PartySlotComboWidth, false, false);
        ImGui.SameLine();
        if (TagIconPicker.DrawButton("##PartyIconButton", this.PartyCustomIcon()))
        {
            this.PartyIconPicker.Open();
        }

        if (this.PartyIconPicker.Draw() is { } choice)
        {
            this.ApplyPartyIcon(new ListIconSlot(ListIconSource.Custom, choice));
        }
    }

    private TagIconChoice PartyCustomIcon()
    {
        if (this.PartySlotIndex >= this.PartySlots.Length)
        {
            return default;
        }

        var slot = this.PartySlots[this.PartySlotIndex];
        return slot.Source == ListIconSource.Custom ? slot.CustomIcon : default;
    }

    private void ApplyPartyColor(uint color_id)
    {
        this.PartyColorId = color_id;
        PlayerBatch.SetNameColor(this.PartyPlayerIds, color_id);
        this.ReloadParticipants();
    }

    private void ApplyPartyIcon(ListIconSlot slot)
    {
        var slotIndex = this.PartySlotIndex;
        if (slotIndex < this.PartySlots.Length)
        {
            this.PartySlots[slotIndex] = slot;
        }

        PlayerBatch.SetListIcon(this.PartyPlayerIds, slotIndex, slot);
        this.ReloadParticipants();
    }

    private void OpenPlayer(int player_id)
    {
        var player = ServiceContext.PlayerCacheService.GetPlayer(player_id);
        if (player != null)
        {
            this.Presenter.OpenPlayerFromEncounter(player);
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

        public static WinnerArt For(PvpMode mode, int flag_count)
        {
            var scale = ImGuiHelpers.GlobalScale;
            if (!PvpTeamStyle.HasFlag(mode))
            {
                var bannerHeight = TeamBannerHeight * scale;
                if (flag_count > 1 &&
                    StacksDraw(mode))
                {
                    var stackHeight = bannerHeight + (PlaceCrestSize * scale);
                    var stripHeight = stackHeight / flag_count;
                    var fullWidth = PvpTeamStyle.BannerWidth(bannerHeight);
                    return new WinnerArt(-fullWidth / 2f, fullWidth, stripHeight, stackHeight);
                }

                var bannerWidth = PvpTeamStyle.BannerWidth(bannerHeight);
                return new WinnerArt(-bannerWidth / 2f, bannerWidth, bannerHeight, bannerHeight);
            }

            var height = WinnerBannerHeight * scale;
            var width = PvpTeamStyle.FlagWidth(height);
            if (flag_count > 1)
            {
                var groupWidth = (width * flag_count) - (FlagOverlap(flag_count) * scale * (flag_count - 1));
                if (flag_count >= AllTeamsTied)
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
