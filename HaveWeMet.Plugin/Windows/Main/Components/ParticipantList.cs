using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using HaveWeMet.Domain;
using HaveWeMet.Models;
using HaveWeMet.Windows.Components;

namespace HaveWeMet.Windows.Main.Components;

public readonly record struct Participant(int PlayerId, Player? Player, string Name, IReadOnlyList<uint> JobIds, IReadOnlyList<JobPair> JobPairs, int? Deaths, IReadOnlyList<uint> MarkerIds)
{
    public static Participant Create(int playerId, IReadOnlyList<uint> jobIds, IReadOnlyList<JobPair> jobPairs, int? deaths, IReadOnlyList<uint> markerIds)
    {
        var player = ServiceContext.PlayerCacheService.GetPlayer(playerId);
        return new Participant(playerId, player, player?.Name ?? $"Player {playerId}", jobIds, jobPairs, deaths, markerIds);
    }

    public int ClassWidthUnits => Math.Min(DefaultTagLabel.ClassPillCount(JobIds, JobPairs), DefaultTagLabel.ClassPillsPerRow) + Math.Min(JobPairs.Count, DefaultTagLabel.ClassPillsPerRow);

    public float RowHeight => DefaultTagLabel.RowsHeight(DefaultTagLabel.ClassRowCount(JobIds, JobPairs));

    public float CenterShift => (RowHeight - DefaultTagLabel.RowHeight) / 2f;

    public int RoleOrder =>
        JobRoleData.RoleOf(JobIds[0]) is { } role ? Array.IndexOf(JobRoleData.DisplayOrder, role) : int.MaxValue;
}

public static class ParticipantList
{
    private const float DeathsOffset = 220f;
    private const float ClassAfterDeathsOffset = 300f;
    private const float MarkersAfterClassGap = 80f;
    private const float NameOffset = 2f;
    private const string MarkersHeading = "Markers";

    public static List<Participant> Sort(IEnumerable<Participant> participants) =>
        participants
            .OrderBy(participant => participant.RoleOrder)
            .ThenBy(participant => participant.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

    public static void Draw(string idPrefix, IReadOnlyList<Participant> participants, bool allowDeaths, Action<int> openPlayer, Action<int> openMenu)
    {
        var showsDeaths = allowDeaths && participants.Any(participant => participant.Deaths != null);
        var showsMarkers = participants.Any(participant => DefaultTagLabel.HasVisibleMarkers(participant.MarkerIds));
        var classOffset = showsDeaths ? ClassAfterDeathsOffset : DeathsOffset;
        var markersOffset = classOffset + MarkersAfterClassGap * participants.Select(participant => participant.ClassWidthUnits).DefaultIfEmpty(1).Max();

        PanelText.Heading(PanelLabels.Players(participants.Count));
        if (showsDeaths)
        {
            ImGuiHelpers.ScaledRelativeSameLine(DeathsOffset);
            PanelText.Heading(PanelLabels.Deaths);
        }

        ImGuiHelpers.ScaledRelativeSameLine(classOffset);
        PanelText.Heading(PanelLabels.Class);
        if (showsMarkers)
        {
            ImGuiHelpers.ScaledRelativeSameLine(markersOffset);
            PanelText.Heading(MarkersHeading);
        }

        for (var index = 0; index < participants.Count; index++)
        {
            var participant = participants[index];
            if (ImGui.Selectable($"###{idPrefix}_{index}", false, ImGuiSelectableFlags.None, new Vector2(0, participant.RowHeight)))
                openPlayer(participant.PlayerId);

            if (ImGui.IsItemClicked(ImGuiMouseButton.Right))
                openMenu(participant.PlayerId);

            DrawName(participant);
            if (showsDeaths)
            {
                ImGuiHelpers.ScaledRelativeSameLine(DeathsOffset);
                ImGui.SetCursorPosY(ImGui.GetCursorPosY() + participant.CenterShift);
                DefaultTagLabel.Text(participant.Deaths?.ToString() ?? string.Empty);
            }

            if (DefaultTagLabel.HasVisibleMarkers(participant.MarkerIds))
            {
                ImGuiHelpers.ScaledRelativeSameLine(markersOffset);
                ImGui.SetCursorPosY(ImGui.GetCursorPosY() + participant.CenterShift);
                DefaultTagLabel.Markers(participant.MarkerIds);
            }

            ImGuiHelpers.ScaledRelativeSameLine(classOffset);
            DefaultTagLabel.Classes(participant.JobIds, participant.JobPairs);
        }
    }

    private static void DrawName(Participant participant)
    {
        if (participant.Player == null)
            PlayerNameText.DrawUnknownInPillRow(participant.Name, NameOffset, participant.CenterShift);
        else
            PlayerNameText.DrawInPillRow(participant.Player, NameOffset, participant.CenterShift);
    }
}
