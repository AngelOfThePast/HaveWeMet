using System.Linq;

namespace HaveWeMet;

public enum RunStatus
{
    Ongoing = 1,
    Cleared = 2,
    FloorWipe = 3,
    Abandoned = 4,
}

public static class DeepDungeonRun
{
    #region Methods

    public static bool IsDeepDungeonRun(this Encounter encounter)
    {
        return DeepDungeonSets.IsSet(encounter.TerritoryTypeId);
    }

    public static int? FloorReached(Encounter encounter)
    {
        return encounter.IsDeepDungeonRun() ? encounter.MiscInt1 : null;
    }

    public static RunStatus? Status(Encounter encounter)
    {
        return encounter.IsDeepDungeonRun() ? (RunStatus?)encounter.MiscInt2 : null;
    }

    public static void SetFloorReached(Encounter encounter, int floor)
    {
        encounter.MiscInt1 = floor;
    }

    public static void SetStatus(Encounter encounter, RunStatus status)
    {
        encounter.MiscInt2 = (int)status;
    }

    public static EncounterMarker StatusMarker(RunStatus status)
    {
        return status switch
        {
            RunStatus.Cleared => EncounterMarker.RunCleared,
            RunStatus.FloorWipe => EncounterMarker.FloorWipe,
            RunStatus.Abandoned => EncounterMarker.RunAbandoned,
            _ => EncounterMarker.RunOngoing,
        };
    }

    public static bool DeleteFloorSet(int encounter_id, int floor_set_id)
    {
        RepositoryContext.EncounterEventRepository.DeleteEvent(floor_set_id);
        var hasFloorSetsLeft = FloorSetCount(encounter_id) > 0;
        if (!hasFloorSetsLeft)
        {
            PlayerEncounterService.DeleteEncounterForEveryone(encounter_id);
        }

        return hasFloorSetsLeft;
    }

    public static bool IsOnlyFloorSet(int encounter_id)
    {
        return FloorSetCount(encounter_id) == 1;
    }

    private static int FloorSetCount(int encounter_id)
    {
        return RepositoryContext.EncounterEventRepository.GetEvents(encounter_id).Count(floorSet => floorSet.Type == EncounterEventType.DeepDungeonSet);
    }

    public static long TotalDuration(int encounter_id)
    {
        return RepositoryContext.EncounterEventRepository.GetEvents(encounter_id)
            .Where(floorSet => floorSet.Type == EncounterEventType.DeepDungeonSet)
            .Sum(floorSet => (floorSet.Ended == 0 ? System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() : floorSet.Ended) - floorSet.Started);
    }

    public static long LastPlayed(int encounter_id)
    {
        return RepositoryContext.EncounterEventRepository.GetEvents(encounter_id)
            .Where(floorSet => floorSet.Type == EncounterEventType.DeepDungeonSet)
            .Select(floorSet => floorSet.Ended == 0 ? floorSet.Started : floorSet.Ended)
            .DefaultIfEmpty()
            .Max();
    }

    #endregion
}
