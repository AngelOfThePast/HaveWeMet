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

    #endregion

    #region Properties

    private int MarkedLeaderEncounterId { get; set; }
    private object VisitLock { get; } = new();
    private Territory? PendingVisitTerritory { get; set; }
    private VisitPlace? CurrentVisitPlace { get; set; }
    private VisitPlace? LastVisitPlace { get; set; }
    private int LastVisitId { get; set; }
    private bool WasElsewhere { get; set; }

    public VisitPlace? LastPlace => this.LastVisitPlace;

    public Vector2? VisitDoor { get; private set; }

    public uint VisitDoorMap { get; private set; }

    public Encounter? CurrentEncounter { get; private set; }

    private bool IsMidRunFloorSet => this.CurrentEncounter?.IsDeepDungeon == true && !DeepDungeonSets.IsFinalSet(CurrentPlace.TerritoryId);

    private Encounter? SavedEncounter => this.CurrentEncounter?.SaveEncounter == true ? this.CurrentEncounter : null;

    private static FieldOpTrackingConfig FieldOpConfig => ServiceContext.ConfigService.GetConfig().FieldOps;

    #endregion

    #region Start and Stop

    public void Dispose() => this.EndCurrentEncounter();

    #endregion

    #region Get

    public static Encounter? GetEncounter(int encounter_id) => RepositoryContext.EncounterRepository.GetEncounter(encounter_id);

    public static Dictionary<ulong, int> GetDutyCountsByCharacter()
    {
        var raidCounts = RepositoryContext.EncounterEventRepository.GetEventCountsByCharacter(EncounterEventType.FieldOpRaid);
        return GetCharacterDuties().Select(r => (ContentId: (ulong)r.content_id, Count: r.count))
                                   .Concat(raidCounts.Select(r => (ContentId: r.Key, Count: r.Value)))
                                   .GroupBy(r => r.ContentId)
                                   .ToDictionary(g => g.Key, g => g.Sum(r => r.Count));
    }

    public static List<CharacterEncounterDTO> GetCharacterDuties()
    {
        return RepositoryContext.EncounterRepository.GetCharacterEncounters().Where(r => LocationTypeExtensions.IsDutyTerritory((uint)r.territory_type_id))
                                                                             .ToList();
    }

    public static List<Encounter> GetEncountersForCharacter(ulong content_id) => RepositoryContext.EncounterRepository.GetEncountersForCharacter(content_id);

    public static int GetEncountersCount() => RepositoryContext.EncounterRepository.GetAllEncounters().Count;

    public int GetEncountersForDeletionCount() => this.GetEncountersForDeletion().Count;

    public int GetPlayersForDeletionCount()
    {
        if (!ServiceContext.ConfigService.GetConfig().EncounterDataActionOptions.DeletePlayersLeftWithoutEncounters)
        {
            return 0;
        }

        var encounterIds = this.GetEncountersForDeletion().Select(e => e.Id)
                                                          .ToList();
        return PlayersLeftWithout(encounterIds).Count;
    }

    #endregion

    #region Add

    public void StartCurrentEncounter(Territory entered_territory)
    {
        if (entered_territory.LocationType == LocationType.Overworld)
        {
            this.WaitForVisit(entered_territory);
        }
        else
        {
            Interactions.Close();
            this.StartDuty(entered_territory);
        }
    }

    private void WaitForVisit(Territory entered_territory)
    {
        this.WasElsewhere = true;
        lock (this.VisitLock)
        {
            this.PendingVisitTerritory = entered_territory;
            this.CurrentVisitPlace = null;
            this.CurrentEncounter = null;
        }
    }

    private void StartDuty(Territory entered_territory)
    {
        var isDuty = entered_territory.LocationType.IsDuty();
        var recordsDeaths = isDuty && DutyCategories.HasDeaths(DutyCategories.Of(entered_territory.TerritoryId));
        var resumed = this.WasElsewhere ? null : ResumeEncounter(entered_territory);
        this.CurrentEncounter = resumed ?? CreateCurrentEncounter(entered_territory.TerritoryId, recordsDeaths, isDuty ? RouletteQueue.ReadForDuty() : null);
        this.WasElsewhere = false;
        if (this.CurrentEncounter == null)
        {
            Plugin.PluginLog.Warning("Failed to start encounter.");
            return;
        }

        ApplyTracking(this.CurrentEncounter, entered_territory);
        this.CurrentEncounter.IsFieldOp = DutyCategories.IsFieldOpVisit(entered_territory.TerritoryId);
        this.CurrentEncounter.IsDeepDungeon = DeepDungeonSets.IsSet(entered_territory.TerritoryId);
        this.CurrentEncounter.RecordsDeaths = recordsDeaths;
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

    public static void CreateEncounter(Encounter new_encounter) => RepositoryContext.EncounterRepository.CreateEncounter(new_encounter);

    private static Encounter? ResumeEncounter(Territory entered_territory)
    {
        var latest = entered_territory.LocationType.IsDuty() ? RepositoryContext.EncounterRepository.GetLatestEncounter() : null;
        if (latest == null || !IsResumable(latest, entered_territory.TerritoryId))
        {
            return null;
        }

        latest.Ended = 0;
        latest.WasResumed = true;
        latest.IsCompleted = latest.Cleared;
        UpdateEncounter(latest);
        Plugin.PluginLog.Information($"[Tracking] Resumed encounter {latest.Id} in territory {entered_territory.TerritoryId} after a reload or disconnect.");
        return latest;
    }

    private static bool IsResumable(Encounter latest, uint territory_id)
    {
        return IsWithinResumeWindow(latest) && DeepDungeonSets.DutyTerritory(latest.TerritoryTypeId) == DeepDungeonSets.DutyTerritory(territory_id);
    }

    public void AddYourDeath()
    {
        if (this.CurrentEncounter?.RecordsDeaths == true)
        {
            this.CurrentEncounter.YourDeaths = (this.CurrentEncounter.YourDeaths ?? 0) + 1;
            UpdateEncounter(this.CurrentEncounter);
        }
    }

    public void RecordWipe()
    {
        if (this.CurrentEncounter != null)
        {
            this.CurrentEncounter.Wipes = (this.CurrentEncounter.Wipes ?? 0) + 1;
            UpdateEncounter(this.CurrentEncounter);
        }
    }

    public void RecordYourCharacter(ulong content_id)
    {
        var savedEncounter = this.SavedEncounter;
        if (content_id != 0 && savedEncounter != null && savedEncounter.YourContentId == null)
        {
            savedEncounter.YourContentId = content_id;
            UpdateEncounter(savedEncounter);
        }
    }

    public void RecordYourJob(uint job_id)
    {
        var savedEncounter = this.SavedEncounter;
        if (job_id != 0 && savedEncounter != null && !savedEncounter.YourJobIds.Contains(job_id))
        {
            savedEncounter.YourJobIds.Add(job_id);
            UpdateEncounter(savedEncounter);
        }
    }

    public void RecordYourJobPair(JobPair pair)
    {
        var savedEncounter = this.SavedEncounter;
        if (savedEncounter != null && !savedEncounter.YourJobPairs.Contains(pair))
        {
            savedEncounter.YourJobPairs.Add(pair);
            UpdateEncounter(savedEncounter);
            PhantomJobs.EnsureTag(pair.PhantomJobId);
        }
    }

    public void RecordPartyFinder(PartyFinderListing? listing)
    {
        var currentEncounter = this.SavedEncounter;
        if (listing == null || currentEncounter == null || !listing.IsFor(currentEncounter.TerritoryTypeId))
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

        if (this.MarkedLeaderEncounterId != currentEncounter.Id && PlayerEncounterService.MarkPartyFinderLeader(currentEncounter, listing.LeaderContentId))
        {
            this.MarkedLeaderEncounterId = currentEncounter.Id;
            Plugin.PluginLog.Information($"[PartyFinder] Marked the leader of listing {listing.ListingId} on encounter {currentEncounter.Id}.");
        }
    }

    #endregion

    #region Update

    public static void EnsureNoOpenEncounters()
    {
        foreach (var openEncounter in RepositoryContext.EncounterRepository.GetAllOpenEncounters())
        {
            Plugin.PluginLog.Verbose($"Ending encounter: {openEncounter.Id}");
            openEncounter.Ended = PlayerEncounterService.LastRecordedAt(openEncounter);
            UpdateEncounter(openEncounter);
            PlayerEncounterService.EndPlayerEncounters(openEncounter.Id, openEncounter.Ended);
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
            if (this.PendingVisitTerritory != null)
            {
                this.PendingVisitTerritory = null;
                this.StartVisit(frame.Place);
            }
            else if (this.HasVisitChanged(frame.Place))
            {
                this.EndCurrentEncounter();
                this.StartVisit(frame.Place);
            }

            if (!frame.IsInside && this.CurrentVisitPlace == frame.Place)
            {
                this.VisitDoor = new Vector2(frame.YourPosition.X, frame.YourPosition.Z);
                this.VisitDoorMap = CurrentPlace.MapId;
            }
        }
    }

    private bool HasVisitChanged(VisitPlace place)
    {
        var hasVisit = this.CurrentVisitPlace != null && this.CurrentEncounter != null;
        return hasVisit && (this.CurrentVisitPlace != place || this.CurrentEncounter!.SaveEncounter != SavesVisit(place));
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
        ApplyTracking(this.CurrentEncounter, saves, saves, this.CurrentEncounter.DefaultGroupIds, this.CurrentEncounter.DefaultGroupSource);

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
        Plugin.PluginLog.Information($"[Visits] {(continued == null ? "Started" : "Continued")} visit {this.CurrentEncounter.Id} to territory {place.TerritoryId}{(place.Ward == null ? string.Empty : $" ward {place.Ward}")} on world {place.WorldId}.");
    }

    private Encounter? ContinueVisit(VisitPlace place)
    {
        var lastId = this.LastVisitPlace == place ? this.LastVisitId : 0;
        var lastEncounter = lastId != 0 ? GetEncounter(lastId) : RepositoryContext.EncounterRepository.GetLatestEncounter();
        if (lastEncounter == null || !IsSamePlace(lastEncounter, place) || (lastId == 0 && !IsWithinResumeWindow(lastEncounter)))
        {
            return null;
        }

        lastEncounter.Ended = 0;
        UpdateEncounter(lastEncounter);
        return lastEncounter;
    }

    private static bool IsSamePlace(Encounter earlier_visit, VisitPlace place)
    {
        return earlier_visit.IsZoneVisit &&
               earlier_visit.TerritoryTypeId == place.TerritoryId &&
               earlier_visit.Ward == place.Ward &&
               earlier_visit.WorldId == place.WorldId;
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

    public void ForgetVisit()
    {
        lock (this.VisitLock)
        {
            this.LastVisitPlace = null;
            this.LastVisitId = 0;
            this.VisitDoor = null;
        }
    }

    public void FoldInto(int run_encounter_id)
    {
        var current = this.CurrentEncounter;
        var run = GetEncounter(run_encounter_id);
        if (current == null || run == null || current.Id == run_encounter_id)
        {
            return;
        }

        var replacedIds = EncounterMerger.Move(current.Id, run_encounter_id);
        run.Ended = 0;
        EncounterMerger.AddYourDetails(current, run);
        UpdateEncounter(run);

        run.SaveEncounter = current.SaveEncounter;
        run.SavePlayers = current.SavePlayers;
        run.RecordsDeaths = current.RecordsDeaths;
        run.QueuedWithContentIds = current.QueuedWithContentIds;
        run.IsFieldOp = current.IsFieldOp;
        run.IsDeepDungeon = current.IsDeepDungeon;
        run.DefaultGroupIds = current.DefaultGroupIds;
        run.DefaultGroupSource = current.DefaultGroupSource;

        this.CurrentEncounter = run;
        ServiceContext.PlayerCacheService.ReplaceOpenPlayerEncounters(replacedIds);
    }

    public void CompleteCurrentEncounter()
    {
        if (this.IsMidRunFloorSet)
        {
            LogClear($"Floor set completed in encounter {this.CurrentEncounter!.Id}; the run is cleared on its final set.");
            return;
        }

        if (this.CurrentEncounter == null)
        {
            LogClear("Duty completed, but there is no current encounter, so nothing was recorded.");
            return;
        }

        if (this.SavedEncounter?.IsCompleted == false)
        {
            CompletePlayers(this.SavedEncounter);
        }

        MarkCleared(this.CurrentEncounter);
    }

    private static void CompletePlayers(Encounter completed_encounter)
    {
        completed_encounter.IsCompleted = true;
        if (DutyCategories.AllowsMarkers(completed_encounter.TerritoryTypeId))
        {
            PlayerEncounterService.MarkLeftEarly(completed_encounter.Id);
        }

        PlayerEncounterService.EndPlayerEncounters(completed_encounter.Id, Clock.Now);
    }

    private static void MarkCleared(Encounter completed_encounter)
    {
        var territoryId = completed_encounter.TerritoryTypeId;
        var clearedTerritory = Sheets.TerritoryLookup.GetValueOrDefault(territoryId);
        if (completed_encounter.Cleared)
        {
            LogClear($"Duty completed; encounter {completed_encounter.Id} was already marked as cleared.");
        }
        else if (clearedTerritory == null)
        {
            LogClear($"Duty completed; territory {territoryId} is not in the location sheet, so nothing was recorded.");
        }
        else if (!clearedTerritory.LocationType.IsDuty() || !DutyCategories.HasClears(territoryId))
        {
            LogClear($"Duty completed; territory {territoryId} is a kind of duty without clears.");
        }
        else
        {
            completed_encounter.Cleared = true;
            UpdateEncounter(completed_encounter);
            ClearRewards.Apply(completed_encounter);
            LogClear($"Marked encounter {completed_encounter.Id} (territory {territoryId}, {clearedTerritory.LocationType}) as cleared.");
        }
    }

    private static void LogClear(string message) => Plugin.PluginLog.Information($"[Clears] {message}");

    public void LeaveCurrentEncounter()
    {
        var left = this.SavedEncounter;
        if (left?.IsCompleted == false && LocationTypeExtensions.IsDutyTerritory(left.TerritoryTypeId) && DutyCategories.AllowsFirstToLeave(left.TerritoryTypeId))
        {
            PlayerEncounterService.MarkFirstToLeave(left.Id);
        }

        this.EndCurrentEncounter();
    }

    public void EndCurrentEncounter()
    {
        if (this.CurrentEncounter == null)
        {
            if (LocalPlayerReader.IsLoggedIn && this.PendingVisitTerritory == null)
            {
                Plugin.PluginLog.Warning("Failed to end encounter.");
            }

            return;
        }

        var endedId = this.CurrentEncounter.Id;
        lock (this.VisitLock)
        {
            if (this.CurrentEncounter == null)
            {
                return;
            }

            this.CurrentEncounter.Ended = Clock.Now;
            UpdateEncounter(this.CurrentEncounter);
            PlayerEncounterService.EndPlayerEncounters(this.CurrentEncounter.Id, this.CurrentEncounter.Ended);
            var wasVisit = this.CurrentEncounter.IsZoneVisit;
            this.CurrentEncounter = null;
            if (wasVisit)
            {
                DeleteEmptyVisits();
            }
        }

        SafeAction.Run(() => RunGroups.Changed(endedId), "Failed to count a run group again.");
    }

    public static void UpdateEncounter(Encounter changed_encounter) => RepositoryContext.EncounterRepository.UpdateEncounter(changed_encounter);

    #endregion

    #region Delete

    public static void DeleteEmptyVisits()
    {
        var emptyIds = ServiceContext.ConfigService.GetConfig().SaveEmptyZones ? [] : RepositoryContext.EncounterRepository.GetEmptyZoneVisitIds();
        if (emptyIds.Count > 0 && RepositoryContext.EncounterRepository.DeleteEncountersWithRelations(emptyIds))
        {
            Plugin.PluginLog.Information($"[Visits] Deleted {emptyIds.Count} zone visits with no passersby.");
        }
    }

    public bool DeleteEncounters()
    {
        var encounterIds = this.GetEncountersForDeletion().Select(e => e.Id)
                                                          .ToList();
        var deletesPlayers = ServiceContext.ConfigService.GetConfig().EncounterDataActionOptions.DeletePlayersLeftWithoutEncounters;
        var leftIds = deletesPlayers ? PlayersLeftWithout(encounterIds) : [];

        var areDeleted = encounterIds.Chunk(MaxBatchSize)
                                     .All(b => RepositoryContext.EncounterRepository.DeleteEncountersWithRelations(b.ToList()));
        if (areDeleted && deletesPlayers)
        {
            areDeleted = leftIds.Chunk(MaxBatchSize)
                                .All(b => RepositoryContext.PlayerRepository.DeletePlayersWithRelations(b.ToList()));
            Plugin.PluginLog.Information($"[Data] Deleted {leftIds.Count} players left without encounters.");
        }

        RepositoryContext.CleanUpAfterDeleting();
        ServiceContext.PlayerDataService.RefreshAllPlayers();
        return areDeleted;
    }

    #endregion

    #region Helpers

    private static List<int> PlayersLeftWithout(List<int> encounter_ids)
    {
        var deletedIds = encounter_ids.ToHashSet();
        var leftIds = RepositoryContext.EncounterRepository.GetEncounterIdsByPlayer()
                                                           .Where(p => p.Value.All(deletedIds.Contains))
                                                           .Select(p => p.Key)
                                                           .ToList();
        return RepositoryContext.PlayerRepository.GetUnprotectedPlayers(leftIds);
    }

    private static bool IsWithinResumeWindow(Encounter earlier_encounter)
    {
        return earlier_encounter.Ended != 0 && Clock.Now - earlier_encounter.Ended <= ResumeWindowMilliseconds;
    }

    private static void ApplyTracking(Encounter started_encounter, Territory entered_territory)
    {
        if (DutyCategories.IsFieldOpVisit(entered_territory.TerritoryId))
        {
            var tracksFieldOps = FieldOpConfig.Tracking != FieldOpTracking.DontTrack;
            ApplyTracking(started_encounter, tracksFieldOps, tracksFieldOps, FieldOpConfig.DefaultGroupIds, GroupSource.FieldOpsDefault);
        }
        else if (DutyCategories.Of(entered_territory.TerritoryId) == DutyCategory.PvP)
        {
            var pvpSettings = PvpSettings.ForTerritory(entered_territory.TerritoryId);
            ApplyTracking(started_encounter, pvpSettings.SavesPlayers, pvpSettings.SavesPlayers, pvpSettings.DefaultGroupIds, pvpSettings.DefaultGroupSource);
        }
        else
        {
            var dutySettings = DutySettings.For(entered_territory);
            ApplyTracking(started_encounter, dutySettings.AddEncounters, dutySettings.AddPlayers, dutySettings.DefaultGroupIds, dutySettings.DefaultGroupSource);
        }
    }

    private static void ApplyTracking(Encounter started_encounter, bool save_encounter, bool save_players, IEnumerable<int> default_group_ids, GroupSource default_group_source)
    {
        started_encounter.SaveEncounter = save_encounter;
        started_encounter.SavePlayers = save_players;
        started_encounter.DefaultGroupIds = default_group_ids.ToList();
        started_encounter.DefaultGroupSource = default_group_source;
    }

    private List<Encounter> GetEncountersForDeletion()
    {
        var options = ServiceContext.ConfigService.GetConfig().EncounterDataActionOptions;
        var keptSince = options.KeepEncountersFromLast90Days ? Clock.Now - NinetyDaysInMilliseconds : long.MaxValue;
        var allEncounters = RepositoryContext.EncounterRepository.GetAllEncounters();
        return allEncounters.Where(e => e.Id != this.CurrentEncounter?.Id && e.Created < keptSince && options.DeleteCategories.Contains(DutyCategories.OfEncounter(e)))
                            .ToList();
    }

    #endregion
}
