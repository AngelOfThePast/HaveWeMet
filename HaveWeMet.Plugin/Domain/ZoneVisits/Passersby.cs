using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Infrastructure;

namespace HaveWeMet.Domain;

public sealed record PasserbyCounts(int Visits, int Players)
{
    public bool IsEmpty => Visits == 0 && Players == 0;
}

public static class Passersby
{
    private const int MaxBatchSize = 500;

    public static PasserbyCounts Count() =>
        new(RepositoryContext.EncounterRepository.GetZoneVisitIds().Count, RepositoryContext.PlayerRepository.GetPasserbyOnlyPlayerIds().Count);

    public static void DeleteAll()
    {
        var playerIds = RepositoryContext.PlayerRepository.GetPasserbyOnlyPlayerIds();
        var visitIds = RepositoryContext.EncounterRepository.GetZoneVisitIds();

        foreach (var batch in Batches(visitIds))
            RepositoryContext.EncounterRepository.DeleteEncountersWithRelations(batch);
        ServiceContext.EncounterService.RestartVisit();

        foreach (var batch in Batches(playerIds))
            RepositoryContext.PlayerRepository.DeletePlayersWithRelations(batch);

        RepositoryContext.PlayerRepository.ClearOverworldSeenCounts();
        RepositoryContext.RunMaintenanceChecks(true);
        ServiceContext.PlayerDataService.RefreshAllPlayers();
        Plugin.PluginLog.Information($"[Visits] Deleted {visitIds.Count} zone visits and {playerIds.Count} passersby.");
    }

    private static IEnumerable<List<int>> Batches(List<int> ids)
    {
        for (var i = 0; i < ids.Count; i += MaxBatchSize)
            yield return ids.Skip(i).Take(MaxBatchSize).ToList();
    }
}
