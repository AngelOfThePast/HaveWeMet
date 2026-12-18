using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Data;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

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
            SaveToFarm(run);
        }
    }

    private static void SaveToFarm(FateRun run)
    {
        if (!Sheets.Locations.TryGetValue(run.TerritoryId, out var location))
        {
            return;
        }

        var admitted = ServiceContext.ConfigService.GetConfig().FateEncounters;
        var people = run.SeenPeople
            .Where(player => player.ContentId != run.YourContentId && OverworldEventPlayers.IsAdmitted(player, run.WasInParty(player.ContentId), admitted))
            .ToList();
        var farmId = RepositoryContext.FateRepository.FindFarm(run.YourContentId, run.Started - FarmBreakMilliseconds);
        if (people.Count == 0 && !run.IsBeaten && farmId == null)
        {
            return;
        }

        var alreadyInFarm = farmId is { } id ? RepositoryContext.FateRepository.GetPlayerIds(id) : [];
        var participants = people.Select(player => ToParticipant(player, run, location, alreadyInFarm)).DistinctBy(participant => participant.PlayerId).ToList();
        var playerIds = participants.Select(participant => participant.PlayerId).ToList();
        var mark = new FateMark(run.FateId, run.TerritoryId, run.WorldId, run.Center.X, run.Center.Z, run.Started, run.LastInsideAt, run.IsBeaten, playerIds.Select(playerId => (uint)playerId).ToList());
        var encounterId = RepositoryContext.FateRepository.Save(new FateRecord(mark, run.YourContentId, run.YourJobIds, participants, run.SessionStarted), farmId);
        FateFarms.Changed();
        if (encounterId != 0 && playerIds.Count > 0)
        {
            OverworldEventPlayers.ReplaceVisitMeetings([run.TerritoryId], playerIds, run.Started, run.LastInsideAt);
        }

        Plugin.PluginLog.Information($"[Fate] Saved FATE {run.FateId} to {(farmId == null ? "new" : "open")} farm {encounterId}: {(run.IsBeaten ? "beaten" : "not beaten")} ({run.Ending}), {people.Count} of {run.SeenPeople.Count} people.");
    }

    private static FateParticipant ToParticipant(PlayerData seen, FateRun run, LocationData location, HashSet<int> alreadyInFarm)
    {
        var known = ServiceContext.PlayerDataService.GetPlayer(seen.ContentId, seen.Name, seen.HomeWorld);
        var player = known != null && alreadyInFarm.Contains(known.Id) ? StillHere(known, location, run.LastInsideAt) : Meet(seen, run, location);
        ServiceContext.PlayerDataService.UpdatePlayer(player);
        return new FateParticipant(player.Id, seen.ClassJob, seen.Level, run.WasInParty(seen.ContentId));
    }

    private static Player StillHere(Player player, LocationData location, long seenAt)
    {
        player.LastSeen = seenAt;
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
