using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HaveWeMet;

public class SocialListService
{
    #region Methods

    public static void HandleMembersList(SocialListType list_type, List<SocialListMemberData> toad_members, ushort list_number = 0, ushort page = 0, ushort page_count = 0)
    {
        Plugin.PluginLog.Verbose($"Entering SocialListService.HandleMembersList: {list_type}");

        // get content id
        var localPlayerContentId = Plugin.PlayerState.ContentId;
        if (localPlayerContentId == 0)
        {
            Plugin.PluginLog.Warning("HandleMembersList: LocalContentId is 0");
            return;
        }

        // get local player
        var localPlayer = Plugin.ClientStateHandler.GetLocalPlayer();
        if (localPlayer == null)
        {
            Plugin.PluginLog.Warning("HandleMembersList: LocalPlayer is null");
            return;
        }

        // kick off rest of processing async
        Task.Run(() => HandleMembersListInternal(list_type, toad_members, list_number, page, page_count, localPlayer, localPlayerContentId));
    }

    private static SocialList? GetCrossWorldLinkShell(ulong content_id, ushort list_number, uint logical_data_center, uint physical_data_center)
    {
        var current = RepositoryContext.SocialListRepository.GetSocialList(content_id, SocialListType.CrossWorldLinkShell, list_number, physical_data_center);
        if (current != null)
        {
            return current;
        }

        // lists saved before cwls moved to physical data centers are keyed by the logical data center
        var legacy = RepositoryContext.SocialListRepository.GetSocialList(content_id, SocialListType.CrossWorldLinkShell, list_number, logical_data_center);
        if (legacy == null)
        {
            return null;
        }

        legacy.DataCenterId = physical_data_center;
        RepositoryContext.SocialListRepository.UpdateSocialList(legacy);
        return legacy;
    }

    private static void HandleMembersListInternal(SocialListType list_type, List<SocialListMemberData> toad_members, ushort list_number, ushort page, ushort page_count, LocalPlayerData local_player, ulong local_player_content_id)
    {
         // get data center
        var dataCenter = Sheets.WorldLookup.Values.FirstOrDefault(x => x.Id == local_player.HomeWorld)?.DataCenterId ?? 0;
        if (dataCenter == 0)
        {
            Plugin.PluginLog.Warning("HandleMembersList: DataCenter is 0");
            return;
        }

        // retrieve or create social list
        // use dc for cwls since you have a different set per dc
        Plugin.PluginLog.Verbose($"HandleMembersList: Retrieving social list for {local_player_content_id} {list_type} {list_number}");
        var physicalDataCenter = Sheets.GetPhysicalDataCenterKey(dataCenter);
        var socialList = list_type != SocialListType.CrossWorldLinkShell ?
            RepositoryContext.SocialListRepository.GetSocialList(local_player_content_id, list_type, list_number) :
            GetCrossWorldLinkShell(local_player_content_id, list_number, dataCenter, physicalDataCenter);

        // check if list already exists
        if (socialList == null)
        {
            // create new list
            socialList = new SocialList { ContentId = local_player_content_id, ListType = list_type, };

            // set list number for ls / cwls
            if (list_type is SocialListType.LinkShell or SocialListType.CrossWorldLinkShell)
            {
                socialList.ListNumber = list_number;
            }

            // set data center for cwls
            if (list_type == SocialListType.CrossWorldLinkShell)
            {
                socialList.DataCenterId = physicalDataCenter;
            }

            // set and verify id
            socialList.Id = RepositoryContext.SocialListRepository.CreateSocialList(socialList);
            if (socialList.Id == 0)
            {
                Plugin.PluginLog.Warning("HandleMembersList: Failed to create social list");
                return;
            }
        }

        // update page fields for FC
        else if (list_type == SocialListType.FreeCompany)
        {
            var currentTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (socialList.PageLastUpdated.TryGetValue(page, out _))
            {
                socialList.PageLastUpdated[page] = currentTime;
            }
            else
            {
                socialList.PageLastUpdated.TryAdd(page, currentTime);
            }

            socialList.PageCount = page_count;
            RepositoryContext.SocialListRepository.UpdateSocialList(socialList);
        }

        // get synced category
        var syncedCategory = ServiceContext.CategoryService.GetSyncedCategory(socialList.Id);

        // retrieve existing members
        Plugin.PluginLog.Verbose($"HandleMembersList: Retrieving existing members for {socialList.Id}");
        var existingMembers = RepositoryContext.SocialListMemberRepository.GetSocialListMembers(socialList.Id);

        // remove self
        toad_members.RemoveAll(x => x.ContentId == local_player_content_id);

        // loop through incoming list
        Plugin.PluginLog.Verbose($"HandleMembersList: Looping through {toad_members.Count} members");
        foreach (var toadMember in toad_members)
        {
            // check if new or existing
            var existingMember = existingMembers.FirstOrDefault(x => x.ContentId == toadMember.ContentId);
            var memberKey = PlayerKeyBuilder.Build(toadMember.Name, toadMember.HomeWorld);
            if (existingMember != null)
            {
                // update existing if name/world changed
                if (!existingMember.Key.Equals(memberKey))
                {
                    existingMember.Key = memberKey;
                    existingMember.Name = toadMember.Name;
                    existingMember.WorldId = toadMember.HomeWorld;
                    existingMember.PageNumber = page;
                }
            }
            else
            {
                // create new member
                var newMember = new SocialListMember
                {
                    SocialListId = socialList.Id,
                    ContentId = toadMember.ContentId,
                    Key = memberKey,
                    Name = toadMember.Name,
                    WorldId = toadMember.HomeWorld,
                    PageNumber = page,
                };

                RepositoryContext.SocialListMemberRepository.CreateSocialListMember(newMember);
            }
        }

        // get all current members for list
        Plugin.PluginLog.Verbose($"HandleMembersList: Retrieving all members for {socialList.Id}");
        var socialListMembers = RepositoryContext.SocialListMemberRepository.GetSocialListMembers(socialList.Id, page);

        // remove members that are no longer in list
        Plugin.PluginLog.Verbose($"HandleMembersList: Looping through {socialListMembers.Count} members");
        foreach (var socialListMember in socialListMembers)
        {
            var toadMember = toad_members.FirstOrDefault(x => x.ContentId == socialListMember.ContentId);
            if (toadMember == null)
            {
                Plugin.PluginLog.Verbose($"HandleMembersList: Removing member {socialListMember.Name} from page {socialListMember.PageNumber}");
                RepositoryContext.SocialListMemberRepository.DeleteSocialListMember(socialListMember.Id);
            }
        }

        // remove members from deleted pages for FC
        Plugin.PluginLog.Verbose($"HandleMembersList: Removing members from deleted pages");
        if (list_type == SocialListType.FreeCompany)
        {
            var fcList = RepositoryContext.SocialListRepository.GetSocialList(local_player_content_id, SocialListType.FreeCompany);
            if (fcList != null)
            {
                var fcMembers = RepositoryContext.SocialListMemberRepository.GetSocialListMembers(fcList.Id);
                foreach (var fcMember in fcMembers)
                {
                    if (fcMember.PageNumber > socialList.PageCount)
                    {
                        Plugin.PluginLog.Verbose($"HandleMembersList: Removing FC member {fcMember.Name} from page {fcMember.PageNumber}");
                        RepositoryContext.SocialListMemberRepository.DeleteSocialListMember(fcMember.Id);
                    }
                }
            }
        }

        // get fresh copy
        Plugin.PluginLog.Verbose($"HandleMembersList: Retrieving fresh copy of social list");
        socialList = list_type != SocialListType.CrossWorldLinkShell ?
            RepositoryContext.SocialListRepository.GetSocialList(local_player_content_id, list_type, list_number) :
            RepositoryContext.SocialListRepository.GetSocialList(local_player_content_id, list_type, list_number, dataCenter);

        if (socialList == null)
        {
            Plugin.PluginLog.Warning("HandleMembersList: Failed to retrieve social list");
            return;
        }
        socialListMembers = RepositoryContext.SocialListMemberRepository.GetSocialListMembers(socialList.Id);

        // add / update players
        Plugin.PluginLog.Verbose($"HandleMembersList: Adding / updating players");
        var players = new List<Player>();
        foreach (var socialListMember in socialListMembers)
        {
            var player = ServiceContext.PlayerDataService.GetPlayer(socialListMember.ContentId, socialListMember.Name, socialListMember.WorldId);
            if (player == null)
            {
                if (socialList.AddPlayers)
                {
                    if (string.IsNullOrEmpty(socialListMember.Name))
                    {
                        continue;
                    }

                    PlayerProcessService.CreateNewPlayer(socialListMember.Name, socialListMember.WorldId, socialListMember.ContentId, false);
                    player = ServiceContext.PlayerDataService.GetPlayer(socialListMember.ContentId, socialListMember.Name, socialListMember.WorldId);
                }
            }
            else if (player.ContentId == 0)
            {
                player.ContentId = socialListMember.ContentId;
                ServiceContext.PlayerDataService.UpdatePlayer(player);
            }

            if (player != null)
            {
                players.Add(player);
            }
        }

        var assignments = new List<GroupAssignment>();

        // sync with dynamic category
        Plugin.PluginLog.Verbose($"HandleMembersList: Syncing with dynamic category");
        if (socialList.SyncWithCategory)
        {
            if (syncedCategory == null)
            {
                ServiceContext.CategoryService.CreateCategory(GetCategoryName(local_player_content_id, list_type, list_number), socialList.Id);
                syncedCategory = ServiceContext.CategoryService.GetSyncedCategory(socialList.Id);

                if (syncedCategory == null)
                {
                    Plugin.PluginLog.Warning("HandleMembersList: Failed to create synced category");
                    return;
                }
            }

            // Remove stale players
            var playersInCategory = ServiceContext.PlayerCacheService.GetCategoryPlayers(syncedCategory.Id);
            foreach (var player in playersInCategory)
            {
                if (!players.Contains(player))
                {
                    Plugin.PluginLog.Verbose($"HandleMembersList: Removing player {player.Name} from dynamic category {syncedCategory.Id}");
                    PlayerCategoryService.RemoveSourceFromPlayer(player.Id, syncedCategory.Id, GroupSource.SocialListSync(socialList.Id));
                }
            }

            assignments.Add(new GroupAssignment(syncedCategory.Id, GroupSource.SocialListSync(socialList.Id)));
        }
        else if (syncedCategory != null)
        {
            ServiceContext.CategoryService.DeleteCategory(syncedCategory);
        }

        Plugin.PluginLog.Verbose($"HandleMembersList: Adding to default categories");
        assignments.AddRange(socialList.DefaultCategoryIds.Select(c => new GroupAssignment(c, GroupSource.SocialListDefault(socialList.Id))));

        if (assignments.Count > 0)
        {
            PlayerCategoryService.AssignCategoriesToPlayers(players, assignments);
        }
    }

    public static Dictionary<SocialListType, HashSet<ulong>> ReadSocialListContentIds()
    {
        return GetSocialLists(Plugin.PlayerState.ContentId)
            .GroupBy(l => l.ListType)
            .Select(l => (l.Key, ContentIds: MemberContentIds(l)))
            .Where(e => e.ContentIds.Count > 0)
            .ToDictionary(e => e.Key, e => e.ContentIds);
    }

    private static HashSet<ulong> MemberContentIds(IEnumerable<SocialList> lists)
    {
        return lists.SelectMany(l => RepositoryContext.SocialListMemberRepository.GetSocialListMembers(l.Id))
                    .Select(m => m.ContentId)
                    .ToHashSet();
    }

    public static List<SocialList> GetSocialLists(ulong content_id)
    {
        return RepositoryContext.SocialListRepository.GetSocialLists(content_id);
    }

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

    public static string GetSocialListName(SocialListType social_list_type, int list_number = 0)
    {
        var socialListName = social_list_type.ToLocalizedString();
        return list_number == 0 ? socialListName : $"{socialListName} [{list_number}]";
    }

    public static Category ResetCategoryName(Category synced_category)
    {
        synced_category.Name = GetCategoryName(synced_category);
        ServiceContext.CategoryService.UpdateCategory(synced_category);
        return synced_category;
    }

    public static string GetCategoryName(Category synced_category)
    {
        var syncedList = RepositoryContext.SocialListRepository.GetSocialList(synced_category.SocialListId);
        return syncedList == null ? synced_category.Name : GetCategoryName(syncedList.ContentId, syncedList.ListType, syncedList.ListNumber);
    }

    public static string GetCategoryName(ulong content_id, SocialListType social_list_type, int list_number)
    {
        var listOwner = LocalPlayerService.GetLocalPlayer(content_id);
        if (listOwner == null)
        {
            return string.Empty;
        }

        var playerName = LocalPlayerService.GetLocalPlayerFullName(content_id);
        var socialListTypeAbbreviation = social_list_type.ToAbrLocalizedString();

        switch (social_list_type)
        {
            case SocialListType.None:
            case SocialListType.FriendList:
            case SocialListType.BlackList:
            case SocialListType.FreeCompany:
                return $"{socialListTypeAbbreviation} [{playerName}]";
            case SocialListType.LinkShell:
            case SocialListType.CrossWorldLinkShell:
                return $"{socialListTypeAbbreviation}#{list_number} [{playerName}]";
            default:
                throw new ArgumentOutOfRangeException(nameof(social_list_type), social_list_type, null);
        }
    }

    public static void DeleteSocialLists(ulong local_player_content_id)
    {
        var socialLists = RepositoryContext.SocialListRepository.GetSocialLists(local_player_content_id);
        foreach (var listToDelete in socialLists)
        {
            var syncedCategory = ServiceContext.CategoryService.GetSyncedCategory(listToDelete.Id);
            if (syncedCategory != null)
            {
                ServiceContext.CategoryService.DeleteCategory(syncedCategory);
            }

            foreach (var defaultCategoryId in listToDelete.DefaultCategoryIds)
            {
                PlayerCategoryService.ConvertSourceToManual(defaultCategoryId, GroupSource.SocialListDefault(listToDelete.Id));
            }

            RepositoryContext.SocialListMemberRepository.DeleteSocialListMembers(listToDelete.Id);
            RepositoryContext.SocialListRepository.DeleteSocialList(listToDelete.Id);
        }
    }

    public static void DeleteSyncedCategory(int social_list_id)
    {
        var syncedCategory = ServiceContext.CategoryService.GetSyncedCategory(social_list_id);
        if (syncedCategory != null)
        {
            ServiceContext.CategoryService.DeleteCategory(syncedCategory);
        }
    }

    #endregion
}
