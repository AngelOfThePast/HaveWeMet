using System.Linq;

namespace HaveWeMet;

public enum DeepDungeonRunStatus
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

    public static int? FloorReached(Encounter run)
    {
        return run.IsDeepDungeonRun() ? run.MiscInt1 : null;
    }

    public static DeepDungeonRunStatus? Status(Encounter run)
    {
        return run.IsDeepDungeonRun() ? (DeepDungeonRunStatus?)run.MiscInt2 : null;
    }

    public static void SetFloorReached(Encounter run, int floor)
    {
        run.MiscInt1 = floor;
    }

    public static void SetStatus(Encounter run, DeepDungeonRunStatus status)
    {
        run.MiscInt2 = (int)status;
    }

    public static EncounterMarker StatusMarker(DeepDungeonRunStatus status)
    {
        return status switch
        {
            DeepDungeonRunStatus.Cleared => EncounterMarker.RunCleared,
            DeepDungeonRunStatus.FloorWipe => EncounterMarker.FloorWipe,
            DeepDungeonRunStatus.Abandoned => EncounterMarker.RunAbandoned,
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
        return RepositoryContext.EncounterEventRepository.GetEvents(encounter_id).Count(f => f.Type == EncounterEventType.DeepDungeonSet);
    }

    public static long TotalDuration(int encounter_id)
    {
        return RepositoryContext.EncounterEventRepository.GetEvents(encounter_id)
            .Where(f => f.Type == EncounterEventType.DeepDungeonSet)
            .Sum(f => (f.Ended == 0 ? System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() : f.Ended) - f.Started);
    }

    public static long LastPlayed(int encounter_id)
    {
        return RepositoryContext.EncounterEventRepository.GetEvents(encounter_id)
            .Where(f => f.Type == EncounterEventType.DeepDungeonSet)
            .Select(f => f.Ended == 0 ? f.Started : f.Ended)
            .DefaultIfEmpty()
            .Max();
    }

    #endregion
}
