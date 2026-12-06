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
using HaveWeMet.Resource;
using HaveWeMet.Windows.Components;
using HaveWeMet.Windows.Helpers;
using HaveWeMet.Windows.Main.Presenters;

namespace HaveWeMet.Windows.Main.Components;

public class EncounterPageComponent
{
    private readonly record struct Participant(int PlayerId, Player? Player, string Name, uint JobId, int RoleOrder);

    private const float ClassOffset = 220f;
    private const float ParticipantNameOffset = 2f;
    private const float PartyLabelOffset = 90f;
    private const string PartyHeaderText = "Update party's display";
    private const string EncounterTabLabel = "Encounter";
    private const string PlayerSettingsTabLabel = "Player Settings";
    private const string ColorLabel = "Color";
    private const string IconLabel = "Icon";
    private const string PartyColorKey = "EncounterPartyColor";
    private const string PartyIconButton = "Change";

    private readonly IMainPresenter Presenter;
    private readonly PillTabs Tabs = new("EncounterPageTabs");
    private Encounter? OpenedEncounter;
    private string Title = string.Empty;
    private bool IsHighEnd;
    private List<Participant> Participants = [];
    private uint PartyColorId;
    private char PartyIcon;
    private char[] IconCodes = [];
    private string[] IconNames = [];

    public EncounterPageComponent(IMainPresenter presenter)
    {
        Presenter = presenter;
    }

    public void Open(int encounterId)
    {
        OpenedEncounter = PlayerEncounterService.GetEncounter(encounterId);
        (Title, IsHighEnd) = DescribeLocation(OpenedEncounter);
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
        Tabs.Draw(
        [
            new PillTab(EncounterTabLabel, () => DrawEncounterTab(encounter)),
            new PillTab(PlayerSettingsTabLabel, DrawPlayerSettingsTab),
        ]);
    }

    private void DrawEncounterTab(Encounter encounter)
    {
        DrawSummary(encounter);
        PanelText.SectionBreak();
        DrawParticipants();
    }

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
            RoleOrder(playerEncounter.JobId));
    }

    private static int RoleOrder(uint jobId)
    {
        var role = JobRoleData.RoleOf(jobId);
        return role == null ? int.MaxValue : Array.IndexOf(JobRoleData.DisplayOrder, role.Value);
    }

    private void DrawSummary(Encounter encounter)
    {
        PanelText.LabelValue(PanelLabels.Date, EncounterFormat.LocalTime(encounter.Created));
        PanelText.LabelValue(PanelLabels.TimeAgo, EncounterFormat.HoursAgo(encounter.Created));
        PanelText.LabelValue(Language.Duration, EncounterFormat.Duration(encounter.Created, encounter.Ended));

        if (!IsHighEnd)
            return;

        var result = encounter.Cleared ? PanelLabels.Cleared : PanelLabels.NotCleared;
        PanelText.LabelValue(PanelLabels.Result, result, encounter.Cleared);
        // TODO: wipe tracking is not implemented yet; always shows 0.
        PanelText.LabelValue(PanelLabels.Wipes, "0");
    }

    private void DrawParticipants()
    {
        PanelText.Heading(PanelLabels.Players(Participants.Count));
        ImGuiHelpers.ScaledRelativeSameLine(ClassOffset);
        PanelText.Heading(PanelLabels.Class);

        for (var index = 0; index < Participants.Count; index++)
            DrawParticipant(index, Participants[index]);
    }

    private void DrawParticipant(int index, Participant participant)
    {
        if (ImGui.Selectable($"###EncounterPagePlayer_{index}", false, ImGuiSelectableFlags.None, new Vector2(0, DefaultTagLabel.RowHeight)))
            OpenPlayer(participant.PlayerId);

        ImGuiHelpers.ScaledRelativeSameLine(ClassOffset);
        DefaultTagLabel.Job(participant.JobId);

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
        (IconCodes, IconNames) = PlayerConfigComponent.GetEnabledIcons();
        var first = Participants.Select(participant => participant.Player).FirstOrDefault(player => player != null);
        if (first == null)
            return;

        PartyColorId = PlayerConfigService.GetNameColor(first);
        PartyIcon = PlayerConfigService.GetIcon(first);
    }

    private void DrawPlayerSettingsTab()
    {
        if (Participants.Count == 0)
            return;

        PanelText.Heading(PartyHeaderText);
        PanelText.SectionBreak();
        DrawPartyColorRow();
        DrawPartyIconRow();
    }

    private void DrawPartyColorRow()
    {
        ImGui.AlignTextToFramePadding();
        PanelText.Heading(ColorLabel);
        ImGuiHelpers.ScaledRelativeSameLine(PartyLabelOffset);

        var color = Sheets.GetUiColorAsVector4(PartyColorId);
        if (Helper.SimpleUiColorPicker(PartyColorKey, PartyColorId, ref color, false))
            ApplyPartyColor(Sheets.FindClosestUiColor(color).Id);
    }

    private void DrawPartyIconRow()
    {
        ImGui.AlignTextToFramePadding();
        PanelText.Heading(IconLabel);
        ImGuiHelpers.ScaledRelativeSameLine(PartyLabelOffset);

        var icon = PartyIcon;
        if (Helper.IconPicker(PartyIconButton, ref icon, IconCodes, IconNames, false))
            ApplyPartyIcon(icon);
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

    private void ApplyPartyIcon(char icon)
    {
        PartyIcon = icon;
        ApplyToParty(config =>
        {
            config.PlayerListIcon.InheritOverride = InheritOverride.Override;
            config.PlayerListIcon.Value = icon;
        });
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
