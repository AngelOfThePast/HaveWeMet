using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using HaveWeMet.Data;
using HaveWeMet.Domain;
using HaveWeMet.Windows.Components;
using HaveWeMet.Windows.Helpers;
using HaveWeMet.Windows.ViewModels;
using static HaveWeMet.Windows.Components.RowTable;

namespace HaveWeMet.Windows.Main.Components;

public static class RecentHistory
{
    private const int MaxRows = 5;
    private const string Heading = "Recent History";
    private const string DutyHeading = "Duty";
    private const string YourClassHeading = "My Class";

    public static void Draw(PlayerView player, Action<PlayerEncounterView> open)
    {
        var meetings = LatestMeetings(player);
        if (meetings.Count == 0)
            return;

        PanelText.SectionBreak();
        PanelText.Heading(Heading);
        var layout = LayOut(MeetingColumns(), meetings);
        DrawHeadings(layout);
        foreach (var meeting in meetings)
        {
            var left = ImGui.GetCursorPosX();
            if (DefaultTagLabel.Row($"###RecentHistory_{meeting.RaidGameId}_{meeting.Id}"))
                open(meeting);

            DrawCells(layout, meeting, left);
        }
    }

    private static List<PlayerEncounterView> LatestMeetings(PlayerView player)
    {
        var visitsWithRaids = player.FieldOpRaids.Select(raid => raid.EncounterId).ToHashSet();
        return player.Encounters
            .Where(encounter => encounter.LocationType != LocationType.Overworld && !visitsWithRaids.Contains(encounter.EncounterId))
            .GroupBy(encounter => FarmParties.Find(encounter.EncounterId)?.Id ?? -encounter.EncounterId)
            .Select(AsOneMeeting)
            .Concat(player.FieldOpRaids)
            .OrderByDescending(encounter => encounter.CreatedAt)
            .Take(MaxRows)
            .ToList();
    }

    private static PlayerEncounterView AsOneMeeting(IEnumerable<PlayerEncounterView> runs)
    {
        var newestFirst = runs.OrderByDescending(run => run.CreatedAt).ToList();
        var latest = newestFirst[0];
        if (newestFirst.Count == 1)
            return latest;

        return new PlayerEncounterView
        {
            Id = latest.Id,
            EncounterId = latest.EncounterId,
            TerritoryTypeId = latest.TerritoryTypeId,
            LocationName = latest.LocationName,
            LocationType = latest.LocationType,
            CreatedAt = latest.CreatedAt,
            JobIds = newestFirst.SelectMany(run => run.AllJobIds).Distinct().ToList(),
            YourJobIds = newestFirst.SelectMany(run => run.YourJobIds).Distinct().ToList(),
            Farm = FarmParties.Find(latest.EncounterId),
            FarmRunCount = newestFirst.Count,
        };
    }

    private static List<RowColumn<PlayerEncounterView>> MeetingColumns() =>
    [
        TextColumn<PlayerEncounterView>(PanelLabels.Date, meeting => EncounterFormat.LocalTime(meeting.CreatedAt)),
        TextColumn<PlayerEncounterView>(PanelLabels.TimeAgo, meeting => meeting.CreatedAt.ToTimeSpan()),
        new(DutyHeading, DutyWidth, DrawDuty, HoldsPills: true),
        new(PanelLabels.Class, meeting => DefaultTagLabel.JobsWidth(meeting.AllJobIds), meeting => DefaultTagLabel.Jobs(meeting.AllJobIds), HoldsPills: true),
        new(YourClassHeading, meeting => DefaultTagLabel.JobsWidth(meeting.YourJobIds), DrawYourClass, HoldsPills: true),
    ];

    private static void DrawYourClass(PlayerEncounterView meeting)
    {
        if (meeting.YourJobIds.Count == 0)
            DefaultTagLabel.Text(string.Empty);
        else
            DefaultTagLabel.Jobs(meeting.YourJobIds);
    }

    private static float DutyWidth(PlayerEncounterView meeting)
    {
        if (meeting.Raid is { } raid)
            return DefaultTagLabel.EventWidth(raid, meeting.LocationName);

        if (meeting.Farm is { } farm)
            return FarmPartyLabel.WidthWithCount(farm, meeting.LocationName, meeting.FarmRunCount);

        return PvpModes.Of(meeting.TerritoryTypeId) != null
            ? DefaultTagLabel.MapWidth(meeting.TerritoryTypeId, meeting.LocationName, meeting.IsRanked)
            : DefaultTagLabel.DutyWidth(meeting.TerritoryTypeId, meeting.LocationName);
    }

    private static void DrawDuty(PlayerEncounterView meeting)
    {
        if (meeting.Raid is { } raid)
            DefaultTagLabel.Event(raid, meeting.LocationName);
        else if (meeting.Farm is { } farm)
            FarmPartyLabel.PillWithCount(farm, meeting.LocationName, meeting.FarmRunCount);
        else if (PvpModes.Of(meeting.TerritoryTypeId) != null)
            DefaultTagLabel.Map(meeting.TerritoryTypeId, meeting.LocationName, meeting.IsRanked);
        else
            DefaultTagLabel.Duty(meeting.TerritoryTypeId, meeting.LocationName);
    }
}
