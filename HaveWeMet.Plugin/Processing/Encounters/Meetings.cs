using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public static class Meetings
{
    #region Get

    public static IEnumerable<PlayerEncounterView> Of(IEnumerable<PlayerEncounterView> encounters)
    {
        return encounters.GroupBy(e => e.MeetingId)
                         .Select(AsOneMeeting);
    }

    private static PlayerEncounterView AsOneMeeting(IEnumerable<PlayerEncounterView> runs)
    {
        var newestFirst = runs.OrderByDescending(r => r.CreatedAt)
                              .ToList();
        var latest = newestFirst[0];
        var runGroup = newestFirst.Count == 1 ? null : RunGroups.Find(latest.EncounterId);
        if (runGroup == null)
        {
            return latest;
        }

        return new PlayerEncounterView
        {
            Id = latest.Id,
            EncounterId = latest.EncounterId,
            MeetingId = latest.MeetingId,
            TerritoryTypeId = latest.TerritoryTypeId,
            Location = latest.Location,
            LocationName = latest.LocationName,
            LocationType = latest.LocationType,
            Time = latest.Time,
            Level = latest.Level,
            CreatedAt = latest.CreatedAt,
            Duration = DurationOf(runGroup, newestFirst),
            Cleared = newestFirst.Any(r => r.Cleared),
            MarkerIds = newestFirst.SelectMany(r => r.MarkerIds)
                                   .Distinct()
                                   .ToList(),
            JobIds = newestFirst.SelectMany(r => r.AllJobIds)
                                .Distinct()
                                .ToList(),
            YourJobIds = newestFirst.SelectMany(r => r.YourJobIds)
                                    .Distinct()
                                    .ToList(),
            GroupedRuns = runGroup,
            GroupedRunCount = newestFirst.Count,
        };
    }

    private static string DurationOf(RunGroup run_group, List<PlayerEncounterView> runs)
    {
        var joinedIds = runs.Select(r => r.EncounterId)
                            .ToHashSet();
        return run_group.Runs.Where(r => joinedIds.Contains(r.EncounterId))
                             .Sum(r => r.Ended - r.Created)
                             .ToDuration();
    }

    #endregion
}
