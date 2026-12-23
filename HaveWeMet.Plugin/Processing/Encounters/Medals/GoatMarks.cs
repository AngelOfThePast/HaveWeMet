using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public static class GoatMarks
{
    #region Fields

    public const uint MarkerId = (uint)EncounterMarker.Goat;

    #endregion

    #region Get

    public static HashSet<int> PlayerIdsIn(Encounter encounter, IEnumerable<int> player_ids)
    {
        var group = GroupOf(encounter.TerritoryTypeId, encounter.IsHuntTrain, encounter.IsFateFarm);
        var goatRuns = RepositoryContext.PlayerEncounterRepository.GetRuns(player_ids.ToList()).Where(r => r.MarkerIds.Contains(MarkerId));
        return goatRuns.Where(r => GroupOf(r.TerritoryId, r.IsHuntTrain, r.IsFateFarm) == group)
                       .Select(r => r.PlayerId)
                       .ToHashSet();
    }

    public static DutyGroup GroupOf(uint territory_id, bool is_hunt_train, bool is_fate_farm)
    {
        if (is_fate_farm || is_hunt_train)
        {
            return new DutyGroup(null, 0, is_hunt_train && !is_fate_farm, is_fate_farm);
        }

        var pvpMode = PvpModes.Of(territory_id);
        return new DutyGroup(pvpMode, pvpMode == null ? DeepDungeonSets.DutyTerritory(territory_id) : 0, false, false);
    }

    public static List<uint> With(IReadOnlyList<uint> marker_ids)
    {
        return marker_ids.Append(MarkerId)
                         .Distinct()
                         .ToList();
    }

    #endregion

    #region Update

    public static void Toggle(Encounter encounter, int player_id)
    {
        var group = GroupOf(encounter.TerritoryTypeId, encounter.IsHuntTrain, encounter.IsFateFarm);
        var runs = RepositoryContext.PlayerEncounterRepository.GetRuns([player_id]).Where(r => GroupOf(r.TerritoryId, r.IsHuntTrain, r.IsFateFarm) == group)
                                                                                   .ToList();
        var isGoat = runs.Any(r => r.MarkerIds.Contains(MarkerId));
        var newMarkersById = runs.Where(r => r.MarkerIds.Contains(MarkerId) == isGoat)
                                 .ToDictionary(r => r.Id, r => isGoat ? Without(r.MarkerIds) : With(r.MarkerIds));
        RepositoryContext.PlayerEncounterRepository.SetMarkers(newMarkersById);
    }

    private static List<uint> Without(IReadOnlyList<uint> marker_ids)
    {
        return marker_ids.Where(m => m != MarkerId)
                         .ToList();
    }

    #endregion

    #region Nested Classes

    public readonly record struct DutyGroup(PvpMode? Mode, uint TerritoryId, bool IsHuntTrain, bool IsFateFarm);

    #endregion
}
