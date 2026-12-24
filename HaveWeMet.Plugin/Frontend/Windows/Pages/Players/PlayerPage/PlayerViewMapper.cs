using System;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public static class PlayerViewMapper
{
    #region Fields

    private const char MaleSymbol = '\u2642';
    private const char FemaleSymbol = '\u2640';

    #endregion

    #region Answers

    public static PlayerView MapPlayer(Player shown_player)
    {
        var hasMet = TimesSeen.HasMet(shown_player);
        var playerView = new PlayerView
        {
            Id = shown_player.Id,
            IsYourCharacter = shown_player.IsYourCharacter,
            Name = shown_player.Name,
            PrimaryGroupId = shown_player.PrimaryGroupId,
            PlayerConfig = shown_player.PlayerConfig,
            HomeWorld = GetHomeWorld(shown_player.WorldId),
            FreeCompany = GetFreeCompany(shown_player.FreeCompany),
            Appearance = GetAppearance(shown_player.Customize),
            FirstSeen = hasMet && shown_player.FirstSeen != 0 ? shown_player.FirstSeen.ToTimeAgo() : Language.NotAvailable,
            LastSeen = hasMet && shown_player.LastSeen != 0 ? shown_player.LastSeen.ToTimeAgo() : Language.NotAvailable,
            LastLocation = GetLastLocation(shown_player.LastTerritoryType),
            LastLocationNote = LastLocationNote(shown_player),
            SeenCount = shown_player.SeenCount != 0 ? $"{TimesSeen.Meetings(shown_player)}x" : Language.NotAvailable,
            OverworldSeenCount = shown_player.OverworldSeenCount != 0 ? $"{shown_player.OverworldSeenCount}x" : string.Empty,
            Notes = shown_player.Notes,
            PreviousNames = PlayerHistoryService.GetPreviousNames(shown_player.Id, shown_player.Name),
            PreviousWorlds = PlayerHistoryService.GetPreviousWorlds(shown_player.Id, GetHomeWorld(shown_player.WorldId)),
            TagVisibilities = new Dictionary<int, TagVisibility>(shown_player.TagVisibilities),
        };

        var tagsByAssigned = ServiceContext.TagService.GetAllTags()
                                                      .ToLookup(t => shown_player.AssignedTags.Any(a => a.Id == t.Id));
        playerView.AssignedTags = tagsByAssigned[true].ToList();
        playerView.UnassignedTags = tagsByAssigned[false].ToList();

        AddGroups(shown_player, playerView);
        if (shown_player.IsYourCharacter)
        {
            AddCharacterEncounters(shown_player, playerView);
        }
        else
        {
            playerView.Marks = MarkRuleMatcher.MarksAnywhere(shown_player);
            AddPlayerEncounters(shown_player, playerView);
        }

        MarkGoatRuns(playerView);

        return playerView;
    }

    private static string GetHomeWorld(uint world_id)
    {
        var worldName = Sheets.GetWorldNameById(world_id);
        return string.IsNullOrEmpty(worldName) ? Language.NotAvailable : worldName;
    }

    private static string GetFreeCompany(KeyValuePair<FreeCompanyState, string> free_company)
    {
        return free_company.Key switch
        {
            FreeCompanyState.InFC => free_company.Value,
            FreeCompanyState.NotInFC => Language.None,
            _ => Language.NotAvailable,
        };
    }

    private static string GetAppearance(byte[]? customize_data)
    {
        if (customize_data == null || customize_data.Length == 0)
        {
            return Language.NotAvailable;
        }

        var savedAppearance = CharacterAppearance.Read(customize_data);
        if (!Sheets.RaceLookup.TryGetValue(savedAppearance.Race, out var race))
        {
            return Language.NotAvailable;
        }

        return savedAppearance.Gender switch
        {
            0 => $"{race.MasculineName} {MaleSymbol}",
            1 => $"{race.FeminineName} {FemaleSymbol}",
            _ => Language.NotAvailable,
        };
    }

    public static string GetLastLocation(uint last_territory_type)
    {
        var locationName = Sheets.TerritoryLookup.GetValueOrDefault(last_territory_type)?.GetName();
        return string.IsNullOrEmpty(locationName) ? Language.NotAvailable : locationName;
    }

    private static string? LastLocationNote(Player shown_player)
    {
        if (GetLastLocation(shown_player.LastTerritoryType) != Language.NotAvailable)
        {
            return null;
        }

        return TimesSeen.HasMet(shown_player) ? Language.NoLocationNote : Language.NotMetYetNote;
    }

    private static void AddGroups(Player shown_player, PlayerView player_view)
    {
        var playerAddedIds = shown_player.GroupLinks.Where(l => l.Source == GroupSource.Manual)
                                                    .Select(l => l.GroupId)
                                                    .ToHashSet();
        foreach (var listedGroup in ServiceContext.GroupService.GetGroups())
        {
            var isDynamic = listedGroup.IsDynamicGroup();
            if (shown_player.AssignedGroups.Any(g => g.Id == listedGroup.Id))
            {
                player_view.AssignedGroups.Add(listedGroup);
                player_view.GroupPills.Add(new GroupPillView(listedGroup, playerAddedIds.Contains(listedGroup.Id), DescribeInheritedSources(shown_player, listedGroup.Id), !isDynamic));
            }
            else if (!isDynamic)
            {
                player_view.UnassignedGroups.Add(listedGroup);
            }
        }
    }

    private static string DescribeInheritedSources(Player shown_player, int group_id)
    {
        var sourceNames = shown_player.GroupLinks.Where(l => l.GroupId == group_id && l.Source != GroupSource.Manual)
                                                 .Select(l => DescribeSource(l.Source))
                                                 .ToList();
        return sourceNames.Count == 0 ? string.Empty : string.Format(Language.InheritedFrom, string.Join(", ", sourceNames));
    }

    private static string DescribeSource(GroupSource source)
    {
        return source.Type switch
        {
            GroupSourceType.LocationDefault => DefaultSource(LocationName((LocationType)source.SourceId)),
            GroupSourceType.DutyTypeDefault => DefaultSource(DutyCategories.Name((DutyCategory)source.SourceId)),
            GroupSourceType.DutyDefault => DefaultSource(DutyName((uint)source.SourceId)),
            GroupSourceType.FieldOpRaidDefault => DefaultSource(FieldOpRaids.Name((uint)source.SourceId)),
            GroupSourceType.ClearedDuty => string.Format(Language.GroupSourceCompleted, DutyName((uint)source.SourceId)),
            GroupSourceType.FieldOpsDefault => DefaultSource(Language.FieldOps),
            GroupSourceType.PvpDefault => DefaultSource(Language.Pvp),
            GroupSourceType.HuntDefault => DefaultSource(Language.Hunts),
            GroupSourceType.FateDefault => DefaultSource(Language.Fates),
            GroupSourceType.PvpModeDefault => DefaultSource(PvpModes.Name((PvpMode)source.SourceId)),
            GroupSourceType.SocialListDefault => DefaultSource(SocialListName(source.SourceId)),
            GroupSourceType.SocialListSync => string.Format(Language.GroupSourceSync, SocialListName(source.SourceId)),
            _ => string.Empty,
        };
    }

    private static string DefaultSource(string settings_name) => string.Format(Language.GroupSourceDefault, settings_name);

    private static string LocationName(LocationType location_type)
    {
        return location_type switch
        {
            LocationType.Overworld => Language.Overworld,
            LocationType.Content => Language.Duties,
            _ => location_type.ToString(),
        };
    }

    public static string DutyName(uint territory_id)
    {
        return DeepDungeonSets.RunName(territory_id) ?? (Sheets.TerritoryLookup.TryGetValue(territory_id, out var dutyTerritory) ? dutyTerritory.GetName() : territory_id.ToString());
    }

    private static string SocialListName(int social_list_id)
    {
        var syncedList = RepositoryContext.SocialListRepository.GetSocialList(social_list_id);
        if (syncedList == null)
        {
            return Language.UnknownSocialList;
        }

        var typeName = syncedList.ListType.ToName();
        return syncedList.ListType == SocialListType.LinkShell || syncedList.ListType == SocialListType.CrossWorldLinkShell ? $"{typeName} {syncedList.ListNumber}" : typeName;
    }

    private static void AddCharacterEncounters(Player shown_player, PlayerView player_view)
    {
        var markersByEncounter = (PlayerEncounterService.GetPlayerEncountersByPlayer(shown_player.Id) ?? []).GroupBy(p => p.EncounterId)
                                                                                                            .ToDictionary(g => g.Key, g => PlayerEncounterService.VisitMarkers(g.SelectMany(p => p.MarkerIds).Distinct()));
        player_view.Encounters = EncounterService.GetEncountersForCharacter(shown_player.ContentId)
                                                 .Where(e => LocationTypeExtensions.IsDutyTerritory(e.TerritoryTypeId))
                                                 .Select(e => ToCharacterEncounterView(e, markersByEncounter.GetValueOrDefault(e.Id, [])))
                                                 .ToList();
        player_view.FieldOpRaids = RepositoryContext.EncounterEventRepository.GetEventsInEncounters(EncounterEventType.FieldOpRaid, player_view.Encounters.Select(e => e.EncounterId))
                                                                             .Select(r => ToRaidView(r, shown_player.Id, r.YourJobIds))
                                                                             .OfType<PlayerEncounterView>()
                                                                             .ToList();
        player_view.FieldOpVisitJobs = VisitJobs(RepositoryContext.EncounterEventRepository.GetYourJobsInEvents(FieldOpEvents.VisitEventTypes, shown_player.ContentId));
    }

    private static PlayerEncounterView ToCharacterEncounterView(Encounter encounter, IReadOnlyList<uint> marker_ids)
    {
        return new PlayerEncounterView
        {
            Id = encounter.Id,
            Time = encounter.Created.ToTimeAgo(),
            Duration = encounter.IsDeepDungeonRun() ? DeepDungeonRun.TotalDuration(encounter.Id).ToDuration() : EncounterFormat.Duration(encounter.Created, encounter.Ended),
            JobId = encounter.YourJobIds.FirstOrDefault(),
            JobIds = encounter.YourJobIds,
            Level = string.Empty,
            Location = GetLastLocation(encounter.TerritoryTypeId),
            EncounterId = encounter.Id,
            MeetingId = encounter.Id,
            Cleared = encounter.Cleared,
            TerritoryTypeId = encounter.TerritoryTypeId,
            LocationName = EncounterName(encounter),
            LocationType = LocationTypeOf(encounter),
            CreatedAt = encounter.Created,
            IsHuntTrain = encounter.IsHuntTrain,
            IsFateFarm = encounter.IsFateFarm,
            FloorReached = DeepDungeonRun.FloorReached(encounter),
            MatchOutcome = PvpStats.YourMatchResult(encounter),
            IsRanked = encounter.IsRanked,
            MarkerIds = marker_ids,
        };
    }

    private static void AddPlayerEncounters(Player shown_player, PlayerView player_view)
    {
        foreach (var playerEncounter in PlayerEncounterService.GetPlayerEncountersByPlayer(shown_player.Id) ?? [])
        {
            var visitedEncounter = EncounterService.GetEncounter(playerEncounter.EncounterId);
            if (visitedEncounter != null && !visitedEncounter.IsInteraction)
            {
                player_view.Encounters.Add(ToPlayerEncounterView(playerEncounter, visitedEncounter));
            }
        }

        player_view.FieldOpRaids = RepositoryContext.EncounterEventRepository.GetEventsWithPlayer(EncounterEventType.FieldOpRaid, shown_player.Id)
                                                                             .Select(r => ToRaidView(r, shown_player.Id, JobsOf(shown_player.Id, r)))
                                                                             .OfType<PlayerEncounterView>()
                                                                             .ToList();
        player_view.FieldOpVisitJobs = VisitJobs(RepositoryContext.EncounterEventRepository.GetPlayerJobsInEvents(FieldOpEvents.VisitEventTypes, shown_player.Id));
    }

    private static PlayerEncounterView ToPlayerEncounterView(PlayerEncounter player_encounter, Encounter visited_encounter)
    {
        return new PlayerEncounterView
        {
            Id = player_encounter.Id,
            Time = player_encounter.Created.ToTimeAgo(),
            Duration = PlayerDuration(visited_encounter, player_encounter),
            JobId = player_encounter.JobId,
            JobIds = player_encounter.JobIds,
            YourJobIds = visited_encounter.YourJobIds,
            Level = player_encounter.JobLvl.ToString(),
            Location = GetLastLocation(visited_encounter.TerritoryTypeId),
            EncounterId = visited_encounter.Id,
            MeetingId = RunGroups.MeetingId(visited_encounter.Id),
            Cleared = visited_encounter.Cleared,
            TerritoryTypeId = visited_encounter.TerritoryTypeId,
            LocationName = EncounterName(visited_encounter),
            LocationType = LocationTypeOf(visited_encounter),
            CreatedAt = player_encounter.Created,
            IsHuntTrain = visited_encounter.IsHuntTrain,
            IsFateFarm = visited_encounter.IsFateFarm,
            MarkerIds = PlayerEncounterService.VisitMarkers(player_encounter.MarkerIds, visited_encounter.TerritoryTypeId),
            FloorReached = DeepDungeonRun.FloorReached(visited_encounter),
            MatchOutcome = PvpStats.MatchResult(visited_encounter, player_encounter),
            IsRanked = visited_encounter.IsRanked,
        };
    }

    private static string PlayerDuration(Encounter visited_encounter, PlayerEncounter player_encounter)
    {
        if (visited_encounter.IsDeepDungeonRun())
        {
            return DeepDungeonRun.TotalDuration(visited_encounter.Id).ToDuration();
        }

        var ended = player_encounter.Ended == 0 ? Clock.Now : player_encounter.Ended;
        return (ended - player_encounter.Created).ToDuration();
    }

    private static string EncounterName(Encounter visited_encounter)
    {
        if (visited_encounter.IsFateFarm)
        {
            return FateLabel.AllName;
        }

        return visited_encounter.IsHuntTrain ? visited_encounter.HuntLabel ?? HuntTrainLabel.Name : GetLastLocation(visited_encounter.TerritoryTypeId);
    }

    private static LocationType LocationTypeOf(Encounter visited_encounter)
    {
        if (visited_encounter.IsHuntTrain)
        {
            return LocationType.Overworld;
        }

        return Sheets.TerritoryLookup.TryGetValue(visited_encounter.TerritoryTypeId, out var foundTerritory) ? foundTerritory.LocationType : LocationType.None;
    }

    private static PlayerEncounterView? ToRaidView(EncounterEvent raid, int player_id, IReadOnlyList<uint> job_ids)
    {
        var visit = EncounterService.GetEncounter(raid.EncounterId);
        if (visit == null)
        {
            return null;
        }

        var raidName = FieldOpEvents.Name(raid);
        return new PlayerEncounterView
        {
            Id = raid.Id,
            Time = raid.Started.ToTimeAgo(),
            Duration = EncounterFormat.Duration(raid.Started, raid.Ended),
            JobId = job_ids.FirstOrDefault(),
            JobIds = job_ids,
            YourJobIds = raid.YourJobIds,
            Level = string.Empty,
            Location = raidName,
            EncounterId = visit.Id,
            MeetingId = -raid.Id,
            TerritoryTypeId = visit.TerritoryTypeId,
            LocationName = raidName,
            LocationType = LocationTypeOf(visit),
            CreatedAt = raid.Started,
            Raid = raid,
            MarkerIds = PlayerEncounterService.RaidMarkers(raid, player_id),
            Cleared = raid.Cleared,
        };
    }

    private static IReadOnlyList<uint> JobsOf(int player_id, EncounterEvent raid)
    {
        return FieldOpEvents.Players(raid.Id)
                            .Where(p => p.PlayerId == player_id)
                            .Select(p => p.AllJobIds)
                            .FirstOrDefault() ?? [];
    }

    private static List<IReadOnlyList<uint>> VisitJobs<TOwner>(IEnumerable<EventJobs<TOwner>> visit_events)
    {
        return FieldOpEvents.EachVisit(visit_events)
                            .Select(v => (IReadOnlyList<uint>)v.JobIds)
                            .ToList();
    }

    private static void MarkGoatRuns(PlayerView player_view)
    {
        var goatGroups = player_view.Encounters.Where(e => e.MarkerIds.Contains(GoatMarks.MarkerId))
                                               .Select(GroupOf)
                                               .ToHashSet();
        foreach (var goatEncounter in player_view.Encounters.Where(e => goatGroups.Contains(GroupOf(e))))
        {
            goatEncounter.MarkerIds = GoatMarks.With(goatEncounter.MarkerIds);
        }
    }

    private static GoatMarks.DutyGroup GroupOf(PlayerEncounterView encounter)
    {
        return GoatMarks.GroupOf(encounter.TerritoryTypeId, encounter.IsHuntTrain, encounter.IsFateFarm);
    }

    #endregion
}
