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

    public static PlayerView MapPlayer(Player player)
    {
        Na = Language.NotAvailable;
        var playerView = new PlayerView
        {
            Id = player.Id,
            IsYourCharacter = player.IsYourCharacter,
            Name = player.Name,
            PrimaryCategoryId = player.PrimaryCategoryId,
            PlayerConfig = player.PlayerConfig,
            HomeWorld = GetHomeWorld(player.WorldId),
            FreeCompany = GetFreeCompany(player.FreeCompany),
            Appearance = GetAppearance(player.Customize),
            FirstSeen = TimesSeen.HasMet(player) &&
                        player.FirstSeen != 0 ? player.FirstSeen.ToTimeSpan() : Na,
            LastSeen = TimesSeen.HasMet(player) &&
                       player.LastSeen != 0 ? player.LastSeen.ToTimeSpan() : Na,
            LastLocation = GetLastLocation(player.LastTerritoryType),
            LastLocationNote = LastLocationNote(player),
            SeenCount = player.SeenCount != 0 ? $"{TimesSeen.Meetings(player)}x" : Na,
            OverworldSeenCount = player.OverworldSeenCount != 0 ? $"{player.OverworldSeenCount}x" : string.Empty,
            Notes = player.Notes,
            PreviousNames = PlayerChangeService.GetPreviousNames(player.Id, player.Name),
            PreviousWorlds = PlayerChangeService.GetPreviousWorlds(player.Id, GetHomeWorld(player.WorldId))
        };

        AddTags(player.AssignedTags, playerView);
        playerView.TagVisibilities = new Dictionary<int, TagVisibility>(player.TagVisibilities);
        AddCategories(player, playerView);
        if (player.IsYourCharacter)
        {
            AddCharacterEncounters(player, playerView);
            AddCharacterRaids(playerView);
            playerView.FieldOpVisitJobs = VisitJobs(RepositoryContext.EncounterEventRepository.GetYourJobsInEvents(FieldOpEvents.VisitEventTypes, player.ContentId));
        }
        else
        {
            playerView.Marks = MarkRuleMatcher.MarksAnywhere(player);
            AddEncounters(player.Id, playerView);
            AddRaids(player.Id, playerView);
            playerView.FieldOpVisitJobs = VisitJobs(RepositoryContext.EncounterEventRepository.GetPlayerJobsInEvents(FieldOpEvents.VisitEventTypes, player.Id));
        }

        MarkGoatRuns(playerView);
        AddPlayerHistory(player.Id, playerView);

        return playerView;
    }

    private static string? LastLocationNote(Player player)
    {
        if (GetLastLocation(player.LastTerritoryType) != Na)
        {
            return null;
        }

        return TimesSeen.HasMet(player) ? NoLocationNote : NotMetYetNote;
    }

    public static string GetLastLocation(uint last_territory_type)
    {
        var locationName = last_territory_type != 0 ? Sheets.Locations[last_territory_type].GetName() : null;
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
            var customize = CharaCustomizeData.MapCustomizeData(customize_arr);
            return customize.Gender switch
            {
                0 => $"{Sheets.Races[customize.Race].MasculineName} {MaleSymbol}",
                1 => $"{Sheets.Races[customize.Race].FeminineName} {FemaleSymbol}",
                _ => Na,
            };
        }

        return Na;
    }

    private static void AddTags(IReadOnlyCollection<Tag> assigned_tags, PlayerView player_view)
    {
        var tags = ServiceContext.TagService.GetAllTags();
        if (tags.Count == 0)
        {
            return;
        }

        foreach (var tag in tags)
        {
            if (assigned_tags.Any(t => t.Id == tag.Id))
            {
                player_view.AssignedTags.Add(tag);
            }
            else
            {
                player_view.UnassignedTags.Add(tag);
            }
        }
    }

    private static void AddCategories(Player player, PlayerView player_view)
    {
        var playerAddedIds = player.GroupLinks
            .Where(l => l.Source == GroupSource.Manual)
            .Select(l => l.CategoryId)
            .ToHashSet();

        foreach (var cat in ServiceContext.CategoryService.GetCategories())
        {
            var isAssigned = player.AssignedCategories.Any(c => c.Id == cat.Id);
            if (!isAssigned)
            {
                if (!cat.IsDynamicCategory())
                {
                    player_view.UnassignedCategories.Add(cat);
                }

                continue;
            }

            player_view.AssignedCategories.Add(cat);
            var pill = new GroupPillView(cat, playerAddedIds.Contains(cat.Id), DescribeInheritedSources(player, cat.Id), !cat.IsDynamicCategory());
            player_view.GroupPills.Add(pill);
        }
    }

    private static string DescribeInheritedSources(Player player, int category_id)
    {
        var sourceNames = player.GroupLinks
            .Where(l => l.CategoryId == category_id &&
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
        return DeepDungeonSets.RunName(territory_id) ?? (Sheets.Locations.TryGetValue(territory_id, out var location) ? location.GetName() : territory_id.ToString());
    }

    private static string SocialListName(int social_list_id)
    {
        var socialList = RepositoryContext.SocialListRepository.GetSocialList(social_list_id);
        if (socialList == null)
        {
            return UnknownSocialListName;
        }

        var typeName = socialList.ListType.ToLocalizedString();
        var hasNumberedLists = socialList.ListType is SocialListType.LinkShell or SocialListType.CrossWorldLinkShell;
        return hasNumberedLists ? $"{typeName} {socialList.ListNumber}" : typeName;
    }

    private static void AddEncounters(int player_id, PlayerView player_view)
    {
        player_view.Encounters = [];
        var pEncs = PlayerEncounterService.GetPlayerEncountersByPlayer(player_id);
        if (pEncs == null)
        {
            return;
        }

        if (pEncs.Count == 0)
        {
            return;
        }

        foreach (var pEnc in pEncs)
        {
            var enc = EncounterService.GetEncounter(pEnc.EncounterId);
            if (enc == null ||
                enc.IsInteraction)
            {
                continue;
            }

            var locationType = enc.IsHuntTrain ? HuntTrainLocationType : LocationTypeOf(enc.TerritoryTypeId);

            player_view.Encounters.Add(new PlayerEncounterView
            {
                Id = pEnc.Id,
                Time = pEnc.Created.ToTimeSpan(),
                Duration = PlayerDuration(enc, pEnc),
                JobId = pEnc.JobId,
                JobIds = pEnc.JobIds,
                YourJobIds = enc.YourJobIds,
                Level = pEnc.JobLvl.ToString(),
                Location = GetLastLocation(enc.TerritoryTypeId),
                EncounterId = enc.Id,
                MeetingId = FarmParties.MeetingId(enc.Id),
                Cleared = enc.Cleared,
                TerritoryTypeId = enc.TerritoryTypeId,
                LocationName = enc.IsFateFarm ? FateLabel.AllName : enc.IsHuntTrain ? enc.HuntLabel ?? HuntTrainLabel.Name : GetLastLocation(enc.TerritoryTypeId),
                LocationType = locationType,
                CreatedAt = pEnc.Created,
                IsHuntTrain = enc.IsHuntTrain,
                IsFateFarm = enc.IsFateFarm,
                MarkerIds = PlayerEncounterService.VisitMarkers(pEnc.MarkerIds, enc.TerritoryTypeId),
                FloorReached = DeepDungeonRun.FloorReached(enc),
                Pvp = PvpStats.MatchResult(enc, pEnc),
                IsRanked = enc.IsRanked,
            });
        }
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

    private static void AddCharacterEncounters(Player player, PlayerView player_view)
    {
        var markersByEncounter = YourMarkersByEncounter(player.Id);
        player_view.Encounters = EncounterService.GetEncountersForCharacter(player.ContentId)
            .Where(e => LocationTypeExtension.IsDutyTerritory(e.TerritoryTypeId))
            .Select(e => ToCharacterEncounterView(e, markersByEncounter.GetValueOrDefault(e.Id, [])))
            .ToList();
    }

    private static Dictionary<int, IReadOnlyList<uint>> YourMarkersByEncounter(int player_id)
    {
        return (PlayerEncounterService.GetPlayerEncountersByPlayer(player_id) ?? [])
            .GroupBy(p => p.EncounterId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<uint>)PlayerEncounterService.VisitMarkers(g.SelectMany(p => p.MarkerIds)
                                                                                                     .Distinct()));
    }

    private static void AddRaids(int player_id, PlayerView player_view)
    {
        player_view.FieldOpRaids = RepositoryContext.EncounterEventRepository.GetEventsWithPlayer(EncounterEventType.FieldOpRaid, player_id)
            .Select(r => ToRaidView(r, player_id, JobsOf(player_id, r)))
            .OfType<PlayerEncounterView>()
            .ToList();
    }

    private static void AddCharacterRaids(PlayerView player_view)
    {
        player_view.FieldOpRaids = RepositoryContext.EncounterEventRepository.GetEventsInEncounters(EncounterEventType.FieldOpRaid, player_view.Encounters.Select(e => e.EncounterId))
            .Select(r => ToRaidView(r, player_view.Id, r.YourJobIds))
            .OfType<PlayerEncounterView>()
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

        var name = FieldOpEvents.Name(raid);
        return new PlayerEncounterView
        {
            Id = raid.Id,
            Time = raid.Started.ToTimeSpan(),
            Duration = EncounterFormat.Duration(raid.Started, raid.Ended),
            JobId = job_ids.FirstOrDefault(),
            JobIds = job_ids,
            YourJobIds = raid.YourJobIds,
            Level = string.Empty,
            Location = name,
            EncounterId = visit.Id,
            MeetingId = -raid.Id,
            TerritoryTypeId = visit.TerritoryTypeId,
            LocationName = name,
            LocationType = LocationTypeOf(visit.TerritoryTypeId),
            CreatedAt = raid.Started,
            Raid = raid,
            MarkerIds = PlayerEncounterService.RaidMarkers(raid, player_id),
            Cleared = raid.Cleared,
        };
    }

    private static LocationType LocationTypeOf(uint territory_id)
    {
        return Sheets.Locations.TryGetValue(territory_id, out var locationData) ? locationData.LocationType : LocationType.None;
    }

    private static PlayerEncounterView ToCharacterEncounterView(Encounter encounter, IReadOnlyList<uint> marker_ids)
    {
        var locationType = encounter.IsHuntTrain ? HuntTrainLocationType : LocationTypeOf(encounter.TerritoryTypeId);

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
            LocationType = locationType,
            CreatedAt = encounter.Created,
            IsHuntTrain = encounter.IsHuntTrain,
            IsFateFarm = encounter.IsFateFarm,
            FloorReached = DeepDungeonRun.FloorReached(encounter),
            Pvp = PvpStats.YourMatchResult(encounter),
            IsRanked = encounter.IsRanked,
            MarkerIds = marker_ids,
        };
    }

    private static void AddPlayerHistory(int player_id, PlayerView player_view)
    {
        var nameWorldHistories = PlayerChangeService.GetPlayerNameWorldHistory(player_id);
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

        var customizedHistories = PlayerChangeService.GetPlayerCustomizeHistory(player_id);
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
                    var lastAppearance = player_view.PlayerCustomizeHistories.Last();
                    if (lastAppearance.Appearance == playerHistory.Appearance)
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
