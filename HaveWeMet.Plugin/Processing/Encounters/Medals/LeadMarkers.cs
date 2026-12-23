using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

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

    public static EncounterMarker[] For(uint territory_id)
    {
        var category = DutyCategories.Of(territory_id);
        if (category == DutyCategory.PvP)
        {
            return PvpMarkers;
        }

        return IsRaid(territory_id, category) ? RaidMarkers : [];
    }

    public static IEnumerable<EncounterMarker> ExclusiveWith(EncounterMarker marker)
    {
        return PvpMarkers.Contains(marker) ? PvpMarkers.Where(o => o != marker) : [];
    }

    public static Dictionary<int, List<uint>> PreviousMarkers(EncounterMarker[] shown, uint territory_id, long before, IEnumerable<int> player_ids)
    {
        if (shown.Length == 0)
        {
            return [];
        }

        return RepositoryContext.PlayerEncounterRepository.GetMarkersBefore(player_ids.ToList(), territory_id, before)
            .GroupBy(r => r.PlayerId)
            .ToDictionary(g => g.Key, g => shown
                .Where(m => g.Any(r => r.MarkerIds.Contains((uint)m)))
                .Select(m => (uint)Previous[m])
                .ToList());
    }

    private static bool IsRaid(uint territory_id, DutyCategory category)
    {
        return category is DutyCategory.FieldOperationRaid or DutyCategory.NormalRaid or DutyCategory.SavageRaid or DutyCategory.AllianceRaid or DutyCategory.ChaoticAllianceRaid or DutyCategory.UltimateRaid ||
               (Sheets.TerritoryLookup.TryGetValue(territory_id, out var foundTerritory) &&
                foundTerritory.LocationType == LocationType.HighEndContent);
    }

    #endregion
}
