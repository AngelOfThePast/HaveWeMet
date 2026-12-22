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
    private Territory? PendingVisitTerritory;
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
        this.CurrentEncounter is { IsDeepDungeon: true } &&
        !DeepDungeonSets.IsFinalSet((uint)Plugin.ClientStateHandler.TerritoryType);

    private static FieldOpTrackingConfig FieldOpConfig => ServiceContext.ConfigService.GetConfig().FieldOps;

    #endregion

    #region Methods

    public static void UpdateEncounter(Encounter changed_encounter)
    {
        RepositoryContext.EncounterRepository.UpdateEncounter(changed_encounter);
    }

    public static void EnsureNoOpenEncounters()
    {
        Plugin.PluginLog.Verbose("Entering EncounterService.EnsureNoOpenEncounters()");
        var encounters = RepositoryContext.EncounterRepository.GetAllOpenEncounters();
        if (encounters == null || encounters.Count == 0)
        {
            Plugin.PluginLog.Verbose("No open encounters found.");
            return;
        }

        foreach (var openEncounter in encounters)
        {
            Plugin.PluginLog.Verbose($"Ending encounter: {openEncounter.Id}");
            openEncounter.Ended = openEncounter.Updated;
            UpdateEncounter(openEncounter);
            PlayerEncounterService.EndPlayerEncounters(openEncounter.Id);
        }
    }

    public static Encounter? GetEncounter(int encounter_id)
    {
        return RepositoryContext.EncounterRepository.GetEncounter(encounter_id);
    }

    public static List<CharacterEncounterRow> GetCharacterDutyRows()
    {
        return RepositoryContext.EncounterRepository.GetCharacterEncounterRows()
            .Where(r => LocationTypeExtension.IsDutyTerritory((uint)r.territory_type_id))
            .ToList();
    }

    public static Dictionary<ulong, int> GetDutyCountsByCharacter()
    {
        var raidCounts = RepositoryContext.EncounterEventRepository.GetEventCountsByCharacter(EncounterEventType.FieldOpRaid);
        return GetCharacterDutyRows()
            .Select(r => (ContentId: (ulong)r.content_id, Count: r.count))
            .Concat(raidCounts.Select(r => (ContentId: r.Key, Count: r.Value)))
            .GroupBy(r => r.ContentId)
            .ToDictionary(g => g.Key, g => g.Sum(r => r.Count));
    }

    public static List<Encounter> GetEncountersForCharacter(ulong content_id)
    {
        return RepositoryContext.EncounterRepository.GetEncountersForCharacter(content_id);
    }

    public static void CreateEncounter(Encounter new_encounter)
    {
        RepositoryContext.EncounterRepository.CreateEncounter(new_encounter);
    }

    public static int GetEncountersCount()
    {
        return RepositoryContext.EncounterRepository.GetAllEncounters()?.Count ?? 0;
    }

    public int GetEncountersForDeletionCount()
    {
        return this.GetEncountersForDeletion().Count;
    }

    public int GetPlayersForDeletionCount()
    {
        if (ServiceContext.ConfigService.GetConfig().EncounterDataActionOptions.DeletePlayersLeftWithoutEncounters)
        {
            return PlayersLeftWithout(this.GetEncountersForDeletion().Select(e => e.Id)
                                                                     .ToList()).Count;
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

    public void Dispose()
    {
        this.EndCurrentEncounter();
    }

    public Encounter? GetCurrentEncounter()
    {
        this.CurrentEncounterSnapshot = this.CurrentEncounter;
        return this.CurrentEncounterSnapshot;
    }

    public void StartCurrentEncounter(Territory entered_territory)
    {
        Plugin.PluginLog.Verbose($"Entering EncounterService.StartCurrentEncounter(): {entered_territory.TerritoryId}");
        if (entered_territory.LocationType == LocationType.Overworld)
        {
            this.WasElsewhere = true;

            lock (this.VisitLock)
            {
                this.PendingVisitTerritory = entered_territory;
                this.CurrentVisitPlace = null;
                this.CurrentEncounter = null;
            }

            return;
        }

        Interactions.Close();
        var isFieldOp = DutyCategories.IsFieldOpVisit(entered_territory.TerritoryId);
        var recordsDeaths = entered_territory.LocationType.IsDuty() &&
                            DutyCategories.HasDeaths(DutyCategories.Of(entered_territory.TerritoryId));
        this.CurrentEncounter = (this.WasElsewhere ? null : ResumeEncounter(entered_territory)) ?? CreateCurrentEncounter(entered_territory.TerritoryId, recordsDeaths, entered_territory.LocationType.IsDuty() ? RouletteQueue.ReadForDuty() : null);
        this.WasElsewhere = false;
        if (this.CurrentEncounter == null)
        {
            Plugin.PluginLog.Warning("Failed to start encounter.");
            return;
        }

        ApplyTracking(this.CurrentEncounter, entered_territory);
        this.CurrentEncounter.IsFieldOp = isFieldOp;
        this.CurrentEncounter.IsDeepDungeon = DeepDungeonSets.IsSet(entered_territory.TerritoryId);
        this.CurrentEncounter.RecordsDeaths = recordsDeaths;
    }

    public void SyncVisit(VisitFrame? frame)
    {
        if (frame == null)
        {
            return;
        }

        lock (this.VisitLock)
        {
            if (this.PendingVisitTerritory != null)
            {
                this.PendingVisitTerritory = null;
                this.StartVisit(frame.Place);
            }
            else if (this.CurrentVisitPlace is { } place &&
                     this.CurrentEncounter is { } visit &&
                     (place != frame.Place ||
                      (visit.SaveEncounter != SavesVisit(place))))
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
        if (!Sheets.TerritoryLookup.TryGetValue(place.TerritoryId, out var visitTerritory))
        {
            return;
        }

        var continued = this.ContinueVisit(place);
        this.CurrentEncounter = continued ?? CreateVisit(place);
        if (this.CurrentEncounter == null)
        {
            return;
        }

        ApplyTracking(this.CurrentEncounter, visitTerritory);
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

    private static bool IsSamePlace(Encounter earlier_visit, VisitPlace place)
    {
        return earlier_visit.IsZoneVisit &&
               earlier_visit.TerritoryTypeId == place.TerritoryId &&
               earlier_visit.Ward == place.Ward &&
               earlier_visit.WorldId == place.WorldId;
    }

    private static bool IsWithinResumeWindow(Encounter earlier_visit)
    {
        return earlier_visit.Ended != 0 &&
               DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - earlier_visit.Ended <= ResumeWindowMilliseconds;
    }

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
            OverworldAreas.Cities => place.Ward != null ||
                                     ZoneVisitPlaces.IsCity(place.TerritoryId),
            _ => true,
        };
    }

    private static Encounter? CreateVisit(VisitPlace place)
    {
        var isSaved = SavesVisit(place);
        if (isSaved)
        {
            ServiceContext.TagService.GetOrCreateDefaultTag(TagType.Area, place.TerritoryId);
        }

        CreateEncounter(new Encounter { TerritoryTypeId = place.TerritoryId, Wipes = 0, IsZoneVisit = isSaved, Ward = place.Ward, WorldId = place.WorldId, SessionStarted = SessionClock.Current() });
        return RepositoryContext.EncounterRepository.GetOpenEncounter();
    }

    private static void ApplyTracking(Encounter started_encounter, Territory entered_territory)
    {
        if (DutyCategories.IsFieldOpVisit(entered_territory.TerritoryId))
        {
            var tracksFieldOps = FieldOpConfig.Tracking != FieldOpTracking.DontTrack;
            ApplyTracking(started_encounter, tracksFieldOps, tracksFieldOps, FieldOpConfig.DefaultGroupIds, GroupSource.FieldOpsDefault);
            return;
        }

        if (DutyCategories.Of(entered_territory.TerritoryId) == DutyCategory.PvP)
        {
            var pvp = PvpSettings.ForTerritory(entered_territory.TerritoryId);
            ApplyTracking(started_encounter, pvp.SavesPlayers, pvp.SavesPlayers, pvp.DefaultGroupIds, pvp.DefaultGroupSource);
            return;
        }

        var settings = DutySettings.For(entered_territory);
        ApplyTracking(started_encounter, settings.AddEncounters, settings.AddPlayers, settings.DefaultGroupIds, settings.DefaultGroupSource);
    }

    private static void ApplyTracking(Encounter started_encounter, bool save_encounter, bool save_players, IEnumerable<int> default_group_ids, GroupSource default_group_source)
    {
        started_encounter.SaveEncounter = save_encounter;
        started_encounter.SavePlayers = save_players;
        started_encounter.DefaultCategoryIds = default_group_ids.ToList();
        started_encounter.DefaultGroupSource = default_group_source;
    }

    private static Encounter? CreateCurrentEncounter(uint territory_id, bool records_deaths, QueuedRoulette? roulette)
    {
        CreateEncounter(new Encounter { TerritoryTypeId = territory_id, Wipes = 0, YourDeaths = records_deaths ? 0 : null, SessionStarted = SessionClock.Current(), RouletteId = roulette?.RouletteId });
        var newEncounter = RepositoryContext.EncounterRepository.GetOpenEncounter();
        if (newEncounter != null && roulette != null)
        {
            newEncounter.QueuedWithContentIds = roulette.PartyContentIds;
        }

        return newEncounter;
    }

    private static Encounter? ResumeEncounter(Territory entered_territory)
    {
        if (!entered_territory.LocationType.IsDuty() ||
            RepositoryContext.EncounterRepository.GetLatestEncounter() is not { } latest ||
            !IsResumable(latest, entered_territory.TerritoryId))
        {
            return null;
        }

        latest.Ended = 0;
        latest.WasResumed = true;
        UpdateEncounter(latest);
        Plugin.PluginLog.Information($"[Tracking] Resumed encounter {latest.Id} in territory {entered_territory.TerritoryId} after a reload or disconnect.");
        return latest;
    }

    private static bool IsResumable(Encounter latest, uint territory_id)
    {
        return latest.Ended != 0 &&
               DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - latest.Ended <= ResumeWindowMilliseconds &&
               DeepDungeonSets.DutyTerritory(latest.TerritoryTypeId) == DeepDungeonSets.DutyTerritory(territory_id);
    }

    public void FoldInto(int run_encounter_id)
    {
        if (this.CurrentEncounter is not { } current ||
            current.Id == run_encounter_id ||
            GetEncounter(run_encounter_id) is not { } run)
        {
            return;
        }

        var replacedIds = EncounterFold.Move(current.Id, run_encounter_id);
        run.Ended = 0;
        EncounterFold.AddYourDetails(current, run);
        UpdateEncounter(run);

        run.SaveEncounter = current.SaveEncounter;
        run.SavePlayers = current.SavePlayers;
        run.RecordsDeaths = current.RecordsDeaths;
        run.QueuedWithContentIds = current.QueuedWithContentIds;
        run.IsFieldOp = current.IsFieldOp;
        run.IsDeepDungeon = current.IsDeepDungeon;
        run.DefaultCategoryIds = current.DefaultCategoryIds;
        run.DefaultGroupSource = current.DefaultGroupSource;

        this.CurrentEncounter = run;
        ServiceContext.PlayerCacheService.ReplaceOpenPlayerEncounters(replacedIds);
    }

    public void AddYourDeath()
    {
        var currentEncounter = this.CurrentEncounter;
        if (currentEncounter is not { RecordsDeaths: true })
        {
            return;
        }

        currentEncounter.YourDeaths = (currentEncounter.YourDeaths ?? 0) + 1;
        UpdateEncounter(currentEncounter);
    }

    public void RecordWipe()
    {
        var currentEncounter = this.CurrentEncounter;
        if (currentEncounter == null)
        {
            return;
        }

        currentEncounter.Wipes = (currentEncounter.Wipes ?? 0) + 1;
        UpdateEncounter(currentEncounter);
    }

    public void CompleteCurrentEncounter()
    {
        if (this.IsMidRunFloorSet)
        {
            LogClear($"Floor set completed in encounter {this.CurrentEncounter!.Id}; the run is cleared on its final set.");
            return;
        }

        if (this.CurrentEncounter is { SaveEncounter: true, IsCompleted: false } currentEncounter)
        {
            currentEncounter.IsCompleted = true;
            if (DutyCategories.AllowsMarkers(currentEncounter.TerritoryTypeId))
            {
                PlayerEncounterService.MarkLeftEarly(currentEncounter.Id);
            }

            PlayerEncounterService.EndPlayerEncounters(currentEncounter.Id);
        }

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

        if (!Sheets.TerritoryLookup.TryGetValue(this.CurrentEncounter.TerritoryTypeId, out var clearedTerritory))
        {
            LogClear($"Duty completed; territory {this.CurrentEncounter.TerritoryTypeId} is not in the location sheet, so nothing was recorded.");
            return;
        }

        if (!RecordsClears(clearedTerritory))
        {
            LogClear($"Duty completed; territory {this.CurrentEncounter.TerritoryTypeId} is a kind of duty without clears.");
            return;
        }

        this.CurrentEncounter.Cleared = true;
        UpdateEncounter(this.CurrentEncounter);
        ClearRewards.Apply(this.CurrentEncounter);
        LogClear($"Marked encounter {this.CurrentEncounter.Id} (territory {this.CurrentEncounter.TerritoryTypeId}, {clearedTerritory.LocationType}) as cleared.");
    }

    public void LeaveCurrentEncounter()
    {
        if (this.CurrentEncounter is { SaveEncounter: true, IsCompleted: false } currentEncounter &&
            LocationTypeExtension.IsDutyTerritory(currentEncounter.TerritoryTypeId) &&
            DutyCategories.AllowsFirstToLeave(currentEncounter.TerritoryTypeId))
        {
            PlayerEncounterService.MarkFirstToLeave(currentEncounter.Id);
        }

        this.EndCurrentEncounter();
    }

    public void RecordYourCharacter(ulong content_id)
    {
        var currentEncounter = this.CurrentEncounter;
        if (content_id == 0 ||
            currentEncounter is not { SaveEncounter: true } ||
            currentEncounter.YourContentId != null)
        {
            return;
        }

        currentEncounter.YourContentId = content_id;
        UpdateEncounter(currentEncounter);
    }

    public void RecordYourJob(uint job_id)
    {
        var currentEncounter = this.CurrentEncounter;
        if (job_id == 0 ||
            currentEncounter is not { SaveEncounter: true } ||
            currentEncounter.YourJobIds.Contains(job_id))
        {
            return;
        }

        currentEncounter.YourJobIds.Add(job_id);
        UpdateEncounter(currentEncounter);
    }

    public void RecordYourJobPair(JobPair pair)
    {
        var currentEncounter = this.CurrentEncounter;
        if (currentEncounter is not { SaveEncounter: true } ||
            currentEncounter.YourJobPairs.Contains(pair))
        {
            return;
        }

        currentEncounter.YourJobPairs.Add(pair);
        UpdateEncounter(currentEncounter);
        PhantomJobs.EnsureTag(pair.PhantomJobId);
    }

    public void RecordPartyFinder(PartyFinderListing? listing)
    {
        var currentEncounter = this.CurrentEncounter;
        if (listing == null ||
            currentEncounter is not { SaveEncounter: true } ||
            !listing.IsFor(currentEncounter.TerritoryTypeId))
        {
            return;
        }

        if (currentEncounter.PartyFinderMessage == null)
        {
            currentEncounter.PartyFinderMessage = listing.Message;
            currentEncounter.PartyFinderObjective = listing.Objective;
            currentEncounter.PartyFinderTags = (int)listing.Tags;
            currentEncounter.PartyFinderListingId = (long)listing.ListingId;
            UpdateEncounter(currentEncounter);
            Plugin.PluginLog.Information($"[PartyFinder] Saved listing {listing.ListingId} on encounter {currentEncounter.Id}.");
        }

        if (this.MarkedLeaderEncounterId != currentEncounter.Id &&
            PlayerEncounterService.MarkPartyFinderLeader(currentEncounter, listing.LeaderContentId))
        {
            this.MarkedLeaderEncounterId = currentEncounter.Id;
            Plugin.PluginLog.Information($"[PartyFinder] Marked the leader of listing {listing.ListingId} on encounter {currentEncounter.Id}.");
        }
    }

    private static bool RecordsClears(Territory cleared_territory)
    {
        return cleared_territory.LocationType.IsDuty() &&
               DutyCategories.HasClears(cleared_territory.TerritoryId);
    }

    private static void LogClear(string message)
    {
        Plugin.PluginLog.Information($"[Clears] {message}");
    }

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
        var encounterIds = encounters.Select(e => e.Id)
                                     .ToList();
        var deletesPlayers = ServiceContext.ConfigService.GetConfig().EncounterDataActionOptions.DeletePlayersLeftWithoutEncounters;
        var leftIds = deletesPlayers ? PlayersLeftWithout(encounterIds) : [];

        for (var i = 0; i < encounterIds.Count; i += MaxBatchSize)
        {
            var currentBatch = encounterIds.Skip(i)
                                           .Take(MaxBatchSize)
                                           .ToList();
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
                !(options.KeepEncountersFromLast90Days &&
                  currentTimeUnix - encounter.Created <= NinetyDaysInMilliseconds);

            if (shouldDelete)
            {
                encountersForDeletion.Add(encounter);
            }
        }

        if (this.CurrentEncounter != null && encountersForDeletion.Any(e => e.Id == this.CurrentEncounter?.Id))
        {
            encountersForDeletion.Remove(this.CurrentEncounter);
        }

        return encountersForDeletion;
    }

    #endregion
}
