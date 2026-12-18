using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace HaveWeMet;

public class EncounterService
{
    #region Fields

    private const long NinetyDaysInMilliseconds = 7776000000;
    private const int MaxBatchSize = 500;
    private const long ResumeWindowMilliseconds = 3600000;
    private int MarkedLeaderEncounterId;
    private readonly object VisitLock = new();
    private LocationData? PendingVisitLocation;
    private VisitPlace? CurrentVisitPlace;
    private VisitPlace? LastVisitPlace;
    private int LastVisitId;
    private bool WasElsewhere;

    #endregion

    #region Properties

    public VisitPlace? LastPlace => this.LastVisitPlace;

    public Vector2? VisitDoor { get; private set; }

    public uint VisitDoorMap { get; private set; }

    public Encounter? CurrentEncounter { get; private set;  }

    public Encounter? CurrentEncounterSnapshot { get; private set;  }

    private bool IsMidRunFloorSet =>
        this.CurrentEncounter is { IsDeepDungeon: true } && !DeepDungeonSets.IsFinalSet((uint)Plugin.ClientStateHandler.TerritoryType);

    private static FieldOpTrackingConfig FieldOpConfig => ServiceContext.ConfigService.GetConfig().FieldOps;

    #endregion

    #region Methods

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

    public static List<Encounter> GetEncountersForCharacter(ulong contentId) =>
        RepositoryContext.EncounterRepository.GetEncountersForCharacter(contentId);

    public static void CreateEncounter(Encounter encounter) =>
        RepositoryContext.EncounterRepository.CreateEncounter(encounter);

    public static int GetEncountersCount() =>
        RepositoryContext.EncounterRepository.GetAllEncounters()?.Count ?? 0;

    public int GetEncountersForDeletionCount() =>
        this.GetEncountersForDeletion().Count;

    public int GetPlayersForDeletionCount()
    {
        if (ServiceContext.ConfigService.GetConfig().EncounterDataActionOptions.DeletePlayersLeftWithoutEncounters)
        {
            return PlayersLeftWithout(this.GetEncountersForDeletion().Select(e => e.Id).ToList()).Count;
        }

        return 0;
    }

    private static List<int> PlayersLeftWithout(List<int> encounter_ids)
    {
        var deleted = encounter_ids.ToHashSet();
        var leftIds = RepositoryContext.EncounterRepository
            .GetEncounterIdsByPlayer()
            .Where(p => p.Value.All(deleted.Contains))
            .Select(p => p.Key)
            .ToList();
        return RepositoryContext.PlayerRepository.GetUnprotectedPlayers(leftIds);
    }

    public void Dispose() =>
        this.EndCurrentEncounter();

    public Encounter? GetCurrentEncounter()
    {
        this.CurrentEncounterSnapshot = this.CurrentEncounter;
        return this.CurrentEncounterSnapshot;
    }

    public void StartCurrentEncounter(LocationData location)
    {
        Plugin.PluginLog.Verbose($"Entering EncounterService.StartCurrentEncounter(): {location.TerritoryId}");
        var loc = Sheets.Locations[location.TerritoryId];
        if (loc.LocationType == LocationType.Overworld)
        {
            this.WasElsewhere = true;
            this.WaitForVisitPlace(loc);
            return;
        }

        Interactions.Close();
        var isFieldOp = DutyCategories.IsFieldOpVisit(location.TerritoryId);
        var recordsDeaths = loc.LocationType.IsDuty() && DutyCategories.HasDeaths(DutyCategories.Of(location.TerritoryId));
        this.CurrentEncounter = (this.WasElsewhere ? null : ResumeEncounter(loc)) ?? CreateCurrentEncounter(location.TerritoryId, recordsDeaths, loc.LocationType.IsDuty() ? RouletteQueue.ReadForDuty() : null);
        this.WasElsewhere = false;
        if (this.CurrentEncounter == null)
        {
            Plugin.PluginLog.Warning("Failed to start encounter.");
            return;
        }

        ApplyTracking(this.CurrentEncounter, loc);
        this.CurrentEncounter.IsFieldOp = isFieldOp;
        this.CurrentEncounter.IsDeepDungeon = DeepDungeonSets.IsSet(location.TerritoryId);
        this.CurrentEncounter.RecordsDeaths = recordsDeaths;
    }

    private void WaitForVisitPlace(LocationData location)
    {
        lock (this.VisitLock)
        {
            this.PendingVisitLocation = location;
            this.CurrentVisitPlace = null;
            this.CurrentEncounter = null;
        }
    }

    public void SyncVisit(VisitFrame? frame)
    {
        if (frame == null)
        {
            return;
        }

        lock (this.VisitLock)
        {
            if (this.PendingVisitLocation != null)
            {
                this.PendingVisitLocation = null;
                this.StartVisit(frame.Place);
            }
            else if (this.CurrentVisitPlace is { } place && this.CurrentEncounter is { } visit && (place != frame.Place || HasTrackingChanged(visit, place)))
            {
                this.EndCurrentEncounter();
                this.StartVisit(frame.Place);
            }

            if (!frame.IsInside && this.CurrentVisitPlace == frame.Place)
            {
                this.VisitDoor = new Vector2(frame.YourPosition.X, frame.YourPosition.Z);
                this.VisitDoorMap = Plugin.ClientStateHandler.MapId;
            }
        }
    }

    public void ForgetVisit()
    {
        lock (this.VisitLock)
        {
            this.LastVisitPlace = null;
            this.LastVisitId = 0;
            this.VisitDoor = null;
        }
    }

    private void StartVisit(VisitPlace place)
    {
        if (!Sheets.Locations.TryGetValue(place.TerritoryId, out var location))
        {
            return;
        }

        var continued = this.ContinueVisit(place);
        this.CurrentEncounter = continued ?? CreateVisit(place, location);
        if (this.CurrentEncounter == null)
        {
            return;
        }

        ApplyTracking(this.CurrentEncounter, location);
        var saves = SavesVisit(place);
        ApplyTracking(this.CurrentEncounter, saves, saves, this.CurrentEncounter.DefaultCategoryIds, this.CurrentEncounter.DefaultGroupSource);

        if (continued == null)
        {
            this.VisitDoor = null;
        }

        if (this.LastVisitPlace != null && this.LastVisitPlace != place)
        {
            Interactions.Close();
        }

        this.CurrentVisitPlace = place;
        this.LastVisitPlace = place;
        this.LastVisitId = this.CurrentEncounter.Id;
        Plugin.PluginLog.Information($"[Visits] {(continued == null ? "Started" : "Continued")} visit {this.CurrentEncounter.Id} to territory {place.TerritoryId}{(place.Ward is { } ward ? $" ward {ward}" : string.Empty)} on world {place.WorldId}.");
    }

    private Encounter? ContinueVisit(VisitPlace place)
    {
        var lastId = this.LastVisitPlace == place ? this.LastVisitId : 0;
        var last = lastId != 0 ? GetEncounter(lastId) : RepositoryContext.EncounterRepository.GetLatestEncounter();
        if (last == null || !IsSamePlace(last, place) || (lastId == 0 && !IsWithinResumeWindow(last)))
        {
            return null;
        }

        last.Ended = 0;
        UpdateEncounter(last);
        return last;
    }

    private static bool IsSamePlace(Encounter encounter, VisitPlace place) =>
        encounter.IsZoneVisit && encounter.TerritoryTypeId == place.TerritoryId && encounter.Ward == place.Ward && encounter.WorldId == place.WorldId;

    private static bool IsWithinResumeWindow(Encounter encounter) =>
        encounter.Ended != 0 && DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - encounter.Ended <= ResumeWindowMilliseconds;

    private static bool HasTrackingChanged(Encounter visit, VisitPlace place) => visit.SaveEncounter != SavesVisit(place);

    private static bool SavesVisit(VisitPlace place)
    {
        var config = ServiceContext.ConfigService.GetConfig();
        if (!config.TrackPassersby)
        {
            return false;
        }

        return config.OverworldAreas switch
        {
            OverworldAreas.Residences => place.Ward != null,
            OverworldAreas.Cities => place.Ward != null || ZoneVisitPlaces.IsCity(place.TerritoryId),
            _ => true,
        };
    }

    private static Encounter? CreateVisit(VisitPlace place, LocationData location)
    {
        var isSaved = SavesVisit(place);
        if (isSaved)
        {
            ServiceContext.TagService.GetOrCreateDefaultTag(TagType.Area, place.TerritoryId);
        }

        CreateEncounter(new Encounter { TerritoryTypeId = place.TerritoryId, Wipes = 0, IsZoneVisit = isSaved, Ward = place.Ward, WorldId = place.WorldId, SessionStarted = SessionClock.Current() });
        return RepositoryContext.EncounterRepository.GetOpenEncounter();
    }

    private static void ApplyTracking(Encounter encounter, LocationData location)
    {
        if (DutyCategories.IsFieldOpVisit(location.TerritoryId))
        {
            ApplyTracking(encounter, TracksFieldOps(), TracksFieldOps(), FieldOpConfig.DefaultGroupIds, GroupSource.FieldOpsDefault);
            return;
        }

        if (DutyCategories.Of(location.TerritoryId) == DutyCategory.PvP)
        {
            var pvp = PvpSettings.ForTerritory(location.TerritoryId);
            ApplyTracking(encounter, pvp.SavesPlayers, pvp.SavesPlayers, pvp.DefaultGroupIds, pvp.DefaultGroupSource);
            return;
        }

        var settings = DutySettings.For(location);
        ApplyTracking(encounter, settings.AddEncounters, settings.AddPlayers, settings.DefaultGroupIds, settings.DefaultGroupSource);
    }

    private static void ApplyTracking(Encounter encounter, bool saveEncounter, bool savePlayers, IEnumerable<int> defaultGroupIds, GroupSource defaultGroupSource)
    {
        encounter.SaveEncounter = saveEncounter;
        encounter.SavePlayers = savePlayers;
        encounter.DefaultCategoryIds = defaultGroupIds.ToList();
        encounter.DefaultGroupSource = defaultGroupSource;
    }

    private static Encounter? CreateCurrentEncounter(uint territoryId, bool recordsDeaths, QueuedRoulette? roulette)
    {
        CreateEncounter(new Encounter { TerritoryTypeId = territoryId, Wipes = 0, YourDeaths = recordsDeaths ? 0 : null, SessionStarted = SessionClock.Current(), RouletteId = roulette?.RouletteId });
        var encounter = RepositoryContext.EncounterRepository.GetOpenEncounter();
        if (encounter != null && roulette != null)
        {
            encounter.QueuedWithContentIds = roulette.PartyContentIds;
        }

        return encounter;
    }

    private static Encounter? ResumeEncounter(LocationData location)
    {
        if (!location.LocationType.IsDuty() || RepositoryContext.EncounterRepository.GetLatestEncounter() is not { } latest || !IsResumable(latest, location.TerritoryId))
        {
            return null;
        }

        latest.Ended = 0;
        latest.WasResumed = true;
        UpdateEncounter(latest);
        Plugin.PluginLog.Information($"[Tracking] Resumed encounter {latest.Id} in territory {location.TerritoryId} after a reload or disconnect.");
        return latest;
    }

    private static bool IsResumable(Encounter latest, uint territoryId) =>
        latest.Ended != 0 &&
        DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - latest.Ended <= ResumeWindowMilliseconds &&
        DeepDungeonSets.DutyTerritory(latest.TerritoryTypeId) == DeepDungeonSets.DutyTerritory(territoryId);

    public void FoldInto(int runEncounterId)
    {
        if (this.CurrentEncounter is not { } current || current.Id == runEncounterId || GetEncounter(runEncounterId) is not { } run)
        {
            return;
        }

        var replacedIds = EncounterFold.Move(current.Id, runEncounterId);
        run.Ended = 0;
        EncounterFold.AddYourDetails(current, run);
        UpdateEncounter(run);
        CopyRuntimeState(current, run);
        this.CurrentEncounter = run;
        ServiceContext.PlayerCacheService.ReplaceOpenPlayerEncounters(replacedIds);
    }

    private static void CopyRuntimeState(Encounter from, Encounter to)
    {
        to.SaveEncounter = from.SaveEncounter;
        to.SavePlayers = from.SavePlayers;
        to.RecordsDeaths = from.RecordsDeaths;
        to.QueuedWithContentIds = from.QueuedWithContentIds;
        to.IsFieldOp = from.IsFieldOp;
        to.IsDeepDungeon = from.IsDeepDungeon;
        to.DefaultCategoryIds = from.DefaultCategoryIds;
        to.DefaultGroupSource = from.DefaultGroupSource;
    }

    public void AddYourDeath()
    {
        var encounter = this.CurrentEncounter;
        if (encounter is not { RecordsDeaths: true })
        {
            return;
        }

        encounter.YourDeaths = (encounter.YourDeaths ?? 0) + 1;
        UpdateEncounter(encounter);
    }

    public void RecordWipe()
    {
        var encounter = this.CurrentEncounter;
        if (encounter == null)
        {
            return;
        }

        encounter.Wipes = (encounter.Wipes ?? 0) + 1;
        UpdateEncounter(encounter);
    }

    public void CompleteCurrentEncounter()
    {
        if (this.IsMidRunFloorSet)
        {
            LogClear($"Floor set completed in encounter {this.CurrentEncounter!.Id}; the run is cleared on its final set.");
            return;
        }

        if (this.CurrentEncounter is { SaveEncounter: true, IsCompleted: false } encounter)
        {
            encounter.IsCompleted = true;
            if (DutyCategories.AllowsMarkers(encounter.TerritoryTypeId))
            {
                PlayerEncounterService.MarkLeftEarly(encounter.Id);
            }

            PlayerEncounterService.EndPlayerEncounters(encounter.Id);
        }

        this.MarkCurrentEncounterCleared();
    }

    public void LeaveCurrentEncounter()
    {
        if (this.CurrentEncounter is { SaveEncounter: true, IsCompleted: false } encounter && LocationTypeExtension.IsDutyTerritory(encounter.TerritoryTypeId) && DutyCategories.AllowsMarkers(encounter.TerritoryTypeId))
        {
            PlayerEncounterService.MarkFirstToLeave(encounter.Id);
        }

        this.EndCurrentEncounter();
    }

    private void MarkCurrentEncounterCleared()
    {
        if (this.CurrentEncounter == null)
        {
            LogClear("Duty completed, but there is no current encounter, so nothing was recorded.");
            return;
        }

        if (this.CurrentEncounter.Cleared)
        {
            LogClear($"Duty completed; encounter {this.CurrentEncounter.Id} was already marked as cleared.");
            return;
        }

        if (!Sheets.Locations.TryGetValue(this.CurrentEncounter.TerritoryTypeId, out var location))
        {
            LogClear($"Duty completed; territory {this.CurrentEncounter.TerritoryTypeId} is not in the location sheet, so nothing was recorded.");
            return;
        }

        if (!RecordsClears(location))
        {
            LogClear($"Duty completed; territory {this.CurrentEncounter.TerritoryTypeId} is a kind of duty without clears.");
            return;
        }

        this.CurrentEncounter.Cleared = true;
        UpdateEncounter(this.CurrentEncounter);
        ClearRewards.Apply(this.CurrentEncounter);
        LogClear($"Marked encounter {this.CurrentEncounter.Id} (territory {this.CurrentEncounter.TerritoryTypeId}, {location.LocationType}) as cleared.");
    }

    public void RecordYourCharacter(ulong contentId)
    {
        var encounter = this.CurrentEncounter;
        if (contentId == 0 || encounter is not { SaveEncounter: true } || encounter.YourContentId != null)
        {
            return;
        }

        encounter.YourContentId = contentId;
        UpdateEncounter(encounter);
    }

    public void RecordYourJob(uint jobId)
    {
        var encounter = this.CurrentEncounter;
        if (jobId == 0 || encounter is not { SaveEncounter: true } || encounter.YourJobIds.Contains(jobId))
        {
            return;
        }

        encounter.YourJobIds.Add(jobId);
        UpdateEncounter(encounter);
    }

    public void RecordYourJobPair(JobPair pair)
    {
        var encounter = this.CurrentEncounter;
        if (encounter is not { SaveEncounter: true } || encounter.YourJobPairs.Contains(pair))
        {
            return;
        }

        encounter.YourJobPairs.Add(pair);
        UpdateEncounter(encounter);
        PhantomJobs.EnsureTag(pair.PhantomJobId);
    }

    public void RecordPartyFinder(PartyFinderListing? listing)
    {
        var encounter = this.CurrentEncounter;
        if (listing == null || encounter is not { SaveEncounter: true } || !listing.IsFor(encounter.TerritoryTypeId))
        {
            return;
        }

        if (encounter.PartyFinderMessage == null)
        {
            SavePartyFinderListing(encounter, listing);
        }

        if (this.MarkedLeaderEncounterId != encounter.Id && PlayerEncounterService.MarkPartyFinderLeader(encounter, listing.LeaderContentId))
        {
            this.MarkedLeaderEncounterId = encounter.Id;
            Plugin.PluginLog.Information($"[PartyFinder] Marked the leader of listing {listing.ListingId} on encounter {encounter.Id}.");
        }
    }

    private static void SavePartyFinderListing(Encounter encounter, PartyFinderListing listing)
    {
        encounter.PartyFinderMessage = listing.Message;
        encounter.PartyFinderObjective = listing.Objective;
        encounter.PartyFinderTags = (int)listing.Tags;
        encounter.PartyFinderListingId = (long)listing.ListingId;
        UpdateEncounter(encounter);
        Plugin.PluginLog.Information($"[PartyFinder] Saved listing {listing.ListingId} on encounter {encounter.Id}.");
    }

    private static bool RecordsClears(LocationData location) =>
        location.LocationType.IsDuty() && DutyCategories.HasClears(location.TerritoryId);

    private static void LogClear(string message) => Plugin.PluginLog.Information($"[Clears] {message}");

    public void EndCurrentEncounter()
    {
        Plugin.PluginLog.Verbose("Entering EncounterService.EndCurrentEncounter()");
        if (this.CurrentEncounter == null)
        {
            if (Plugin.ClientStateHandler.IsLoggedIn)
            {
                Plugin.PluginLog.Warning("Failed to end encounter.");
            }

            return;
        }

        lock (this.VisitLock)
        {
            if (this.CurrentEncounter == null)
            {
                return;
            }

            this.CurrentEncounter.Ended = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            UpdateEncounter(this.CurrentEncounter);
            PlayerEncounterService.EndPlayerEncounters(this.CurrentEncounter.Id);
            var wasVisit = this.CurrentEncounter.IsZoneVisit;
            this.CurrentEncounter = null;
            if (wasVisit)
            {
                DeleteEmptyVisits();
            }
        }
    }

    public static void DeleteEmptyVisits()
    {
        if (ServiceContext.ConfigService.GetConfig().SaveEmptyZones)
        {
            return;
        }

        var emptyIds = RepositoryContext.EncounterRepository.GetEmptyZoneVisitIds();
        if (emptyIds.Count == 0 || !RepositoryContext.EncounterRepository.DeleteEncountersWithRelations(emptyIds))
        {
            return;
        }

        Plugin.PluginLog.Information($"[Visits] Deleted {emptyIds.Count} zone visits with no passersby.");
    }

    public void DeleteEncounters()
    {
        var encounters = this.GetEncountersForDeletion();
        var encounterIds = encounters.Select(e => e.Id).ToList();
        var deletesPlayers = ServiceContext.ConfigService.GetConfig().EncounterDataActionOptions.DeletePlayersLeftWithoutEncounters;
        var leftIds = deletesPlayers ? PlayersLeftWithout(encounterIds) : [];

        for (var i = 0; i < encounterIds.Count; i += MaxBatchSize)
        {
            var currentBatch = encounterIds.Skip(i).Take(MaxBatchSize).ToList();
            RepositoryContext.EncounterRepository.DeleteEncountersWithRelations(currentBatch);
        }

        if (deletesPlayers)
        {
            foreach (var batch in leftIds.Chunk(MaxBatchSize))
            {
                RepositoryContext.PlayerRepository.DeletePlayersWithRelations(batch.ToList());
            }

            Plugin.PluginLog.Information($"[Data] Deleted {leftIds.Count} players left without encounters.");
        }

        RepositoryContext.RunMaintenanceChecks(true);
        ServiceContext.PlayerDataService.RefreshAllPlayers();
    }

    private static bool TracksFieldOps() => FieldOpConfig.Tracking != FieldOpTracking.DontTrack;

    private List<Encounter> GetEncountersForDeletion()
    {
        var allEncounters = RepositoryContext.EncounterRepository.GetAllEncounters();
        if (allEncounters == null)
        {
            return [];
        }

        var currentTimeUnix = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var options = ServiceContext.ConfigService.GetConfig().EncounterDataActionOptions;
        var encountersForDeletion = new List<Encounter>();

        foreach (var encounter in allEncounters)
        {
            var shouldDelete =
                options.DeleteCategories.Contains(DutyCategories.OfEncounter(encounter)) &&
                !(options.KeepEncountersFromLast90Days && currentTimeUnix - encounter.Created <= NinetyDaysInMilliseconds);

            if (shouldDelete)
            {
                encountersForDeletion.Add(encounter);
            }
        }

        if (this.CurrentEncounter != null && encountersForDeletion.Any(encounter => encounter.Id == this.CurrentEncounter?.Id))
        {
            encountersForDeletion.Remove(this.CurrentEncounter);
        }

        return encountersForDeletion;
    }

    #endregion
}
