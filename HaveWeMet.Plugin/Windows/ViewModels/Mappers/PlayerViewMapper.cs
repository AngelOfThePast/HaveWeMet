using System;
using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Data;
using HaveWeMet.Domain;
using HaveWeMet.Extensions;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;
using HaveWeMet.Models.Structs;
using HaveWeMet.Resource;
using HaveWeMet.Windows.Components;
using HaveWeMet.Windows.Helpers;

namespace HaveWeMet.Windows.ViewModels.Mappers;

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
            FirstSeen = TimesSeen.HasMet(player) && player.FirstSeen != 0 ? player.FirstSeen.ToTimeSpan() : Na,
            LastSeen = TimesSeen.HasMet(player) && player.LastSeen != 0 ? player.LastSeen.ToTimeSpan() : Na,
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

    public static string GetLastLocation(uint lastTerritoryType)
    {
        var locationName = lastTerritoryType != 0 ? Sheets.Locations[lastTerritoryType].GetName() : null;
        return string.IsNullOrEmpty(locationName) ? Na : locationName;
    }

    private static string GetHomeWorld(uint worldId)
    {
        var worldName = Sheets.GetWorldNameById(worldId);
        return !string.IsNullOrEmpty(worldName) ? worldName : Na;
    }

    private static string GetFreeCompany(KeyValuePair<FreeCompanyState, string> freeCompany)
    {
        switch (freeCompany.Key)
        {
            case FreeCompanyState.InFC:
                return freeCompany.Value;
            case FreeCompanyState.NotInFC:
                return Language.None;
            case FreeCompanyState.Unknown:
            default:
                return Na;
        }
    }

    private static string GetAppearance(byte[]? customizeArr)
    {
        if (customizeArr is { Length: > 0 })
        {
            var customize = CharaCustomizeData.MapCustomizeData(customizeArr);
            return customize.Gender switch
            {
                0 => $"{Sheets.Races[customize.Race].MasculineName} {MaleSymbol}",
                1 => $"{Sheets.Races[customize.Race].FeminineName} {FemaleSymbol}",
                _ => Na,
            };
        }

        return Na;
    }

    private static void AddTags(IReadOnlyCollection<Tag> assignedTags, PlayerView playerView)
    {
        var tags = ServiceContext.TagService.GetAllTags();
        if (tags.Count == 0)
        {
            return;
        }

        foreach (var tag in tags)
        {
            if (assignedTags.Any(t => t.Id == tag.Id))
            {
                playerView.AssignedTags.Add(tag);
            }
            else
            {
                playerView.UnassignedTags.Add(tag);
            }
        }
    }

    private static void AddCategories(Player player, PlayerView playerView)
    {
        var playerAddedIds = player.GroupLinks
            .Where(link => link.Source == GroupSource.Manual)
            .Select(link => link.CategoryId)
            .ToHashSet();

        foreach (var cat in ServiceContext.CategoryService.GetCategories())
        {
            var isAssigned = player.AssignedCategories.Any(c => c.Id == cat.Id);
            if (!isAssigned)
            {
                if (!cat.IsDynamicCategory())
                {
                    playerView.UnassignedCategories.Add(cat);
                }

                continue;
            }

            playerView.AssignedCategories.Add(cat);
            var pill = new GroupPillView(cat, playerAddedIds.Contains(cat.Id), DescribeInheritedSources(player, cat.Id), !cat.IsDynamicCategory());
            playerView.GroupPills.Add(pill);
        }
    }

    private static string DescribeInheritedSources(Player player, int categoryId)
    {
        var sourceNames = player.GroupLinks
            .Where(link => link.CategoryId == categoryId && link.Source != GroupSource.Manual)
            .Select(link => DescribeSource(link.Source))
            .ToList();
        return sourceNames.Count == 0 ? string.Empty : $"{InheritedFromPrefix}{string.Join(", ", sourceNames)}";
    }

    private static string DescribeSource(GroupSource source) => source.Type switch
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

    private static string LocationName(LocationType locationType) => locationType switch
    {
        LocationType.Overworld => Language.Overworld,
        LocationType.Content => DutiesLabel,
        _ => locationType.ToString(),
    };

    public static string DutyName(uint territoryId) =>
        DeepDungeonSets.RunName(territoryId) ?? (Sheets.Locations.TryGetValue(territoryId, out var location) ? location.GetName() : territoryId.ToString());

    private static string SocialListName(int socialListId)
    {
        var socialList = RepositoryContext.SocialListRepository.GetSocialList(socialListId);
        if (socialList == null)
        {
            return UnknownSocialListName;
        }

        var typeName = socialList.ListType.ToLocalizedString();
        var hasNumberedLists = socialList.ListType is SocialListType.LinkShell or SocialListType.CrossWorldLinkShell;
        return hasNumberedLists ? $"{typeName} {socialList.ListNumber}" : typeName;
    }

    private static void AddEncounters(int playerId, PlayerView playerView)
    {
        playerView.Encounters = [];
        var pEncs = PlayerEncounterService.GetPlayerEncountersByPlayer(playerId);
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
            if (enc == null || enc.IsInteraction)
            {
                continue;
            }

            var locationType = enc.IsHuntTrain ? HuntTrainLocationType : LocationTypeOf(enc.TerritoryTypeId);

            playerView.Encounters.Add(new PlayerEncounterView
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

    private static void MarkGoatRuns(PlayerView playerView)
    {
        var goatGroups = playerView.Encounters.Where(encounter => encounter.MarkerIds.Contains(GoatMarks.MarkerId)).Select(GroupOf).ToHashSet();
        foreach (var encounter in playerView.Encounters.Where(encounter => goatGroups.Contains(GroupOf(encounter))))
        {
            encounter.MarkerIds = GoatMarks.With(encounter.MarkerIds);
        }
    }

    private static GoatMarks.DutyGroup GroupOf(PlayerEncounterView encounter) => GoatMarks.GroupOf(encounter.TerritoryTypeId, encounter.IsHuntTrain, encounter.IsFateFarm);

    private static string PlayerDuration(Encounter encounter, PlayerEncounter playerEncounter)
    {
        if (encounter.IsDeepDungeonRun())
        {
            return DeepDungeonRun.TotalDuration(encounter.Id).ToDuration();
        }

        var ended = playerEncounter.Ended == 0 ? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() : playerEncounter.Ended;
        return (ended - playerEncounter.Created).ToDuration();
    }

    private static void AddCharacterEncounters(Player player, PlayerView playerView)
    {
        var markersByEncounter = YourMarkersByEncounter(player.Id);
        playerView.Encounters = EncounterService.GetEncountersForCharacter(player.ContentId)
            .Where(encounter => LocationTypeExtension.IsDutyTerritory(encounter.TerritoryTypeId))
            .Select(encounter => ToCharacterEncounterView(encounter, markersByEncounter.GetValueOrDefault(encounter.Id, [])))
            .ToList();
    }

    private static Dictionary<int, IReadOnlyList<uint>> YourMarkersByEncounter(int playerId) =>
        (PlayerEncounterService.GetPlayerEncountersByPlayer(playerId) ?? [])
            .GroupBy(playerEncounter => playerEncounter.EncounterId)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<uint>)PlayerEncounterService.VisitMarkers(group.SelectMany(playerEncounter => playerEncounter.MarkerIds).Distinct()));

    private static void AddRaids(int playerId, PlayerView playerView) =>
        playerView.FieldOpRaids = RepositoryContext.EncounterEventRepository.GetEventsWithPlayer(EncounterEventType.FieldOpRaid, playerId)
            .Select(raid => ToRaidView(raid, playerId, JobsOf(playerId, raid)))
            .OfType<PlayerEncounterView>()
            .ToList();

    private static void AddCharacterRaids(PlayerView playerView) =>
        playerView.FieldOpRaids = RepositoryContext.EncounterEventRepository.GetEventsInEncounters(EncounterEventType.FieldOpRaid, playerView.Encounters.Select(encounter => encounter.EncounterId))
            .Select(raid => ToRaidView(raid, playerView.Id, raid.YourJobIds))
            .OfType<PlayerEncounterView>()
            .ToList();

    private static List<IReadOnlyList<uint>> VisitJobs<TOwner>(IEnumerable<EventJobs<TOwner>> visitEvents) =>
        FieldOpEvents.EachVisit(visitEvents).Select(visit => (IReadOnlyList<uint>)visit.JobIds).ToList();

    private static IReadOnlyList<uint> JobsOf(int playerId, EncounterEvent raid) =>
        FieldOpEvents.Players(raid.Id).Where(eventPlayer => eventPlayer.PlayerId == playerId).Select(eventPlayer => eventPlayer.AllJobIds).FirstOrDefault() ?? [];

    private static PlayerEncounterView? ToRaidView(EncounterEvent raid, int playerId, IReadOnlyList<uint> jobIds)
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
            JobId = jobIds.FirstOrDefault(),
            JobIds = jobIds,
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
            MarkerIds = PlayerEncounterService.RaidMarkers(raid, playerId),
            Cleared = raid.Cleared,
        };
    }

    private static LocationType LocationTypeOf(uint territoryId) =>
        Sheets.Locations.TryGetValue(territoryId, out var locationData) ? locationData.LocationType : LocationType.None;

    private static PlayerEncounterView ToCharacterEncounterView(Encounter encounter, IReadOnlyList<uint> markerIds)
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
            MarkerIds = markerIds,
        };
    }

    private static void AddPlayerHistory(int playerId, PlayerView playerView)
    {
        var nameWorldHistories = PlayerChangeService.GetPlayerNameWorldHistory(playerId);
        if (nameWorldHistories.Count == 0)
        {
            playerView.PlayerNameWorldHistories = [];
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

                playerView.PlayerNameWorldHistories.Add(playerHistory);
            }
        }

        var customizedHistories = PlayerChangeService.GetPlayerCustomizeHistory(playerId);
        if (customizedHistories.Count == 0)
        {
            playerView.PlayerCustomizeHistories = [];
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

                if (playerView.PlayerCustomizeHistories.Count > 0)
                {
                    var lastAppearance = playerView.PlayerCustomizeHistories.Last();
                    if (lastAppearance.Appearance == playerHistory.Appearance)
                    {
                        continue;
                    }
                }

                playerView.PlayerCustomizeHistories.Add(playerHistory);
            }
        }
    }

    #endregion
}
