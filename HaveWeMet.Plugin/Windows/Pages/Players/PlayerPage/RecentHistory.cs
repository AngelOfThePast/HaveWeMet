using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using static HaveWeMet.RowTable;

namespace HaveWeMet;

public static class RecentHistory
{
    #region Fields

    private const int MaxRows = 5;

    #endregion

    #region Drawing

    public static void Draw(PlayerView player, Action<PlayerEncounterView> open)
    {
        var visitsWithRaids = player.FieldOpRaids.Select(r => r.EncounterId)
                                                 .ToHashSet();
        var meetings = Meetings.Of(player.Encounters.Where(e => e.LocationType != LocationType.Overworld && !visitsWithRaids.Contains(e.EncounterId)))
                               .Concat(player.FieldOpRaids)
                               .OrderByDescending(e => e.CreatedAt)
                               .Take(MaxRows)
                               .ToList();

        if (meetings.Count == 0)
        {
            return;
        }

        PanelText.SectionBreak();
        PanelText.Heading(Language.RecentHistory);
        var layout = LayOut(MeetingColumns(), meetings);
        DrawHeadings(layout);
        foreach (var meeting in meetings)
        {
            using var rowColor = ImRaii.PushColor(ImGuiCol.Text, ClearedMark.Color(meeting.TerritoryTypeId), IsShownCleared(meeting));
            var left = ImGui.GetCursorPosX();
            if (DefaultTagLabel.ClickableRow($"###RecentHistory_{meeting.RaidGameId}_{meeting.Id}"))
            {
                open(meeting);
            }

            DrawCells(layout, meeting, left);
        }
    }

    private static List<RowColumn<PlayerEncounterView>> MeetingColumns()
    {
        return
        [
            TextColumn<PlayerEncounterView>(Language.Date, m => EncounterFormat.LocalTime(m.CreatedAt)),
            TextColumn<PlayerEncounterView>(Language.TimeAgo, m => m.CreatedAt.ToTimeAgo()),
            new(Language.Duty, DutyWidth, DrawDuty, HoldsPills: true),
            new(Language.Class, m => DefaultTagLabel.JobsWidth(m.AllJobIds), m => DefaultTagLabel.Jobs(m.AllJobIds), HoldsPills: true),
            new(Language.MyClass, m => DefaultTagLabel.JobsWidth(m.YourJobIds), DrawYourClass, HoldsPills: true),
        ];
    }

    private static void DrawDuty(PlayerEncounterView meeting)
    {
        if (meeting.Raid != null)
        {
            DefaultTagLabel.Event(meeting.Raid, meeting.LocationName);
        }
        else if (meeting.GroupedRuns != null)
        {
            RunGroupLabel.PillWithCount(meeting.GroupedRuns, meeting.LocationName, meeting.GroupedRunCount);
        }
        else if (PvpModes.Of(meeting.TerritoryTypeId) != null)
        {
            DefaultTagLabel.Map(meeting.TerritoryTypeId, meeting.LocationName, meeting.IsRanked);
        }
        else
        {
            DefaultTagLabel.Duty(meeting.TerritoryTypeId, meeting.LocationName);
        }
    }

    private static void DrawYourClass(PlayerEncounterView meeting)
    {
        if (meeting.YourJobIds.Count == 0)
        {
            DefaultTagLabel.Text(string.Empty);
        }
        else
        {
            DefaultTagLabel.Jobs(meeting.YourJobIds);
        }
    }

    #endregion

    #region Layout

    private static float DutyWidth(PlayerEncounterView meeting)
    {
        if (meeting.Raid != null)
        {
            return DefaultTagLabel.EventWidth(meeting.Raid, meeting.LocationName);
        }

        if (meeting.GroupedRuns != null)
        {
            return RunGroupLabel.WidthWithCount(meeting.GroupedRuns, meeting.LocationName, meeting.GroupedRunCount);
        }

        return PvpModes.Of(meeting.TerritoryTypeId) != null
            ? DefaultTagLabel.MapWidth(meeting.TerritoryTypeId, meeting.LocationName, meeting.IsRanked)
            : DefaultTagLabel.DutyWidth(meeting.TerritoryTypeId, meeting.LocationName);
    }

    #endregion

    #region Loading

    private static bool IsShownCleared(PlayerEncounterView meeting)
    {
        return meeting.Cleared &&
               (meeting.Raid != null ? DutySettings.ForRaid(meeting.Raid.GameId).ShowClears : DutySettings.ShowsClears(meeting.TerritoryTypeId));
    }

    #endregion
}
