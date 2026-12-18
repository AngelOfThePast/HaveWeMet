using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public static class GoatMarks
{
    #region Fields

    public const uint MarkerId = (uint)EncounterMarker.Goat;

    #endregion

    #region Methods

    public static DutyGroup GroupOf(uint territoryId, bool isHuntTrain, bool isFateFarm)
    {
        if (isFateFarm)
        {
            return new DutyGroup(null, 0, false, true);
        }

        if (isHuntTrain)
        {
            return new DutyGroup(null, 0, true);
        }

        return PvpModes.Of(territoryId) is { } mode
            ? new DutyGroup(mode, 0, false)
            : new DutyGroup(null, DeepDungeonSets.DutyTerritory(territoryId), false);
    }

    public static HashSet<int> PlayerIdsIn(Encounter encounter, IEnumerable<int> playerIds)
    {
        var group = GroupOf(encounter.TerritoryTypeId, encounter.IsHuntTrain, encounter.IsFateFarm);
        return RepositoryContext.PlayerEncounterRepository.GetRuns(playerIds.ToList())
            .Where(run => run.MarkerIds.Contains(MarkerId) && GroupOf(run.TerritoryId, run.IsHuntTrain, run.IsFateFarm) == group)
            .Select(run => run.PlayerId)
            .ToHashSet();
    }

    public static List<uint> With(IReadOnlyList<uint> markerIds) => markerIds.Append(MarkerId).Distinct().ToList();

    public static void Toggle(Encounter encounter, int playerId)
    {
        var group = GroupOf(encounter.TerritoryTypeId, encounter.IsHuntTrain, encounter.IsFateFarm);
        var runs = RepositoryContext.PlayerEncounterRepository.GetRuns([playerId])
            .Where(run => GroupOf(run.TerritoryId, run.IsHuntTrain, run.IsFateFarm) == group)
            .ToList();
        var isGoat = runs.Any(run => run.MarkerIds.Contains(MarkerId));
        var newMarkersById = runs
            .Where(run => run.MarkerIds.Contains(MarkerId) == isGoat)
            .ToDictionary(run => run.Id, run => isGoat ? run.MarkerIds.Where(markerId => markerId != MarkerId).ToList() : With(run.MarkerIds));
        RepositoryContext.PlayerEncounterRepository.SetMarkers(newMarkersById);
    }

    #endregion

    #region Nested Classes

    public readonly record struct DutyGroup(PvpMode? Mode, uint TerritoryId, bool IsHuntTrain, bool IsFateFarm = false);

    #endregion
}
