using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Interface;
using Newtonsoft.Json;

namespace HaveWeMet;

public class PluginConfig : IPluginConfig
{
    #region Properties

    public int FilterCategoryIndex { get; set; }

    public int FilterTagIndex { get; set; }

    public int FilterCategoryId { get; set; }

    public int FilterTagId { get; set; }

    public DutyCategory FilterDutyCategory { get; set; }

    public uint FilterDutyTerritoryId { get; set; }

    public SocialListType FilterSocialListType { get; set; }

    public uint FilterMarkerId { get; set; }

    public bool StarterTagsSeeded { get; set; }

    public OverworldFilter OverworldFilter { get; set; }

    public bool PreserveMainWindowState { get; set; }

    public int PluginVersion { get; set; }

    public int LastVersionBackup { get; set; }

    public float MainWindowHeight { get; set; } = 400f;

    public float MainWindowWidth { get; set; } = 700f;

    public float LeftPanelWidth { get; set; } = 250f;

    public DateYearDisplay DateYearDisplay { get; set; } = DateYearDisplay.ShownIfNotCurrentYear;

    public DateOrder DateOrder { get; set; } = DateOrder.MonthDayYear;

    public TimeDisplay TimeDisplay { get; set; } = TimeDisplay.TwelveHour;

    public bool ShowEncounterFilter { get; set; } = true;

    public bool ShowEncounterCountInFilter { get; set; }

    public bool ShowEncounterSearchBox { get; set; } = true;

    public bool ShowYourCharacterOnEncounters { get; set; }

    public bool ShowTimesMetOnHover { get; set; } = true;

    public SearchType EncounterSearchType { get; set; } = SearchType.Contains;

    public EncounterTimeDisplay EncounterTimeDisplay { get; set; } = EncounterTimeDisplay.DateAndTime;

    public SessionView SessionView { get; set; } = SessionView.TimelineNewestFirst;

    public int OverworldProximity { get; set; } = 1;

    public OverworldEncounters OverworldEncounters { get; set; } = OverworldEncounters.KnownPlayers;

    public ActivityEncounters HuntEncounters { get; set; } = ActivityEncounters.KnownPlayers;

    public List<int> HuntDefaultGroupIds { get; set; } = [];

    public ActivityEncounters FateEncounters { get; set; } = ActivityEncounters.KnownPlayers;

    public List<int> FateDefaultGroupIds { get; set; } = [];

    public OverworldAreas OverworldAreas { get; set; } = OverworldAreas.All;

    public bool SaveEmptyZones { get; set; }

    public EncounterSortOrder EncounterSortOrder { get; set; } = EncounterSortOrder.NewestFirst;

    public List<DutyCategory> ExcludedDutyCategories { get; set; } = [];

    public DutyCategory EncounterDutyCategoryFilter { get; set; }

    public PanelType PanelType { get; set; } = PanelType.None;

    public List<MarkRule> MarkRules { get; set; } = [MarkRule.Known()];

    [JsonIgnore] public PlayerConfig PlayerConfig { get; set; } = new(PlayerConfigType.Default);

    public PlayerListFilter PlayerListFilter { get; set; } = PlayerListFilter.AllPlayers;

    public MainListMode MainListMode { get; set; } = MainListMode.Players;

    public string GlassFamily { get; set; } = "liquid";

    public bool GlassLight { get; set; }

    public EncounterFilter EncounterFilter { get; set; } = EncounterFilter.AllEncounters;

    public SearchType SearchType { get; set; } = SearchType.Contains;

    public ConfigMenuOption SelectedConfigOption { get; set; } = ConfigMenuOption.Window;

    [JsonIgnore] public string SearchInput { get; set; } = string.Empty;

    public bool ShowOpenInHaveWeMet { get; set; } = true;

    public bool ShowPartyFinderButton { get; set; } = true;

    public bool ShowNameplateMarks { get; set; }

    public bool ShowPlayerFilter { get; set; } = true;

    public bool ShowPlayerCountInFilter { get; set; }

    public bool ShowSearchBox { get; set; } = true;

    public bool ShowCategorySeparator { get; set; }

    public long MaintenanceLastRunOn { get; set; } = Clock.Now;

    public int PlayerListPageSize { get; set; } = 200;

    public int EncounterListPageSize { get; set; } = 100;

    public PlayerSortOrder PlayerSortOrder { get; set; }

    public bool MatchIconsToSeenLists { get; set; } = true;

    public bool FilterByTimesSeen { get; set; }

    public bool FilterTimesSeenByContent { get; set; }

    public Dictionary<DutyCategory, int> ContentSeenMinimums { get; set; } = [];

    public int HideSeenFewerThan { get; set; } = 1;

    public List<FontAwesomeIcon> Icons { get; set; } =
    [
        FontAwesomeIcon.Check,
        FontAwesomeIcon.User,
        FontAwesomeIcon.GrinBeam,
        FontAwesomeIcon.GrinAlt,
        FontAwesomeIcon.Meh,
        FontAwesomeIcon.Frown,
        FontAwesomeIcon.Angry,
        FontAwesomeIcon.Flushed,
        FontAwesomeIcon.Surprise,
        FontAwesomeIcon.Tired,
    ];

    public LocationTrackingConfig Overworld { get; set; } = new()
    {
        AddPlayers = true,
        AddEncounters = true,
    };

    public HuntTracking TrackHunts { get; set; } = HuntTracking.Both;

    public bool ShowFatesInEncounters { get; set; }

    public bool TrackPassersby { get; set; }

    public bool SaveEmotes { get; set; } = true;

    public bool GroupInteractions { get; set; } = true;

    public bool SaveAllInteractions { get; set; }

    public bool ShowNewestEmotesFirst { get; set; }

    public bool ShowOldestInteractionsFirstInLists { get; set; }

    public LocationTrackingConfig Content { get; set; } = new()
    {
        AddPlayers = true,
        AddEncounters = true,
        ShowClears = true,
        ShowDeaths = true,
    };

    public Dictionary<DutyCategory, DutySettingsLayer> DutyTypeSettings { get; set; } = [];

    public Dictionary<uint, DutySettingsLayer> DutySettings { get; set; } = [];

    public Dictionary<uint, DutySettingsLayer> FieldOpRaidSettings { get; set; } = [];

    public DutySettingsLayer DutyClearDefaults { get; set; } = new();

    public FieldOpTrackingConfig FieldOps { get; set; } = new();

    public PvpTrackingConfig Pvp { get; set; } = new();

    public PlayerDeletionOptions PlayerDataActionOptions { get; set; } = new();

    public PlayerSettingsDeletionOptions PlayerSettingsDataActionOptions { get; set; } = new();

    public EncounterDeletionOptions EncounterDataActionOptions { get; set; } = new();

    public bool RunBackupBeforeDataActions { get; set; } = true;

    public int Id { get; set; }

    public long Created { get; set; }

    public long Updated { get; set; }

    public bool IsPluginEnabled { get; set; }

    public bool IsWindowSizeLocked { get; set; }

    public bool IsWindowPositionLocked { get; set; }

    public bool OnlyShowWindowWhenLoggedIn { get; set; }

    #endregion

    #region Update

    public void RestoreAllDutySettings()
    {
        this.RestoreDefaultDutySettings();
        this.DutyTypeSettings = [];
        this.DutySettings = [];
        this.FieldOpRaidSettings = [];
    }

    public void RestoreDefaultDutySettings()
    {
        var defaults = new PluginConfig();
        this.Content = defaults.Content;
        this.DutyClearDefaults = defaults.DutyClearDefaults;
    }

    #endregion

    #region Delete

    public void ClearGroupIds(int group_id)
    {
        this.Overworld.DefaultCategoryIds.Remove(group_id);
        this.Content.DefaultCategoryIds.Remove(group_id);
        this.HuntDefaultGroupIds.Remove(group_id);
        this.FateDefaultGroupIds.Remove(group_id);
        this.FieldOps.DefaultGroupIds.Remove(group_id);
        this.Pvp.DefaultGroupIds.Remove(group_id);
        foreach (var layer in this.Pvp.ModeSettings.Values)
        {
            layer.DefaultGroupIds?.Remove(group_id);
        }

        foreach (var layer in this.AllDutyLayers())
        {
            layer.DefaultCategoryIds?.Remove(group_id);
            layer.ClearedCategoryIds?.Remove(group_id);
        }
    }

    public void ClearTagIds(int tag_id)
    {
        foreach (var layer in this.AllDutyLayers())
        {
            layer.ClearedTagIds?.Remove(tag_id);
        }
    }

    private IEnumerable<DutySettingsLayer> AllDutyLayers()
    {
        return this.DutyTypeSettings.Values.Concat(this.DutySettings.Values)
                                           .Concat(this.FieldOpRaidSettings.Values)
                                           .Prepend(this.DutyClearDefaults);
    }

    #endregion
}
