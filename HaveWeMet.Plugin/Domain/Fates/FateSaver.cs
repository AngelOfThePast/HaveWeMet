using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public static class FateSaver
{
    #region Fields

    private const long FarmBreakMilliseconds = 7200000;
    private static readonly object Lock = new();

    #endregion

    #region Methods

    public static void Save(FateRun run)
    {
        lock (Lock)
        {
            if (Sheets.TerritoryLookup.TryGetValue(run.TerritoryId, out var fateTerritory))
            {
                var admitted = ServiceContext.ConfigService.GetConfig().FateEncounters;
                var people = run.SeenPeople
                    .Where(p => p.ContentId != run.YourContentId &&
                                OverworldEventPlayers.IsAdmitted(p, run.WasInParty(p.ContentId), admitted))
                    .ToList();
                var farmId = RepositoryContext.FateRepository.FindFarm(run.YourContentId, run.Started - FarmBreakMilliseconds);
                if (people.Count != 0 || run.IsBeaten || farmId != null)
                {
                    var alreadyInFarm = farmId is { } openFarmId ? RepositoryContext.FateRepository.GetPlayerIds(openFarmId) : [];
                    var participants = people.Select(p => ToParticipant(p, run, fateTerritory, alreadyInFarm))
                                             .DistinctBy(p => p.PlayerId)
                                             .ToList();
                    var playerIds = participants.Select(p => p.PlayerId)
                                                .ToList();
                    var mark = new FateMark(run.FateId, run.TerritoryId, run.WorldId, run.Center.X, run.Center.Z, run.Started, run.LastInsideAt, run.IsBeaten, playerIds.Select(p => (uint)p)
                                                                                                                                                                        .ToList());
                    var encounterId = RepositoryContext.FateRepository.Save(new FateRecord(mark, run.YourContentId, run.YourJobIds, participants, run.SessionStarted), farmId);
                    FateFarms.Changed();
                    if (encounterId != 0 && playerIds.Count > 0)
                    {
                        OverworldEventPlayers.ReplaceVisitMeetings([run.TerritoryId], playerIds, run.Started, run.LastInsideAt);
                    }

                    Plugin.PluginLog.Information($"[Fate] Saved FATE {run.FateId} to {(farmId == null ? "new" : "open")} farm {encounterId}: {(run.IsBeaten ? "beaten" : "not beaten")} ({run.Ending}), {people.Count} of {run.SeenPeople.Count} people.");
                }
            }
        }
    }

    private static FateParticipant ToParticipant(PlayerData seen, FateRun run, Territory fate_territory, HashSet<int> already_in_farm)
    {
        var known = ServiceContext.PlayerDataService.GetPlayer(seen.ContentId, seen.Name, seen.HomeWorld);
        var fatePlayer = known != null &&
                         already_in_farm.Contains(known.Id) ? StillHere(known, fate_territory, run.LastInsideAt) : Meet(seen, run, fate_territory);
        ServiceContext.PlayerDataService.UpdatePlayer(fatePlayer);
        return new FateParticipant(fatePlayer.Id, seen.ClassJob, seen.Level, run.WasInParty(seen.ContentId));
    }

    private static Player StillHere(Player player, Territory fate_territory, long seen_at)
    {
        player.LastSeen = seen_at;
        player.LastTerritoryType = fate_territory.TerritoryId;
        return player;
    }

    private static Player Meet(PlayerData seen, FateRun run, Territory fate_territory)
    {
        var metPlayer = OverworldEventPlayers.SeeOrCreate(seen, fate_territory, run.LastInsideAt);
        EncounterTallyService.RecordFate(metPlayer, seen.ClassJob, run.LastInsideAt);
        OverworldEventPlayers.AddToGroups(metPlayer, ServiceContext.ConfigService.GetConfig().FateDefaultGroupIds, GroupSource.FateDefault);
        return metPlayer;
    }

    #endregion
}
