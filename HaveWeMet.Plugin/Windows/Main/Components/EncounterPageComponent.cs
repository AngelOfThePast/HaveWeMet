using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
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
    private readonly record struct Participant(int PlayerId, Player? Player, string Name, uint JobId, int RoleOrder, int? Deaths);

    private const float ClassOffset = 220f;
    private const float DeathsOffset = 300f;
    private const float ParticipantNameOffset = 2f;
    private const string PartyHeaderText = "Update party's display";
    private const string EncounterTabLabel = "Encounter";
    private const string PlayerSettingsTabLabel = "Player Settings";
    private const string ColorLabel = "Color";
    private const string IconLabel = "Icon";
    private const string PartyColorKey = "EncounterPartyColor";
    private const int PartySlotComboWidth = 80;

    private static readonly string[] PartySlotNames = Enumerable.Range(1, PlayerConfig.ListIconSlotCount).Select(slot => $"Slot {slot}").ToArray();

    private readonly IMainPresenter Presenter;
    private readonly PillTabs Tabs = new("EncounterPageTabs");
    private readonly TagIconPicker PartyIconPicker = new("##PartyIconPicker");
    private Encounter? OpenedEncounter;
    private string Title = string.Empty;
    private string YourCharacterName = string.Empty;
    private bool IsHighEnd;
    private List<Participant> Participants = [];
    private uint PartyColorId;
    private ListIconSlot[] PartySlots = [];
    private int PartySlotIndex;

    public EncounterPageComponent(IMainPresenter presenter)
    {
        Presenter = presenter;
    }

    public void Open(int encounterId)
    {
        OpenedEncounter = PlayerEncounterService.GetEncounter(encounterId);
        (Title, IsHighEnd) = DescribeLocation(OpenedEncounter);
        YourCharacterName = CharacterName(OpenedEncounter?.YourContentId);
        Participants = LoadParticipants(encounterId);
        LoadPartyStyle();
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
        DefaultTagLabel.DutyHeading(encounter.TerritoryTypeId, Title);
        PanelText.SectionBreak();
        var encounterTab = new PillTab(EncounterTabLabel, () => DrawEncounterTab(encounter));
        if (Participants.Count == 0)
            Tabs.Draw([encounterTab], showSingleTab: true);
        else
            Tabs.Draw([encounterTab, new PillTab(PlayerSettingsTabLabel, DrawPlayerSettingsTab)]);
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
        contentId is { } id ? LocalPlayerService.GetLocalPlayer(id)?.Name ?? string.Empty : string.Empty;

    private static (string Title, bool IsHighEnd) DescribeLocation(Encounter? encounter)
    {
        if (encounter == null || !Sheets.Locations.TryGetValue(encounter.TerritoryTypeId, out var location))
            return (PanelLabels.UnknownDuty, false);

        return (location.GetName(), location.LocationType == LocationType.HighEndContent);
    }

    private static List<Participant> LoadParticipants(int encounterId) =>
        PlayerEncounterService.GetPlayerEncountersByEncounter(encounterId)
            .Select(ToParticipant)
            .OrderBy(participant => participant.RoleOrder)
            .ThenBy(participant => participant.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

    private static Participant ToParticipant(PlayerEncounter playerEncounter)
    {
        var player = ServiceContext.PlayerCacheService.GetPlayer(playerEncounter.PlayerId);
        return new Participant(
            playerEncounter.PlayerId,
            player,
            player?.Name ?? $"Player {playerEncounter.PlayerId}",
            playerEncounter.JobId,
            RoleOrder(playerEncounter.JobId),
            playerEncounter.Deaths);
    }

    private static int RoleOrder(uint jobId)
    {
        var role = JobRoleData.RoleOf(jobId);
        return role == null ? int.MaxValue : Array.IndexOf(JobRoleData.DisplayOrder, role.Value);
    }

    private void DrawSummary(Encounter encounter)
    {
        PanelText.LabelValue(PanelLabels.Date, EncounterFormat.LocalTime(encounter.Created));
        PanelText.LabelValue(PanelLabels.TimeAgo, encounter.Created.ToTimeSpan());
        PanelText.LabelValue(Language.Duration, EncounterFormat.Duration(encounter.Created, encounter.Ended));
        if (ServiceContext.ConfigService.GetConfig().ShowYourCharacterOnEncounters && YourCharacterName.Length > 0)
            PanelText.LabelValue(PanelLabels.Character, YourCharacterName);

        DrawYourJobs(encounter.YourJobIds);
        if (encounter.YourDeaths is { } yourDeaths)
            PanelText.LabelValue(PanelLabels.YourDeaths, yourDeaths.ToString());

        if (IsHighEnd)
            DrawResult(encounter);

        if (encounter.Wipes is { } wipes && (IsHighEnd || wipes > 0))
            PanelText.LabelValue(PanelLabels.Wipes, wipes.ToString());
    }

    private static void DrawResult(Encounter encounter)
    {
        var result = encounter.Cleared ? PanelLabels.Cleared : PanelLabels.NotCleared;
        PanelText.LabelValue(PanelLabels.Result, result, encounter.Cleared);
    }

    private bool ShowsDeaths => Participants.Any(participant => participant.Deaths != null);

    private void DrawParticipants()
    {
        PanelText.Heading(PanelLabels.Players(Participants.Count));
        ImGuiHelpers.ScaledRelativeSameLine(ClassOffset);
        PanelText.Heading(PanelLabels.Class);
        if (ShowsDeaths)
        {
            ImGuiHelpers.ScaledRelativeSameLine(DeathsOffset);
            PanelText.Heading(PanelLabels.Deaths);
        }

        for (var index = 0; index < Participants.Count; index++)
            DrawParticipant(index, Participants[index]);
    }

    private static void DrawYourJobs(List<uint> jobIds)
    {
        if (jobIds.Count == 0)
            return;

        PanelText.LabelCenteredOn(PanelLabels.YourJobs(jobIds.Count), DefaultTagLabel.RowHeight);
        for (var index = 0; index < jobIds.Count; index++)
        {
            if (index > 0)
                ImGui.SameLine();

            DefaultTagLabel.Job(jobIds[index]);
        }
    }

    private void DrawParticipant(int index, Participant participant)
    {
        if (ImGui.Selectable($"###EncounterPagePlayer_{index}", false, ImGuiSelectableFlags.None, new Vector2(0, DefaultTagLabel.RowHeight)))
            OpenPlayer(participant.PlayerId);

        ImGuiHelpers.ScaledRelativeSameLine(ClassOffset);
        DefaultTagLabel.Job(participant.JobId);
        if (ShowsDeaths)
        {
            ImGuiHelpers.ScaledRelativeSameLine(DeathsOffset);
            DefaultTagLabel.Text(participant.Deaths?.ToString() ?? string.Empty);
        }

        DrawParticipantName(participant);
    }

    private static void DrawParticipantName(Participant participant)
    {
        if (participant.Player == null)
            PlayerNameText.DrawUnknownInPillRow(participant.Name, ParticipantNameOffset);
        else
            PlayerNameText.DrawInPillRow(participant.Player, ParticipantNameOffset);
    }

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

        if (OpenedEncounter != null)
            Participants = LoadParticipants(OpenedEncounter.Id);
    }

    private void OpenPlayer(int playerId)
    {
        var player = ServiceContext.PlayerCacheService.GetPlayer(playerId);
        if (player != null)
            Presenter.OpenPlayerFromEncounter(player);
    }
}
