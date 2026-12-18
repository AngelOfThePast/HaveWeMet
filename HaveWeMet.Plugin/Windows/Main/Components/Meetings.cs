using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Domain;
using HaveWeMet.Windows.Helpers;
using HaveWeMet.Windows.ViewModels;

namespace HaveWeMet.Windows.Main.Components;

public static class Meetings
{
    #region Methods

    public static IEnumerable<PlayerEncounterView> Of(IEnumerable<PlayerEncounterView> encounters) =>
        encounters.GroupBy(encounter => encounter.MeetingId).Select(AsOneMeeting);

    private static PlayerEncounterView AsOneMeeting(IEnumerable<PlayerEncounterView> runs)
    {
        var newestFirst = runs.OrderByDescending(run => run.CreatedAt).ToList();
        var latest = newestFirst[0];
        if (newestFirst.Count == 1 || FarmParties.Find(latest.EncounterId) is not { } farm)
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
            Duration = DurationOf(farm, newestFirst),
            Cleared = newestFirst.Any(run => run.Cleared),
            MarkerIds = newestFirst.SelectMany(run => run.MarkerIds).Distinct().ToList(),
            JobIds = newestFirst.SelectMany(run => run.AllJobIds).Distinct().ToList(),
            YourJobIds = newestFirst.SelectMany(run => run.YourJobIds).Distinct().ToList(),
            Farm = farm,
            FarmRunCount = newestFirst.Count,
        };
    }

    private static string DurationOf(FarmParty farm, List<PlayerEncounterView> runs)
    {
        var joinedIds = runs.Select(run => run.EncounterId).ToHashSet();
        return farm.Runs.Where(run => joinedIds.Contains(run.EncounterId)).Sum(run => run.Ended - run.Created).ToDuration();
    }

    #endregion
}
