using System.Linq;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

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

    public static bool IsDeepDungeonRun(this Encounter encounter) => DeepDungeonSets.IsSet(encounter.TerritoryTypeId);

    public static int? FloorReached(Encounter encounter) => encounter.IsDeepDungeonRun() ? encounter.MiscInt1 : null;

    public static RunStatus? Status(Encounter encounter) => encounter.IsDeepDungeonRun() ? (RunStatus?)encounter.MiscInt2 : null;

    public static void SetFloorReached(Encounter encounter, int floor) => encounter.MiscInt1 = floor;

    public static void SetStatus(Encounter encounter, RunStatus status) => encounter.MiscInt2 = (int)status;

    public static EncounterMarker StatusMarker(RunStatus status) => status switch
    {
        RunStatus.Cleared => EncounterMarker.RunCleared,
        RunStatus.FloorWipe => EncounterMarker.FloorWipe,
        RunStatus.Abandoned => EncounterMarker.RunAbandoned,
        _ => EncounterMarker.RunOngoing,
    };

    public static bool DeleteFloorSet(int encounterId, int floorSetId)
    {
        RepositoryContext.EncounterEventRepository.DeleteEvent(floorSetId);
        var hasFloorSetsLeft = FloorSetCount(encounterId) > 0;
        if (!hasFloorSetsLeft)
        {
            PlayerEncounterService.DeleteEncounterForEveryone(encounterId);
        }

        return hasFloorSetsLeft;
    }

    public static bool IsOnlyFloorSet(int encounterId) => FloorSetCount(encounterId) == 1;

    private static int FloorSetCount(int encounterId) =>
        RepositoryContext.EncounterEventRepository.GetEvents(encounterId).Count(floorSet => floorSet.Type == EncounterEventType.DeepDungeonSet);

    public static long TotalDuration(int encounterId) =>
        RepositoryContext.EncounterEventRepository.GetEvents(encounterId)
            .Where(floorSet => floorSet.Type == EncounterEventType.DeepDungeonSet)
            .Sum(floorSet => (floorSet.Ended == 0 ? System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() : floorSet.Ended) - floorSet.Started);

    public static long LastPlayed(int encounterId) =>
        RepositoryContext.EncounterEventRepository.GetEvents(encounterId)
            .Where(floorSet => floorSet.Type == EncounterEventType.DeepDungeonSet)
            .Select(floorSet => floorSet.Ended == 0 ? floorSet.Started : floorSet.Ended)
            .DefaultIfEmpty()
            .Max();

    #endregion
}
