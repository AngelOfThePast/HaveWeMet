using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace HaveWeMet;

public static class SocialListService
{
    #region Properties

    // The game can send several lists or pages at once, and saving them together could make a list twice.
    private static Lock SaveTurn { get; } = new();

    #endregion

    #region Get

    public static Dictionary<SocialListType, HashSet<ulong>> ReadSocialListContentIds()
    {
        return GetSocialLists(LocalPlayerReader.ContentId).GroupBy(l => l.ListType)
                                                          .Select(g => (g.Key, ContentIds: MemberContentIds(g)))
                                                          .Where(e => e.ContentIds.Count > 0)
                                                          .ToDictionary(e => e.Key, e => e.ContentIds);
    }

    private static HashSet<ulong> MemberContentIds(IEnumerable<SocialList> lists)
    {
        return lists.SelectMany(l => RepositoryContext.SocialListMemberRepository.GetSocialListMembers(l.Id))
                    .Select(m => m.ContentId)
                    .ToHashSet();
    }

    public static List<SocialList> GetSocialLists(ulong content_id) => RepositoryContext.SocialListRepository.GetSocialLists(content_id);

    public static string GetSocialListName(SocialListType social_list_type, int list_number = 0)
    {
        var socialListName = social_list_type.ToName();
        return list_number == 0 ? socialListName : $"{socialListName} [{list_number}]";
    }

    public static string GetGroupName(Group synced_group)
    {
        var syncedList = RepositoryContext.SocialListRepository.GetSocialList(synced_group.SocialListId);
        return syncedList == null ? synced_group.Name : GetGroupName(syncedList.ContentId, syncedList.ListType, syncedList.ListNumber);
    }

    public static string GetGroupName(ulong content_id, SocialListType social_list_type, int list_number)
    {
        if (LocalPlayerService.GetLocalPlayer(content_id) == null)
        {
            return string.Empty;
        }

        var abbreviation = social_list_type.ToAbbreviation();
        var hasNumber = social_list_type == SocialListType.LinkShell || social_list_type == SocialListType.CrossWorldLinkShell;
        return $"{(hasNumber ? $"{abbreviation}#{list_number}" : abbreviation)} [{LocalPlayerService.GetLocalPlayerFullName(content_id)}]";
    }

    #endregion

    #region Update

    public static int AddOrUpdateSocialList(SocialList social_list)
    {
        if (social_list.Id == 0)
        {
            social_list.Id = RepositoryContext.SocialListRepository.CreateSocialList(social_list);
        }
        else
        {
            RepositoryContext.SocialListRepository.UpdateSocialList(social_list);
        }

        return social_list.Id;
    }

    public static Group ResetGroupName(Group synced_group)
    {
        synced_group.Name = GetGroupName(synced_group);
        ServiceContext.GroupService.UpdateGroup(synced_group);
        return synced_group;
    }

    public static void HandleMembersList(SocialListType list_type, List<SocialListMemberData> toad_members, ushort list_number = 0, ushort page = 0, ushort page_count = 0)
    {
        var yourContentId = LocalPlayerReader.ContentId;
        var dataCenterId = Sheets.WorldLookup.GetValueOrDefault(LocalPlayerReader.HomeWorldId)?.DataCenterId ?? 0;
        if (yourContentId == 0 || dataCenterId == 0)
        {
            Plugin.PluginLog.Warning($"[Social Lists] Your character isn't loaded, so the {list_type} list was not saved.");
            return;
        }

        var members = toad_members.Where(m => m.ContentId != yourContentId)
                                  .ToList();
        var receivedList = new ReceivedList(yourContentId, dataCenterId, list_type, list_number, page, page_count, members);
        Task.Run(() => SafeAction.Run(() => SaveInTurn(receivedList), $"Failed to save the {list_type} list."));
    }

    private static void SaveInTurn(ReceivedList received_list)
    {
        lock (SaveTurn)
        {
            SaveReceivedList(received_list);
        }
    }

    private static void SaveReceivedList(ReceivedList received_list)
    {
        var socialList = FindList(received_list) ?? CreateList(received_list);
        if (socialList.Id == 0)
        {
            Plugin.PluginLog.Warning($"[Social Lists] Failed to create the {received_list.Type} list.");
            return;
        }

        if (received_list.Type == SocialListType.FreeCompany)
        {
            socialList.PageLastUpdated[received_list.Page] = Clock.Now;
            socialList.PageCount = received_list.PageCount;
            RepositoryContext.SocialListRepository.UpdateSocialList(socialList);
        }

        SaveMembers(socialList, received_list);
        DeleteMissingMembers(socialList, received_list);
        AssignGroups(socialList, SavePlayers(socialList));
    }

    private static SocialList? FindList(ReceivedList received_list)
    {
        if (received_list.Type != SocialListType.CrossWorldLinkShell)
        {
            return RepositoryContext.SocialListRepository.GetSocialList(received_list.YourContentId, received_list.Type, received_list.Number);
        }

        var physicalDataCenter = Sheets.GetPhysicalDataCenterKey(received_list.DataCenterId);
        var linkShell = RepositoryContext.SocialListRepository.GetSocialList(received_list.YourContentId, received_list.Type, received_list.Number, physicalDataCenter);
        if (linkShell != null)
        {
            return linkShell;
        }

        var savedByLogicalDataCenter = RepositoryContext.SocialListRepository.GetSocialList(received_list.YourContentId, received_list.Type, received_list.Number, received_list.DataCenterId);
        if (savedByLogicalDataCenter != null)
        {
            savedByLogicalDataCenter.DataCenterId = physicalDataCenter;
            RepositoryContext.SocialListRepository.UpdateSocialList(savedByLogicalDataCenter);
        }

        return savedByLogicalDataCenter;
    }

    private static SocialList CreateList(ReceivedList received_list)
    {
        var isCrossWorld = received_list.Type == SocialListType.CrossWorldLinkShell;
        var newList = new SocialList
        {
            ContentId = received_list.YourContentId,
            ListType = received_list.Type,
            ListNumber = isCrossWorld || received_list.Type == SocialListType.LinkShell ? received_list.Number : (ushort)0,
            DataCenterId = isCrossWorld ? Sheets.GetPhysicalDataCenterKey(received_list.DataCenterId) : 0,
        };
        newList.Id = RepositoryContext.SocialListRepository.CreateSocialList(newList);
        return newList;
    }

    private static void SaveMembers(SocialList social_list, ReceivedList received_list)
    {
        var savedMembers = RepositoryContext.SocialListMemberRepository.GetSocialListMembers(social_list.Id);
        foreach (var toadMember in received_list.Members)
        {
            var savedMember = savedMembers.FirstOrDefault(m => IsSameMember(m, toadMember));
            var receivedMember = new SocialListMember
            {
                Id = savedMember?.Id ?? 0,
                SocialListId = social_list.Id,
                ContentId = toadMember.ContentId,
                Key = PlayerKeyBuilder.Build(toadMember.Name, toadMember.HomeWorld),
                Name = toadMember.Name,
                WorldId = toadMember.HomeWorld,
                PageNumber = received_list.Page,
            };
            if (savedMember == null)
            {
                RepositoryContext.SocialListMemberRepository.CreateSocialListMember(receivedMember);
            }
            else if (savedMember.Key != receivedMember.Key || savedMember.PageNumber != receivedMember.PageNumber)
            {
                RepositoryContext.SocialListMemberRepository.UpdateSocialListMember(receivedMember);
            }
        }
    }

    // The blacklist has no content IDs, so its members are told apart by name and world.
    private static bool IsSameMember(SocialListMember saved_member, SocialListMemberData received_member)
    {
        return received_member.ContentId == 0
            ? saved_member.Key == PlayerKeyBuilder.Build(received_member.Name, received_member.HomeWorld)
            : saved_member.ContentId == received_member.ContentId;
    }

    private static void DeleteMissingMembers(SocialList social_list, ReceivedList received_list)
    {
        var isPaged = received_list.Type == SocialListType.FreeCompany;
        var missingMembers = RepositoryContext.SocialListMemberRepository.GetSocialListMembers(social_list.Id)
                                                                         .Where(m => (m.PageNumber == received_list.Page && !received_list.Members.Any(r => IsSameMember(m, r))) || (isPaged && m.PageNumber > received_list.PageCount));
        foreach (var missingMember in missingMembers)
        {
            Plugin.PluginLog.Verbose($"[Social Lists] Removing member {missingMember.Name} from page {missingMember.PageNumber}");
            RepositoryContext.SocialListMemberRepository.DeleteSocialListMember(missingMember.Id);
        }
    }

    private static List<Player> SavePlayers(SocialList social_list)
    {
        var players = new List<Player>();
        foreach (var member in RepositoryContext.SocialListMemberRepository.GetSocialListMembers(social_list.Id))
        {
            var memberPlayer = ServiceContext.PlayerDataService.GetPlayer(member.ContentId, member.Name, member.WorldId);
            if (memberPlayer == null && social_list.AddPlayers && !string.IsNullOrEmpty(member.Name))
            {
                PlayerTrackingService.CreateNewPlayer(member.Name, member.WorldId, member.ContentId, false);
                memberPlayer = ServiceContext.PlayerDataService.GetPlayer(member.ContentId, member.Name, member.WorldId);
            }
            else if (memberPlayer?.ContentId == 0)
            {
                memberPlayer.ContentId = member.ContentId;
                ServiceContext.PlayerDataService.UpdatePlayer(memberPlayer);
            }

            if (memberPlayer != null)
            {
                players.Add(memberPlayer);
            }
        }

        return players;
    }

    private static void AssignGroups(SocialList social_list, List<Player> players)
    {
        var assignments = social_list.DefaultGroupIds.Select(g => new GroupAssignment(g, GroupSource.SocialListDefault(social_list.Id)))
                                                     .ToList();
        if (social_list.SyncWithGroup)
        {
            var syncedGroup = GetOrCreateSyncedGroup(social_list);
            if (syncedGroup == null)
            {
                Plugin.PluginLog.Warning("[Social Lists] Failed to create the synced group.");
                return;
            }

            RemoveFormerMembers(social_list, syncedGroup, players);
            assignments.Add(new GroupAssignment(syncedGroup.Id, GroupSource.SocialListSync(social_list.Id)));
        }
        else
        {
            DeleteSyncedGroup(social_list.Id);
        }

        if (assignments.Count > 0)
        {
            PlayerGroupService.AssignGroupsToPlayers(players, assignments);
        }
    }

    private static Group? GetOrCreateSyncedGroup(SocialList social_list)
    {
        if (ServiceContext.GroupService.GetSyncedGroup(social_list.Id) == null)
        {
            ServiceContext.GroupService.CreateGroup(GetGroupName(social_list.ContentId, social_list.ListType, social_list.ListNumber), social_list.Id);
        }

        return ServiceContext.GroupService.GetSyncedGroup(social_list.Id);
    }

    private static void RemoveFormerMembers(SocialList social_list, Group synced_group, List<Player> players)
    {
        var memberIds = players.Select(p => p.Id)
                               .ToHashSet();
        foreach (var formerMember in ServiceContext.PlayerCacheService.GetGroupPlayers(synced_group.Id).Where(p => !memberIds.Contains(p.Id)))
        {
            Plugin.PluginLog.Verbose($"[Social Lists] Removing player {formerMember.Name} from synced group {synced_group.Id}");
            PlayerGroupService.RemoveSourceFromPlayer(formerMember.Id, synced_group.Id, GroupSource.SocialListSync(social_list.Id));
        }
    }

    #endregion

    #region Delete

    public static void DeleteSocialLists(ulong local_player_content_id)
    {
        foreach (var listToDelete in RepositoryContext.SocialListRepository.GetSocialLists(local_player_content_id))
        {
            DeleteSyncedGroup(listToDelete.Id);
            foreach (var defaultGroupId in listToDelete.DefaultGroupIds)
            {
                PlayerGroupService.ConvertSourceToManual(defaultGroupId, GroupSource.SocialListDefault(listToDelete.Id));
            }

            RepositoryContext.SocialListMemberRepository.DeleteSocialListMembers(listToDelete.Id);
            RepositoryContext.SocialListRepository.DeleteSocialList(listToDelete.Id);
        }
    }

    public static void DeleteSyncedGroup(int social_list_id)
    {
        var syncedGroup = ServiceContext.GroupService.GetSyncedGroup(social_list_id);
        if (syncedGroup != null)
        {
            ServiceContext.GroupService.DeleteGroup(syncedGroup);
        }
    }

    #endregion

    #region Nested Classes

    private record ReceivedList(ulong YourContentId, uint DataCenterId, SocialListType Type, ushort Number, ushort Page, ushort PageCount, List<SocialListMemberData> Members);

    #endregion
}
