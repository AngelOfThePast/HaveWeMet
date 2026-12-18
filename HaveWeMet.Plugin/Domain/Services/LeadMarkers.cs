using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Data;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public static class LeadMarkers
{
    #region Fields

    public static readonly EncounterMarker[] RaidMarkers = [EncounterMarker.RaidLead];
    private static readonly EncounterMarker[] PvpMarkers = [EncounterMarker.ShotCaller, EncounterMarker.TerribleShotCaller];
    private static readonly Dictionary<EncounterMarker, EncounterMarker> Previous = new()
    {
        [EncounterMarker.RaidLead] = EncounterMarker.PreviousRaidLead,
        [EncounterMarker.ShotCaller] = EncounterMarker.PreviousShotCaller,
        [EncounterMarker.TerribleShotCaller] = EncounterMarker.PreviousTerribleShotCaller,
    };

    #endregion

    #region Methods

    public static EncounterMarker[] For(uint territoryId)
    {
        var category = DutyCategories.Of(territoryId);
        if (category == DutyCategory.PvP)
        {
            return PvpMarkers;
        }

        return IsRaid(territoryId, category) ? RaidMarkers : [];
    }

    public static IEnumerable<EncounterMarker> ExclusiveWith(EncounterMarker marker) =>
        PvpMarkers.Contains(marker) ? PvpMarkers.Where(other => other != marker) : [];

    public static Dictionary<int, List<uint>> PreviousMarkers(EncounterMarker[] shown, uint territoryId, long before, IEnumerable<int> playerIds)
    {
        if (shown.Length == 0)
        {
            return [];
        }

        return RepositoryContext.PlayerEncounterRepository.GetMarkersBefore(playerIds.ToList(), territoryId, before)
            .GroupBy(row => row.PlayerId)
            .ToDictionary(group => group.Key, group => shown
                .Where(marker => group.Any(row => row.MarkerIds.Contains((uint)marker)))
                .Select(marker => (uint)Previous[marker])
                .ToList());
    }

    private static bool IsRaid(uint territoryId, DutyCategory category) =>
        category is DutyCategory.FieldOperationRaid or DutyCategory.NormalRaid or DutyCategory.SavageRaid or DutyCategory.AllianceRaid or DutyCategory.ChaoticAllianceRaid or DutyCategory.UltimateRaid ||
        (Sheets.Locations.TryGetValue(territoryId, out var location) && location.LocationType == LocationType.HighEndContent);

    #endregion
}
