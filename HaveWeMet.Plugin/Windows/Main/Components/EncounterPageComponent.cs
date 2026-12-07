using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Glasswork;
using HaveWeMet.Data;
using HaveWeMet.Domain;
using HaveWeMet.Models;
using HaveWeMet.Models.Structs;
using HaveWeMet.Resource;
using HaveWeMet.Windows.Components;
using HaveWeMet.Windows.Helpers;
using HaveWeMet.Windows.Main.Presenters;

namespace HaveWeMet.Windows.Main.Components;

public class EncounterPageComponent
{
    private const string PartyHeaderText = "Update party's display";
    private const string EncounterTabLabel = "Encounter";
    private const string PlayerSettingsTabLabel = "Player Settings";
    private const string EventsTabLabel = "Events";
    private const string ReturnToPrefix = "Return to ";
    private const int EncounterTabIndex = 0;
    private const int EventsTabIndex = 1;
    private const string ColorLabel = "Color";
    private const string IconLabel = "Icon";
    private const string PartyColorKey = "EncounterPartyColor";
    private const int PartySlotComboWidth = 80;
    private const string ParticipantMenuPopupId = "###EncounterPagePlayerMenu";
    private const string AssignMarkerLabel = "Assign Marker";
    private const string MarkerMenuPopupId = "###AssignMarkerMenu";
    private const string GroupsLabel = "Groups";
    private const string TagsLabel = "Tags";
    private const string SaveGroupsAndTagsLabel = "Save";
    private const string GroupsHelp = "Groups to add everyone in this party to when you press Save.";
    private const string TagsHelp = "Tags to give everyone in this party when you press Save.";

    private static readonly string[] PartySlotNames = Enumerable.Range(1, PlayerConfig.ListIconSlotCount).Select(slot => $"Slot {slot}").ToArray();

    private readonly IMainPresenter Presenter;
    private readonly PillTabs Tabs = new("EncounterPageTabs");
    private readonly EncounterEventsComponent Events;
    private readonly TagIconPicker PartyIconPicker = new("##PartyIconPicker");
    private Encounter? OpenedEncounter;
    private EncounterEvent? OpenedEvent;
    private string OpenedEventName = string.Empty;
    private string Title = string.Empty;
    private string YourCharacterName = string.Empty;
    private bool IsHighEnd;
    private bool IsFieldOpVisit;
    private List<Participant> Participants = [];
    private uint PartyColorId;
    private ListIconSlot[] PartySlots = [];
    private int PartySlotIndex;
    private int MenuPlayerId;
    private readonly HashSet<int> PartyGroupIds = [];
    private readonly HashSet<int> PartyTagIds = [];

    public EncounterPageComponent(IMainPresenter presenter)
    {
        Presenter = presenter;
        Events = new EncounterEventsComponent(OpenEvent);
    }

    public void Open(int encounterId)
    {
        OpenedEvent = null;
        OpenedEncounter = PlayerEncounterService.GetEncounter(encounterId);
        (Title, IsHighEnd) = DescribeLocation(OpenedEncounter);
        YourCharacterName = CharacterName(OpenedEncounter?.YourContentId);
        Participants = LoadParticipants(encounterId);
        IsFieldOpVisit = OpenedEncounter != null && DutyCategories.IsFieldOpVisit(OpenedEncounter.TerritoryTypeId);
        Events.Load(encounterId);
        LoadPartyStyle();
        ClearPartyAssignments();
    }

    public void Draw()
    {
        using var child = ImRaii.Child("###EncounterPage", new Vector2(-1, 0), false);
        if (!child.Success)
            return;

        var hasFooter = Presenter.CanReturnToPlayer;
        var footerHeight = hasFooter ? Helper.FooterHeight * ImGuiHelpers.GlobalScale : 0f;
        using (var content = ImRaii.Child("###EncounterPageContent", new Vector2(-1, -footerHeight), false))
        {
            if (content.Success)
                DrawContent();
        }

        if (hasFooter && Helper.FooterButtonLeft(PanelLabels.BackToPlayer, PanelLabels.BackToPlayerTooltip))
            Presenter.ReturnToPlayer();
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
            DrawEventContent(encounter, openedEvent);
            return;
        }

        DefaultTagLabel.DutyHeading(encounter.TerritoryTypeId, Title);
        PanelText.SectionBreak();
        Tabs.Draw(BuildTabs(() => DrawEncounterTab(encounter), IsFieldOpVisit), showSingleTab: true);
    }

    private void DrawEventContent(Encounter encounter, EncounterEvent openedEvent)
    {
        DrawReturnToVisit(encounter);
        DefaultTagLabel.EventHeading(openedEvent, OpenedEventName);
        PanelText.SectionBreak();
        Tabs.Draw(BuildTabs(() => DrawEventTab(openedEvent), false), showSingleTab: true);
    }

    private List<PillTab> BuildTabs(Action drawEncounterTab, bool showsEvents)
    {
        var tabs = new List<PillTab> { new(EncounterTabLabel, drawEncounterTab) };
        if (showsEvents)
            tabs.Add(new PillTab(EventsTabLabel, Events.Draw));

        if (Participants.Count > 0)
            tabs.Add(new PillTab(PlayerSettingsTabLabel, DrawPlayerSettingsTab));

        return tabs;
    }

    private void DrawReturnToVisit(Encounter encounter)
    {
        if (DefaultTagLabel.ClickableDuty("###ReturnToVisit", encounter.TerritoryTypeId, Title, ReturnToPrefix))
            ReturnToVisit();
    }

    public void OpenEvent(EncounterEvent encounterEvent)
    {
        OpenedEvent = encounterEvent;
        OpenedEventName = FieldOpEvents.Name(encounterEvent);
        Participants = LoadEventParticipants(encounterEvent.Id);
        Tabs.Select(EncounterTabIndex);
        LoadPartyStyle();
        ClearPartyAssignments();
    }

    private void ReturnToVisit()
    {
        if (OpenedEncounter == null)
            return;

        OpenedEvent = null;
        Participants = LoadParticipants(OpenedEncounter.Id);
        Tabs.Select(EventsTabIndex);
        LoadPartyStyle();
        ClearPartyAssignments();
    }

    private void DrawEventTab(EncounterEvent openedEvent)
    {
        PanelText.LabelValue(PanelLabels.Date, EncounterFormat.LocalTime(openedEvent.Started));
        PanelText.LabelValue(PanelLabels.TimeAgo, openedEvent.Started.ToTimeSpan());
        if (openedEvent.Ended > 0)
            PanelText.LabelValue(Language.Duration, EncounterFormat.Duration(openedEvent.Started, openedEvent.Ended));

        DefaultTagLabel.YourJobs(openedEvent.YourJobIds);
        if (ShowsDeaths && openedEvent.YourDeaths is { } yourDeaths)
            PanelText.LabelValue(PanelLabels.YourDeaths, yourDeaths.ToString());

        if (Participants.Count == 0)
            return;

        PanelText.SectionBreak();
        DrawParticipants();
    }

    private static List<Participant> LoadEventParticipants(int eventId) =>
        ParticipantList.Sort(FieldOpEvents.Players(eventId)
            .Select(eventPlayer => Participant.Create(eventPlayer.PlayerId, eventPlayer.AllJobIds, eventPlayer.Deaths, [])));

    private void ReloadParticipants()
    {
        if (OpenedEvent != null)
            Participants = LoadEventParticipants(OpenedEvent.Id);
        else if (OpenedEncounter != null)
            Participants = LoadParticipants(OpenedEncounter.Id);
    }

    private void DrawEncounterTab(Encounter encounter)
    {
        DrawSummary(encounter);
        if (Participants.Count == 0)
            return;

        PanelText.SectionBreak();
        DrawParticipants();
    }

    private static string CharacterName(ulong? contentId) =>
        contentId is { } id ? LocalPlayerService.CharacterDisplayName(id) : string.Empty;

    private static (string Title, bool IsHighEnd) DescribeLocation(Encounter? encounter)
    {
        if (encounter == null || !Sheets.Locations.TryGetValue(encounter.TerritoryTypeId, out var location))
            return (PanelLabels.UnknownDuty, false);

        return (location.GetName(), location.LocationType == LocationType.HighEndContent);
    }

    private static List<Participant> LoadParticipants(int encounterId) =>
        ParticipantList.Sort(PlayerEncounterService.GetPlayerEncountersByEncounter(encounterId)
            .Select(playerEncounter => Participant.Create(playerEncounter.PlayerId, playerEncounter.AllJobIds, playerEncounter.Deaths, playerEncounter.MarkerIds)));

    private void DrawSummary(Encounter encounter)
    {
        PanelText.LabelValue(PanelLabels.Date, EncounterFormat.LocalTime(encounter.Created));
        PanelText.LabelValue(PanelLabels.TimeAgo, encounter.Created.ToTimeSpan());
        PanelText.LabelValue(Language.Duration, EncounterFormat.Duration(encounter.Created, encounter.Ended));
        if (ServiceContext.ConfigService.GetConfig().ShowYourCharacterOnEncounters && YourCharacterName.Length > 0)
            PanelText.LabelValue(PanelLabels.Character, YourCharacterName);

        DefaultTagLabel.YourJobs(encounter.YourJobIds);
        if (ShowsDeaths && encounter.YourDeaths is { } yourDeaths)
            PanelText.LabelValue(PanelLabels.YourDeaths, yourDeaths.ToString());

        DrawResult(encounter);

        if (encounter.Wipes is { } wipes && (IsHighEnd || wipes > 0))
            PanelText.LabelValue(PanelLabels.Wipes, wipes.ToString());
    }

    private static void DrawResult(Encounter encounter)
    {
        if (!DutySettings.ShowsClears(encounter.TerritoryTypeId))
            return;

        var result = encounter.Cleared ? PanelLabels.Cleared : PanelLabels.NotCleared;
        PanelText.LabelValue(PanelLabels.Result, result, encounter.Cleared);
    }

    private bool ShowsDeaths => OpenedEvent is { Type: EncounterEventType.FieldOpRaid } raid
        ? DutySettings.ForRaid(raid.GameId).ShowDeaths
        : OpenedEncounter is { } encounter && DutySettings.ShowsDeaths(encounter.TerritoryTypeId);

    private void DrawParticipants()
    {
        ParticipantList.Draw("EncounterPagePlayer", Participants, ShowsDeaths, OpenPlayer, OpenParticipantMenu);
        DrawParticipantMenu();
    }

    private void OpenParticipantMenu(int playerId)
    {
        MenuPlayerId = playerId;
        ImGui.OpenPopup(ParticipantMenuPopupId);
    }

    private void DrawParticipantMenu()
    {
        using var popup = GlassMenu.Begin(ParticipantMenuPopupId);
        if (!popup.Success)
            return;

        var player = ServiceContext.PlayerCacheService.GetPlayer(MenuPlayerId);
        if (player == null)
        {
            ImGui.CloseCurrentPopup();
            return;
        }

        if (GlassMenu.Item(Language.OpenPlayer, FontAwesomeIcon.User))
            Presenter.OpenPlayerFromEncounter(player);

        PlayerAssignMenus.Draw(player);
        DrawMarkerMenu();
    }

    private void DrawMarkerMenu()
    {
        if (OpenedEncounter == null || !DutyCategories.AllowsMarkers(OpenedEncounter.TerritoryTypeId))
            return;

        GlassMenu.Submenu(AssignMarkerLabel, FontAwesomeIcon.Flag, MarkerMenuPopupId);
        using var menu = GlassMenu.Begin(MarkerMenuPopupId);
        if (!menu.Success)
            return;

        var markerIds = Participants.FirstOrDefault(participant => participant.PlayerId == MenuPlayerId).MarkerIds ?? [];
        foreach (var marker in Enum.GetValues<EncounterMarker>())
        {
            if (!GlassMenu.CheckItem(MarkerName(marker), markerIds.Contains((uint)marker)))
                continue;

            PlayerEncounterService.ToggleMarker(OpenedEncounter.Id, MenuPlayerId, marker);
            Participants = LoadParticipants(OpenedEncounter.Id);
        }
    }

    private static string MarkerName(EncounterMarker marker) =>
        ServiceContext.TagService.GetDefaultTag(TagType.Marker, (uint)marker)?.Name ?? marker.ToString();

    private void LoadPartyStyle()
    {
        var first = Participants.Select(participant => participant.Player).FirstOrDefault(player => player != null);
        if (first == null)
            return;

        PartyColorId = PlayerConfigService.GetNameColor(first);
        PartySlots = PlayerConfigService.GetListIcons(first);
    }

    private void DrawPlayerSettingsTab()
    {
        if (Participants.Count == 0)
            return;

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
                SavePartyAssignments();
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
        foreach (var participant in Participants)
        {
            if (PartyGroupIds.Count > 0)
                PlayerCategoryService.AssignCategoriesToPlayer(participant.PlayerId, PartyGroupIds.ToList(), GroupSource.Manual);

            foreach (var tagId in PartyTagIds)
                PlayerTagService.AssignTag(participant.PlayerId, tagId);
        }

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
        if (Helper.SimpleUiColorPicker(PartyColorKey, PartyColorId, ref color, false))
            ApplyPartyColor(Sheets.FindClosestUiColor(color).Id);
    }

    private void DrawPartyIconRow()
    {
        using var row = Helper.BeginSettingRow(IconLabel, "###PartyIconRow");

        Helper.Combo("###PartyIconSlot", ref PartySlotIndex, PartySlotNames, PartySlotComboWidth, false, false);
        ImGui.SameLine();
        if (TagIconPicker.DrawButton("##PartyIconButton", PartyCustomIcon()))
            PartyIconPicker.Open();

        if (PartyIconPicker.Draw() is { } choice)
            ApplyPartyIcon(new ListIconSlot(ListIconSource.Custom, choice));
    }

    private TagIconChoice PartyCustomIcon()
    {
        if (PartySlotIndex >= PartySlots.Length)
            return default;

        var slot = PartySlots[PartySlotIndex];
        return slot.Source == ListIconSource.Custom ? slot.CustomIcon : default;
    }

    private void ApplyPartyColor(uint colorId)
    {
        PartyColorId = colorId;
        ApplyToParty(config =>
        {
            config.PlayerListNameColor.InheritOverride = InheritOverride.Override;
            config.PlayerListNameColor.Value = colorId;
        });
    }

    private void ApplyPartyIcon(ListIconSlot slot)
    {
        var slotIndex = PartySlotIndex;
        if (slotIndex < PartySlots.Length)
            PartySlots[slotIndex] = slot;

        ApplyToParty(config => config.ListIcons[slotIndex] = new ConfigValue<ListIconSlot>(InheritOverride.Override, slot));
    }

    private void ApplyToParty(Action<PlayerConfig> change)
    {
        foreach (var participant in Participants)
        {
            var player = ServiceContext.PlayerDataService.GetPlayer(participant.PlayerId);
            if (player == null)
                continue;

            var config = player.PlayerConfig;
            change(config);
            PlayerConfigService.UpdateConfig(participant.PlayerId, config);
        }

        ReloadParticipants();
    }

    private void OpenPlayer(int playerId)
    {
        var player = ServiceContext.PlayerCacheService.GetPlayer(playerId);
        if (player != null)
            Presenter.OpenPlayerFromEncounter(player);
    }
}
