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
            if (Sheets.Locations.TryGetValue(run.TerritoryId, out var location))
            {
                var admitted = ServiceContext.ConfigService.GetConfig().FateEncounters;
                var people = run.SeenPeople
                    .Where(p => p.ContentId != run.YourContentId &&
                                OverworldEventPlayers.IsAdmitted(p, run.WasInParty(p.ContentId), admitted))
                    .ToList();
                var farmId = RepositoryContext.FateRepository.FindFarm(run.YourContentId, run.Started - FarmBreakMilliseconds);
                if (people.Count != 0 ||
                    run.IsBeaten ||
                    farmId != null)
                {
                    var alreadyInFarm = farmId is { } id ? RepositoryContext.FateRepository.GetPlayerIds(id) : [];
                    var participants = people.Select(p => ToParticipant(p, run, location, alreadyInFarm))
                                             .DistinctBy(p => p.PlayerId)
                                             .ToList();
                    var playerIds = participants.Select(p => p.PlayerId)
                                                .ToList();
                    var mark = new FateMark(run.FateId, run.TerritoryId, run.WorldId, run.Center.X, run.Center.Z, run.Started, run.LastInsideAt, run.IsBeaten, playerIds.Select(p => (uint)p)
                                                                                                                                                                        .ToList());
                    var encounterId = RepositoryContext.FateRepository.Save(new FateRecord(mark, run.YourContentId, run.YourJobIds, participants, run.SessionStarted), farmId);
                    FateFarms.Changed();
                    if (encounterId != 0 &&
                        playerIds.Count > 0)
                    {
                        OverworldEventPlayers.ReplaceVisitMeetings([run.TerritoryId], playerIds, run.Started, run.LastInsideAt);
                    }

                    Plugin.PluginLog.Information($"[Fate] Saved FATE {run.FateId} to {(farmId == null ? "new" : "open")} farm {encounterId}: {(run.IsBeaten ? "beaten" : "not beaten")} ({run.Ending}), {people.Count} of {run.SeenPeople.Count} people.");
                }
            }
        }
    }

    private static FateParticipant ToParticipant(PlayerData seen, FateRun run, LocationData location, HashSet<int> already_in_farm)
    {
        var known = ServiceContext.PlayerDataService.GetPlayer(seen.ContentId, seen.Name, seen.HomeWorld);
        var player = known != null &&
                     already_in_farm.Contains(known.Id) ? StillHere(known, location, run.LastInsideAt) : Meet(seen, run, location);
        ServiceContext.PlayerDataService.UpdatePlayer(player);
        return new FateParticipant(player.Id, seen.ClassJob, seen.Level, run.WasInParty(seen.ContentId));
    }

    private static Player StillHere(Player player, LocationData location, long seen_at)
    {
        player.LastSeen = seen_at;
        player.LastTerritoryType = location.TerritoryId;
        return player;
    }

    private static Player Meet(PlayerData seen, FateRun run, LocationData location)
    {
        var player = OverworldEventPlayers.SeeOrCreate(seen, location, run.LastInsideAt);
        EncounterTallyService.RecordFate(player, seen.ClassJob, run.LastInsideAt);
        OverworldEventPlayers.AddToGroups(player, ServiceContext.ConfigService.GetConfig().FateDefaultGroupIds, GroupSource.FateDefault);
        return player;
    }

    #endregion
}
