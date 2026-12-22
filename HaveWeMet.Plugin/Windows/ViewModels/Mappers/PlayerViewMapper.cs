using System;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public static class PlayerViewMapper
{
    #region Fields

    private const char MaleSymbol = '\u2642';
    private const char FemaleSymbol = '\u2640';
    private static string Na = string.Empty;
    private const string NotMetYetNote = "You haven't met this player yet. Their location is saved the first time you see them in a duty, field op or PvP match.";
    private const string NoLocationNote = "No location was saved the last time you saw this player.";
    private const string InheritedFromPrefix = "From: ";
    private const string DutiesLabel = "Duties";
    private const string FieldOpsDefaultName = "Field Ops default";
    private const string PvpDefaultName = "PvP default";
    private const string HuntDefaultName = "Hunts default";
    private const string FateDefaultName = "FATEs default";
    private const string UnknownSocialListName = "A social list";
    private const LocationType HuntTrainLocationType = LocationType.Overworld;

    #endregion

    #region Methods

    public static PlayerView MapPlayer(Player shown_player)
    {
        Na = Language.NotAvailable;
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
            FirstSeen = TimesSeen.HasMet(shown_player) &&
                        shown_player.FirstSeen != 0 ? shown_player.FirstSeen.ToTimeSpan() : Na,
            LastSeen = TimesSeen.HasMet(shown_player) &&
                       shown_player.LastSeen != 0 ? shown_player.LastSeen.ToTimeSpan() : Na,
            LastLocation = GetLastLocation(shown_player.LastTerritoryType),
            LastLocationNote = LastLocationNote(shown_player),
            SeenCount = shown_player.SeenCount != 0 ? $"{TimesSeen.Meetings(shown_player)}x" : Na,
            OverworldSeenCount = shown_player.OverworldSeenCount != 0 ? $"{shown_player.OverworldSeenCount}x" : string.Empty,
            Notes = shown_player.Notes,
            PreviousNames = PlayerHistoryService.GetPreviousNames(shown_player.Id, shown_player.Name),
            PreviousWorlds = PlayerHistoryService.GetPreviousWorlds(shown_player.Id, GetHomeWorld(shown_player.WorldId))
        };

        var tags = ServiceContext.TagService.GetAllTags();
        if (tags.Count != 0)
        {
            foreach (var assignedTag in tags)
            {
                if (shown_player.AssignedTags.Any(t => t.Id == assignedTag.Id))
                {
                    playerView.AssignedTags.Add(assignedTag);
                }
                else
                {
                    playerView.UnassignedTags.Add(assignedTag);
                }
            }
        }

        playerView.TagVisibilities = new Dictionary<int, TagVisibility>(shown_player.TagVisibilities);

        var playerAddedIds = shown_player.GroupLinks
            .Where(l => l.Source == GroupSource.Manual)
            .Select(l => l.GroupId)
            .ToHashSet();

        foreach (var listedGroup in ServiceContext.GroupService.GetGroups())
        {
            if (!shown_player.AssignedGroups.Any(c => c.Id == listedGroup.Id))
            {
                if (!listedGroup.IsDynamicGroup())
                {
                    playerView.UnassignedGroups.Add(listedGroup);
                }

                continue;
            }

            playerView.AssignedGroups.Add(listedGroup);
            var pill = new GroupPillView(listedGroup, playerAddedIds.Contains(listedGroup.Id), DescribeInheritedSources(shown_player, listedGroup.Id), !listedGroup.IsDynamicGroup());
            playerView.GroupPills.Add(pill);
        }

        if (shown_player.IsYourCharacter)
        {
            AddCharacterEncounters(shown_player, playerView);

            playerView.FieldOpRaids = RepositoryContext.EncounterEventRepository.GetEventsInEncounters(EncounterEventType.FieldOpRaid, playerView.Encounters.Select(e => e.EncounterId))
                .Select(r => ToRaidView(r, playerView.Id, r.YourJobIds))
                .OfType<PlayerEncounterView>()
                .ToList();

            playerView.FieldOpVisitJobs = VisitJobs(RepositoryContext.EncounterEventRepository.GetYourJobsInEvents(FieldOpEvents.VisitEventTypes, shown_player.ContentId));
        }
        else
        {
            playerView.Marks = MarkRuleMatcher.MarksAnywhere(shown_player);

            playerView.Encounters = [];
            var playerEncounters = PlayerEncounterService.GetPlayerEncountersByPlayer(shown_player.Id);
            if (playerEncounters != null && playerEncounters.Count != 0)
            {
                foreach (var playerEncounter in playerEncounters)
                {
                    var visitedEncounter = EncounterService.GetEncounter(playerEncounter.EncounterId);
                    if (visitedEncounter == null || visitedEncounter.IsInteraction)
                    {
                        continue;
                    }

                    playerView.Encounters.Add(new PlayerEncounterView
                    {
                        Id = playerEncounter.Id,
                        Time = playerEncounter.Created.ToTimeSpan(),
                        Duration = PlayerDuration(visitedEncounter, playerEncounter),
                        JobId = playerEncounter.JobId,
                        JobIds = playerEncounter.JobIds,
                        YourJobIds = visitedEncounter.YourJobIds,
                        Level = playerEncounter.JobLvl.ToString(),
                        Location = GetLastLocation(visitedEncounter.TerritoryTypeId),
                        EncounterId = visitedEncounter.Id,
                        MeetingId = FarmParties.MeetingId(visitedEncounter.Id),
                        Cleared = visitedEncounter.Cleared,
                        TerritoryTypeId = visitedEncounter.TerritoryTypeId,
                        LocationName = visitedEncounter.IsFateFarm ? FateLabel.AllName : visitedEncounter.IsHuntTrain ? visitedEncounter.HuntLabel ?? HuntTrainLabel.Name : GetLastLocation(visitedEncounter.TerritoryTypeId),
                        LocationType = visitedEncounter.IsHuntTrain ? HuntTrainLocationType : LocationTypeOf(visitedEncounter.TerritoryTypeId),
                        CreatedAt = playerEncounter.Created,
                        IsHuntTrain = visitedEncounter.IsHuntTrain,
                        IsFateFarm = visitedEncounter.IsFateFarm,
                        MarkerIds = PlayerEncounterService.VisitMarkers(playerEncounter.MarkerIds, visitedEncounter.TerritoryTypeId),
                        FloorReached = DeepDungeonRun.FloorReached(visitedEncounter),
                        MatchOutcome = PvpStats.MatchResult(visitedEncounter, playerEncounter),
                        IsRanked = visitedEncounter.IsRanked,
                    });
                }
            }

            var playerId = shown_player.Id;
            playerView.FieldOpRaids = RepositoryContext.EncounterEventRepository.GetEventsWithPlayer(EncounterEventType.FieldOpRaid, playerId)
                .Select(r => ToRaidView(r, playerId, JobsOf(playerId, r)))
                .OfType<PlayerEncounterView>()
                .ToList();

            playerView.FieldOpVisitJobs = VisitJobs(RepositoryContext.EncounterEventRepository.GetPlayerJobsInEvents(FieldOpEvents.VisitEventTypes, shown_player.Id));
        }

        MarkGoatRuns(playerView);
        AddPlayerHistory(shown_player.Id, playerView);

        return playerView;
    }

    private static string? LastLocationNote(Player shown_player)
    {
        if (GetLastLocation(shown_player.LastTerritoryType) != Na)
        {
            return null;
        }

        return TimesSeen.HasMet(shown_player) ? NoLocationNote : NotMetYetNote;
    }

    public static string GetLastLocation(uint last_territory_type)
    {
        var locationName = last_territory_type != 0 ? Sheets.TerritoryLookup[last_territory_type].GetName() : null;
        return string.IsNullOrEmpty(locationName) ? Na : locationName;
    }

    private static string GetHomeWorld(uint world_id)
    {
        var worldName = Sheets.GetWorldNameById(world_id);
        return !string.IsNullOrEmpty(worldName) ? worldName : Na;
    }

    private static string GetFreeCompany(KeyValuePair<FreeCompanyState, string> free_company)
    {
        switch (free_company.Key)
        {
            case FreeCompanyState.InFC:
                return free_company.Value;
            case FreeCompanyState.NotInFC:
                return Language.None;
            case FreeCompanyState.Unknown:
            default:
                return Na;
        }
    }

    private static string GetAppearance(byte[]? customize_arr)
    {
        if (customize_arr is { Length: > 0 })
        {
            var savedAppearance = CharacterAppearance.MapCustomizeData(customize_arr);
            return savedAppearance.Gender switch
            {
                0 => $"{Sheets.RaceLookup[savedAppearance.Race].MasculineName} {MaleSymbol}",
                1 => $"{Sheets.RaceLookup[savedAppearance.Race].FeminineName} {FemaleSymbol}",
                _ => Na,
            };
        }

        return Na;
    }

    private static string DescribeInheritedSources(Player shown_player, int group_id)
    {
        var sourceNames = shown_player.GroupLinks
            .Where(l => l.GroupId == group_id &&
                        l.Source != GroupSource.Manual)
            .Select(l => DescribeSource(l.Source))
            .ToList();
        return sourceNames.Count == 0 ? string.Empty : $"{InheritedFromPrefix}{string.Join(", ", sourceNames)}";
    }

    private static string DescribeSource(GroupSource source)
    {
        return source.Type switch
        {
            GroupSourceType.LocationDefault => $"{LocationName((LocationType)source.SourceId)} default",
            GroupSourceType.DutyTypeDefault => $"{DutyCategories.Name((DutyCategory)source.SourceId)} default",
            GroupSourceType.DutyDefault => $"{DutyName((uint)source.SourceId)} default",
            GroupSourceType.FieldOpRaidDefault => $"{FieldOpRaids.Name((uint)source.SourceId)} default",
            GroupSourceType.ClearedDuty => $"Completed {DutyName((uint)source.SourceId)}",
            GroupSourceType.FieldOpsDefault => FieldOpsDefaultName,
            GroupSourceType.PvpDefault => PvpDefaultName,
            GroupSourceType.HuntDefault => HuntDefaultName,
            GroupSourceType.FateDefault => FateDefaultName,
            GroupSourceType.PvpModeDefault => $"{PvpModes.Name((PvpMode)source.SourceId)} default",
            GroupSourceType.SocialListDefault => $"{SocialListName(source.SourceId)} default",
            GroupSourceType.SocialListSync => $"{SocialListName(source.SourceId)} sync",
            _ => string.Empty,
        };
    }

    private static string LocationName(LocationType location_type)
    {
        return location_type switch
        {
            LocationType.Overworld => Language.Overworld,
            LocationType.Content => DutiesLabel,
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
            return UnknownSocialListName;
        }

        var typeName = syncedList.ListType.ToLocalizedString();
        var hasNumberedLists = syncedList.ListType is SocialListType.LinkShell or SocialListType.CrossWorldLinkShell;
        return hasNumberedLists ? $"{typeName} {syncedList.ListNumber}" : typeName;
    }

    private static void MarkGoatRuns(PlayerView player_view)
    {
        var goatGroups = player_view.Encounters.Where(e => e.MarkerIds.Contains(GoatMarks.MarkerId))
                                               .Select(GroupOf)
                                               .ToHashSet();
        foreach (var encounter in player_view.Encounters.Where(e => goatGroups.Contains(GroupOf(e))))
        {
            encounter.MarkerIds = GoatMarks.With(encounter.MarkerIds);
        }
    }

    private static GoatMarks.DutyGroup GroupOf(PlayerEncounterView encounter)
    {
        return GoatMarks.GroupOf(encounter.TerritoryTypeId, encounter.IsHuntTrain, encounter.IsFateFarm);
    }

    private static string PlayerDuration(Encounter encounter, PlayerEncounter player_encounter)
    {
        if (encounter.IsDeepDungeonRun())
        {
            return DeepDungeonRun.TotalDuration(encounter.Id).ToDuration();
        }

        var ended = player_encounter.Ended == 0 ? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() : player_encounter.Ended;
        return (ended - player_encounter.Created).ToDuration();
    }

    private static void AddCharacterEncounters(Player shown_player, PlayerView player_view)
    {
        var markersByEncounter = (PlayerEncounterService.GetPlayerEncountersByPlayer(shown_player.Id) ?? [])
                              .GroupBy(p => p.EncounterId)
                              .ToDictionary(g => g.Key, g => (IReadOnlyList<uint>)PlayerEncounterService.VisitMarkers(g.SelectMany(p => p.MarkerIds)
                                                                                                                       .Distinct()));
        player_view.Encounters = EncounterService.GetEncountersForCharacter(shown_player.ContentId)
            .Where(e => LocationTypeExtensions.IsDutyTerritory(e.TerritoryTypeId))
            .Select(e => ToCharacterEncounterView(e, markersByEncounter.GetValueOrDefault(e.Id, [])))
            .ToList();
    }

    private static List<IReadOnlyList<uint>> VisitJobs<TOwner>(IEnumerable<EventJobs<TOwner>> visit_events)
    {
        return FieldOpEvents.EachVisit(visit_events).Select(v => (IReadOnlyList<uint>)v.JobIds)
                                                    .ToList();
    }

    private static IReadOnlyList<uint> JobsOf(int player_id, EncounterEvent raid)
    {
        return FieldOpEvents.Players(raid.Id).Where(e => e.PlayerId == player_id)
                                             .Select(e => e.AllJobIds)
                                             .FirstOrDefault() ?? [];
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
            Time = raid.Started.ToTimeSpan(),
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
            LocationType = LocationTypeOf(visit.TerritoryTypeId),
            CreatedAt = raid.Started,
            Raid = raid,
            MarkerIds = PlayerEncounterService.RaidMarkers(raid, player_id),
            Cleared = raid.Cleared,
        };
    }

    private static LocationType LocationTypeOf(uint territory_id)
    {
        return Sheets.TerritoryLookup.TryGetValue(territory_id, out var foundTerritory) ? foundTerritory.LocationType : LocationType.None;
    }

    private static PlayerEncounterView ToCharacterEncounterView(Encounter encounter, IReadOnlyList<uint> marker_ids)
    {
        return new PlayerEncounterView
        {
            Id = encounter.Id,
            Time = encounter.Created.ToTimeSpan(),
            Duration = encounter.IsDeepDungeonRun() ? DeepDungeonRun.TotalDuration(encounter.Id).ToDuration() : EncounterFormat.Duration(encounter.Created, encounter.Ended),
            JobId = encounter.YourJobIds.FirstOrDefault(),
            JobIds = encounter.YourJobIds,
            Level = string.Empty,
            Location = GetLastLocation(encounter.TerritoryTypeId),
            EncounterId = encounter.Id,
            MeetingId = encounter.Id,
            Cleared = encounter.Cleared,
            TerritoryTypeId = encounter.TerritoryTypeId,
            LocationName = encounter.IsFateFarm ? FateLabel.AllName : encounter.IsHuntTrain ? encounter.HuntLabel ?? HuntTrainLabel.Name : GetLastLocation(encounter.TerritoryTypeId),
            LocationType = encounter.IsHuntTrain ? HuntTrainLocationType : LocationTypeOf(encounter.TerritoryTypeId),
            CreatedAt = encounter.Created,
            IsHuntTrain = encounter.IsHuntTrain,
            IsFateFarm = encounter.IsFateFarm,
            FloorReached = DeepDungeonRun.FloorReached(encounter),
            MatchOutcome = PvpStats.YourMatchResult(encounter),
            IsRanked = encounter.IsRanked,
            MarkerIds = marker_ids,
        };
    }

    private static void AddPlayerHistory(int player_id, PlayerView player_view)
    {
        var nameWorldHistories = PlayerHistoryService.GetPlayerNameWorldHistory(player_id);
        if (nameWorldHistories.Count == 0)
        {
            player_view.PlayerNameWorldHistories = [];
        }
        else
        {
            foreach (var nameWorldHistory in nameWorldHistories)
            {
                var playerHistory = new PlayerNameWorldHistoryView { Time = nameWorldHistory.Created.ToTimeSpan(), };

                if (nameWorldHistory.IsMigrated)
                {
                    if (nameWorldHistory.WorldId == 0)
                    {
                        playerHistory.NameWorld = $"{nameWorldHistory.PlayerName}@{Language.NotAvailable}";
                    }
                    else if (string.IsNullOrEmpty(nameWorldHistory.PlayerName))
                    {
                        playerHistory.NameWorld = $"{Language.NotAvailable}@{GetHomeWorld(nameWorldHistory.WorldId)}";
                    }
                }
                else
                {
                    playerHistory.NameWorld = $"{nameWorldHistory.PlayerName}@{GetHomeWorld(nameWorldHistory.WorldId)}";
                }

                player_view.PlayerNameWorldHistories.Add(playerHistory);
            }
        }

        var customizedHistories = PlayerHistoryService.GetPlayerCustomizeHistory(player_id);
        if (customizedHistories.Count == 0)
        {
            player_view.PlayerCustomizeHistories = [];
        }
        else
        {
            foreach (var customizedHistory in customizedHistories)
            {
                var playerHistory = new PlayerCustomizeHistoryView
                {
                    Time = customizedHistory.Created.ToTimeSpan(),
                    Appearance = GetAppearance(customizedHistory.Customize)
                };

                if (player_view.PlayerCustomizeHistories.Count > 0)
                {
                    if (player_view.PlayerCustomizeHistories.Last().Appearance == playerHistory.Appearance)
                    {
                        continue;
                    }
                }

                player_view.PlayerCustomizeHistories.Add(playerHistory);
            }
        }
    }

    #endregion
}
