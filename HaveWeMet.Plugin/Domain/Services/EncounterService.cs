using System;
using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Data;
using HaveWeMet.Extensions;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public class EncounterService
{
    private const long NinetyDaysInMilliseconds = 7776000000;
    private const int MaxBatchSize = 500;

    public Encounter? CurrentEncounter { get; private set;  }
    public Encounter? CurrentEncounterSnapshot { get; private set;  }

    public static void UpdateEncounter(Encounter encounter) =>
        RepositoryContext.EncounterRepository.UpdateEncounter(encounter);

    public static void EnsureNoOpenEncounters()
    {
        Plugin.PluginLog.Verbose("Entering EncounterService.EnsureNoOpenEncounters()");
        var encounters = RepositoryContext.EncounterRepository.GetAllOpenEncounters();
        if (encounters == null || encounters.Count == 0)
        {
            Plugin.PluginLog.Verbose("No open encounters found.");
            return;
        }

        foreach (var encounter in encounters)
        {
            Plugin.PluginLog.Verbose($"Ending encounter: {encounter.Id}");
            encounter.Ended = encounter.Updated;
            UpdateEncounter(encounter);
            PlayerEncounterService.EndPlayerEncounters(encounter.Id);
        }
    }

    public static Encounter? GetEncounter(int id) =>
        RepositoryContext.EncounterRepository.GetEncounter(id);

    public static List<CharacterEncounterRow> GetCharacterDutyRows() =>
        RepositoryContext.EncounterRepository.GetCharacterEncounterRows()
            .Where(row => LocationTypeExtension.IsDutyTerritory((uint)row.territory_type_id))
            .ToList();

    public static Dictionary<ulong, int> GetDutyCountsByCharacter()
    {
        var raidCounts = RepositoryContext.EncounterEventRepository.GetEventCountsByCharacter(EncounterEventType.FieldOpRaid);
        return GetCharacterDutyRows()
            .Select(row => (ContentId: (ulong)row.content_id, Count: row.count))
            .Concat(raidCounts.Select(raid => (ContentId: raid.Key, Count: raid.Value)))
            .GroupBy(row => row.ContentId)
            .ToDictionary(group => group.Key, group => group.Sum(row => row.Count));
    }

    public static List<(int PlayerId, int Encounters)> GetMostPlayedWith(ulong contentId)
    {
        var raidCounts = RepositoryContext.EncounterEventRepository.GetEventCountsByPlayer(EncounterEventType.FieldOpRaid, contentId);
        return RepositoryContext.EncounterRepository.GetCharacterPartnerRows(contentId)
            .Where(row => LocationTypeExtension.IsDutyTerritory((uint)row.territory_type_id))
            .Select(row => (PlayerId: row.player_id, Count: row.count))
            .Concat(raidCounts.Select(raid => (PlayerId: raid.Key, Count: raid.Value)))
            .GroupBy(row => row.PlayerId)
            .Select(group => (PlayerId: group.Key, Encounters: group.Sum(row => row.Count)))
            .OrderByDescending(partner => partner.Encounters)
            .ToList();
    }

    public static List<Encounter> GetEncountersForCharacter(ulong contentId) =>
        RepositoryContext.EncounterRepository.GetEncountersForCharacter(contentId);

    public static void CreateEncounter(Encounter encounter) =>
        RepositoryContext.EncounterRepository.CreateEncounter(encounter);

    public static int GetEncountersCount() =>
        RepositoryContext.EncounterRepository.GetAllEncounters()?.Count ?? 0;

    public int GetEncountersForDeletionCount() =>
        GetEncountersForDeletion().Count;

    public void Dispose() =>
        EndCurrentEncounter();

    public Encounter? GetCurrentEncounter()
    {
        CurrentEncounterSnapshot = CurrentEncounter;
        return CurrentEncounterSnapshot;
    }

    public void StartCurrentEncounter(LocationData location)
    {
        Plugin.PluginLog.Verbose($"Entering EncounterService.StartCurrentEncounter(): {location.TerritoryId}");
        var loc = Sheets.Locations[location.TerritoryId];

        var isFieldOp = DutyCategories.Of(location.TerritoryId) == DutyCategory.FieldOperation;
        var trackDeaths = isFieldOp ? FieldOpConfig.TrackDeaths : ShouldTrackDeaths(loc);
        CreateEncounter(new Encounter { TerritoryTypeId = location.TerritoryId, Wipes = 0, YourDeaths = trackDeaths ? 0 : null });
        CurrentEncounter = RepositoryContext.EncounterRepository.GetOpenEncounter();
        if (CurrentEncounter == null)
        {
            Plugin.PluginLog.Warning("Failed to start encounter.");
            return;
        }

        CurrentEncounter.DefaultCategoryIds = CategoryService.GetDefaultCategoryIds(loc);
        CurrentEncounter.IsFieldOp = isFieldOp;
        CurrentEncounter.SaveEncounter = CurrentEncounter.IsFieldOp ? TracksFieldOps() : ShouldSaveEncounter(loc);
        CurrentEncounter.SavePlayers = CurrentEncounter.IsFieldOp ? TracksFieldOps() : ShouldSavePlayers(loc);
        CurrentEncounter.TrackDeaths = trackDeaths;
    }

    public void AddYourDeath()
    {
        var encounter = CurrentEncounter;
        if (encounter is not { TrackDeaths: true })
            return;

        encounter.YourDeaths = (encounter.YourDeaths ?? 0) + 1;
        UpdateEncounter(encounter);
    }

    private static bool ShouldTrackDeaths(LocationData loc) =>
        ServiceContext.ConfigService.GetConfig().GetTrackingLocationConfig(loc.LocationType).TrackDeaths;

    public void RecordWipe()
    {
        var encounter = CurrentEncounter;
        if (encounter == null)
            return;

        encounter.Wipes = (encounter.Wipes ?? 0) + 1;
        UpdateEncounter(encounter);
    }

    public void CompleteCurrentEncounter()
    {
        if (CurrentEncounter is { SaveEncounter: true, IsCompleted: false } encounter)
        {
            encounter.IsCompleted = true;
            if (DutyCategories.AllowsMarkers(encounter.TerritoryTypeId))
                PlayerEncounterService.MarkLeftEarly(encounter.Id);

            PlayerEncounterService.EndPlayerEncounters(encounter.Id);
        }

        MarkCurrentEncounterCleared();
    }

    public void LeaveCurrentEncounter()
    {
        if (CurrentEncounter is { SaveEncounter: true, IsCompleted: false } encounter && LocationTypeExtension.IsDutyTerritory(encounter.TerritoryTypeId) && DutyCategories.AllowsMarkers(encounter.TerritoryTypeId))
            PlayerEncounterService.MarkFirstToLeave(encounter.Id);

        EndCurrentEncounter();
    }

    private void MarkCurrentEncounterCleared()
    {
        if (CurrentEncounter == null)
        {
            LogClear("Duty completed, but there is no current encounter, so nothing was recorded.");
            return;
        }

        if (CurrentEncounter.Cleared)
        {
            LogClear($"Duty completed; encounter {CurrentEncounter.Id} was already marked as cleared.");
            return;
        }

        if (!Sheets.Locations.TryGetValue(CurrentEncounter.TerritoryTypeId, out var location))
        {
            LogClear($"Duty completed; territory {CurrentEncounter.TerritoryTypeId} is not in the location sheet, so nothing was recorded.");
            return;
        }

        if (!TracksClears(location.LocationType))
        {
            LogClear($"Duty completed; territory {CurrentEncounter.TerritoryTypeId} is type {location.LocationType}, which is not tracked (Track Clears off for regular duties?).");
            return;
        }

        CurrentEncounter.Cleared = true;
        UpdateEncounter(CurrentEncounter);
        LogClear($"Marked encounter {CurrentEncounter.Id} (territory {CurrentEncounter.TerritoryTypeId}, {location.LocationType}) as cleared.");
    }

    public void RecordYourCharacter(ulong contentId)
    {
        var encounter = CurrentEncounter;
        if (contentId == 0 || encounter is not { SaveEncounter: true } || encounter.YourContentId != null)
            return;

        encounter.YourContentId = contentId;
        UpdateEncounter(encounter);
    }

    public void RecordYourJob(uint jobId)
    {
        var encounter = CurrentEncounter;
        if (jobId == 0 || encounter is not { SaveEncounter: true } || encounter.YourJobIds.Contains(jobId))
            return;

        encounter.YourJobIds.Add(jobId);
        UpdateEncounter(encounter);
    }

    private static bool TracksClears(LocationType locationType) =>
        locationType == LocationType.HighEndContent ||
        (locationType == LocationType.Content && ServiceContext.ConfigService.GetConfig().Content.TrackClears);

    private static void LogClear(string message) => Plugin.PluginLog.Information($"[Clears] {message}");

    public void EndCurrentEncounter()
    {
        Plugin.PluginLog.Verbose("Entering EncounterService.EndCurrentEncounter()");
        if (CurrentEncounter == null)
        {
            if (Plugin.ClientStateHandler.IsLoggedIn)
                Plugin.PluginLog.Warning("Failed to end encounter.");

            return;
        }

        CurrentEncounter.Ended = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        UpdateEncounter(CurrentEncounter);
        PlayerEncounterService.EndPlayerEncounters(CurrentEncounter.Id);
        CurrentEncounter = null;
    }

    public void DeleteEncounters()
    {
        var encounters = GetEncountersForDeletion();
        var encounterIds = encounters.Select(e => e.Id).ToList();

        for (var i = 0; i < encounterIds.Count; i += MaxBatchSize)
        {
            var currentBatch = encounterIds.Skip(i).Take(MaxBatchSize).ToList();
            RepositoryContext.EncounterRepository.DeleteEncountersWithRelations(currentBatch);
        }

        RepositoryContext.RunMaintenanceChecks(true);
    }

    private static FieldOpTrackingConfig FieldOpConfig => ServiceContext.ConfigService.GetConfig().FieldOps;

    private static bool TracksFieldOps() => FieldOpConfig.Tracking != FieldOpTracking.DontTrack;

    private static bool ShouldSaveEncounter(LocationData loc)
    {
        Plugin.PluginLog.Verbose($"Entering EncounterService.ShouldSaveEncounter(): {loc.LocationType}");
        var config = ServiceContext.ConfigService.GetConfig().GetTrackingLocationConfig(loc.LocationType);
        return config.AddEncounters;
    }

    private static bool ShouldSavePlayers(LocationData loc)
    {
        Plugin.PluginLog.Verbose($"Entering EncounterService.ShouldSavePlayers(): {loc.LocationType}");
        var config = ServiceContext.ConfigService.GetConfig().GetTrackingLocationConfig(loc.LocationType);
        return config.AddPlayers;
    }

    private List<Encounter> GetEncountersForDeletion()
    {
        var allEncounters = RepositoryContext.EncounterRepository.GetAllEncounters();
        if (allEncounters == null)
            return [];

        var currentTimeUnix = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var options = ServiceContext.ConfigService.GetConfig().EncounterDataActionOptions;
        var encountersForDeletion = new List<Encounter>();

        foreach (var encounter in allEncounters)
        {
            var location = Sheets.Locations[encounter.TerritoryTypeId];

            var shouldDelete =
                !(options.KeepEncountersInOverworld && location.LocationType == LocationType.Overworld) &&
                !(options.KeepEncountersInNormalContent && location.LocationType == LocationType.Content) &&
                !(options.KeepEncountersInHighEndContent && location.LocationType == LocationType.HighEndContent) &&
                !(options.KeepEncountersFromLast90Days && currentTimeUnix - encounter.Created <= NinetyDaysInMilliseconds);

            if (shouldDelete)
                encountersForDeletion.Add(encounter);
        }

        if (CurrentEncounter != null && encountersForDeletion.Any(encounter => encounter.Id == CurrentEncounter?.Id))
            encountersForDeletion.Remove(CurrentEncounter);

        return encountersForDeletion;
    }
}
