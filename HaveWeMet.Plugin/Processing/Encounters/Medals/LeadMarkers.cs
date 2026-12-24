using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public static class LeadMarkers
{
    #region Properties

    private static HashSet<DutyCategory> RaidTypes { get; } = [DutyCategory.FieldOperationRaid, DutyCategory.NormalRaid, DutyCategory.FierceRaid, DutyCategory.SavageRaid, DutyCategory.AllianceRaid, DutyCategory.ChaoticAllianceRaid, DutyCategory.UltimateRaid];

    public static EncounterMarker[] RaidMarkers { get; } = [EncounterMarker.RaidLead];

    private static EncounterMarker[] PvpMarkers { get; } = [EncounterMarker.ShotCaller, EncounterMarker.TerribleShotCaller];

    private static Dictionary<EncounterMarker, EncounterMarker> Previous { get; } = new()
    {
        [EncounterMarker.RaidLead] = EncounterMarker.PreviousRaidLead,
        [EncounterMarker.ShotCaller] = EncounterMarker.PreviousShotCaller,
        [EncounterMarker.TerribleShotCaller] = EncounterMarker.PreviousTerribleShotCaller,
    };

    #endregion

    #region Answers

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

        var earlier = RepositoryContext.PlayerEncounterRepository.GetMarkersBefore(player_ids.ToList(), territory_id, before);
        return earlier.GroupBy(r => r.PlayerId, r => r.MarkerIds)
                      .ToDictionary(g => g.Key, g => PreviousOf(shown, g.SelectMany(m => m).ToHashSet()));
    }

    private static List<uint> PreviousOf(EncounterMarker[] shown, HashSet<uint> earlier_marker_ids)
    {
        return shown.Where(m => earlier_marker_ids.Contains((uint)m))
                    .Select(m => (uint)Previous[m])
                    .ToList();
    }

    private static bool IsRaid(uint territory_id, DutyCategory category) => RaidTypes.Contains(category) || DutySettings.IsHighEnd(territory_id);

    #endregion
}
