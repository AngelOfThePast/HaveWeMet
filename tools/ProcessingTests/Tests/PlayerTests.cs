using HaveWeMet;

namespace ProcessingTests;

public static class PlayerTests
{
    private const uint HellOnRails = 1308;
    private const uint Everkeep = 1201;
    private const uint SealRock = 431;
    private const uint OtherWorld = 57;
    private const uint RedColor = 17;
    private const uint BlueColor = 37;

    [Rule("Someone who changed name and world is still the same player, with their old name kept")]
    public static void Renamed(PretendPlay play)
    {
        play.Run(HellOnRails, true, ["Old Name"]);
        var renamed = play.Person("Old Name");
        renamed.Name = "New Name";
        renamed.HomeWorld = OtherWorld;
        play.Enter(Everkeep);
        play.Update([renamed]);
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.Expect("players", 1, play.Count("players"));
        play.ExpectTimesSeen("Old Name", 2);
        var player = play.Known("Old Name");
        play.Expect("name now", "New Name", player.Name);
        play.Expect("names before", "Old Name", PlayerHistoryService.GetPreviousNames(player.Id, player.Name));
        play.Expect("worlds before", Sheets.GetWorldNameById(PretendPlay.HomeWorld), PlayerHistoryService.GetPreviousWorlds(player.Id, player.WorldName()));
    }

    [Rule("In every sort order, someone who changes name or is seen again is listed once, and gone once deleted")]
    public static void ListedOnce(PretendPlay play)
    {
        foreach (var order in Enum.GetValues<PlayerSortOrder>())
        {
            play.Settings.PlayerSortOrder = order;
            ServiceContext.PlayerCacheService.Resort();
            string[] names = [$"Anna {order}", $"Bella {order}", $"Carla {order}", $"Dora {order}", $"Emma {order}", $"Fiona {order}"];
            play.Run(HellOnRails, true, names);
            play.Run(Everkeep, true, names[..2]);
            var renamed = play.Person(names[0]);
            renamed.Name = $"Zoe {order}";
            play.Enter(HellOnRails);
            play.Update([renamed]);
            play.Enter(PretendPlay.LimsaLowerDecks);
            play.See();
            var listed = ServiceContext.PlayerCacheService.GetAllPlayers(0, int.MaxValue, string.Empty, SearchType.Contains);
            play.Expect($"people listed by {order}", play.Count("players"), listed.Count);
            foreach (var name in names)
            {
                ServiceContext.PlayerDataService.DeletePlayer(play.Known(name).Id);
            }

            play.Expect($"people left by {order}", 0, ServiceContext.PlayerCacheService.GetAllPlayersCount());
        }
    }

    [Rule("Deleting an encounter lowers times seen for good, even for someone seen again before the player list has loaded")]
    public static void SeenWhileDeleting(PretendPlay play)
    {
        play.Run(HellOnRails, true, ["Busy Friend"]);
        play.Run(Everkeep, true, ["Busy Friend"]);
        play.Enter(HellOnRails);
        RepositoryContext.EncounterRepository.DeleteEncountersWithRelations([(int)play.Number("SELECT MIN(id) FROM encounters")]);
        play.See("Busy Friend");
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.See();
        ServiceContext.PlayerCacheService.LoadPlayers();
        play.ExpectTimesSeen("Busy Friend", 2);
        play.Expect("saved times seen", 2, play.Number("SELECT seen_count FROM players WHERE name = 'Busy Friend'"));
    }

    [Rule("Deleting one person's meeting lowers their times seen, and nobody else's")]
    public static void DeleteOneMeeting(PretendPlay play)
    {
        play.Run(HellOnRails, true, ["Party Friend", "Other Friend"]);
        play.Run(Everkeep, true, ["Party Friend", "Other Friend"]);
        PlayerEncounterService.DeletePlayerEncounter((int)play.Number("SELECT MIN(pe.id) FROM player_encounters pe JOIN players p ON p.id = pe.player_id WHERE p.name = 'Party Friend'"));
        play.WaitUntil("the player list loading again", () => play.Known("Party Friend").SeenCount == 1);
        play.ExpectTimesSeen("Party Friend", 1);
        play.ExpectTimesSeen("Other Friend", 2);
    }

    [Rule("Someone new who took an old player's name is a different player")]
    public static void TakenName(PretendPlay play)
    {
        play.Run(HellOnRails, true, ["Same Name"]);
        var taken = play.Person("Somebody Else");
        taken.Name = "Same Name";
        play.Enter(Everkeep);
        play.Update([taken]);
        play.Expect("players", 2, play.Count("players WHERE name = 'Same Name'"));
        play.ExpectTimesSeen("Same Name", 1);
    }

    [Rule("A changed look is kept in their history, and the same look isn't")]
    public static void Appearance(PretendPlay play)
    {
        play.Run(HellOnRails, true, ["Fantasia Fan"]);
        play.Run(Everkeep, true, ["Fantasia Fan"]);
        play.Expect("looks after the same look", 0, play.Count("player_customize_histories"));
        var changed = play.Person("Fantasia Fan");
        changed.Customize = [.. Enumerable.Repeat((byte)4, 26)];
        play.Enter(HellOnRails);
        play.Update([changed]);
        play.Expect("looks after a new one", 1, play.Count("player_customize_histories"));
    }

    [Rule("Meeting someone gives them the tags of their class and the duty, once")]
    public static void DefaultTags(PretendPlay play)
    {
        play.Run(HellOnRails, true, ["Tagged Healer"]);
        play.Run(HellOnRails, true, ["Tagged Healer"]);
        var tags = play.Known("Tagged Healer").AssignedTags;
        play.Expect("class tags", 1, tags.Count(t => t.Type == TagType.Job && t.GameId == PretendPlay.WhiteMage));
        play.Expect("duty tags", 1, tags.Count(t => t.Type == TagType.Duty && t.GameId == HellOnRails));
        play.Expect("saved tags", tags.Count, play.Count("player_tags"));
    }

    [Rule("Deleting a tag of yours takes it off everyone, and built-in tags can't be deleted")]
    public static void DeleteTag(PretendPlay play)
    {
        play.Run(HellOnRails, true, ["Tagged Healer"]);
        var player = play.Known("Tagged Healer");
        ServiceContext.TagService.CreateTag("Great Healer");
        var tag = ServiceContext.TagService.GetTagByName("Great Healer")!;
        PlayerTagService.AssignTag(player.Id, tag.Id);
        play.Expect("tagged players", 1, play.Count($"player_tags WHERE tag_id = {tag.Id}"));
        ServiceContext.TagService.DeleteTag(tag);
        play.Expect("tagged players after deleting", 0, play.Count($"player_tags WHERE tag_id = {tag.Id}"));
        var builtIn = ServiceContext.TagService.GetDefaultTag(TagType.Job, PretendPlay.WhiteMage)!;
        ServiceContext.TagService.DeleteTag(builtIn);
        play.Expect("built-in tags left", 1, play.Count($"tags WHERE id = {builtIn.Id}"));
    }

    [Rule("New players join the default groups of the duty they were met in")]
    public static void DefaultGroups(PretendPlay play)
    {
        var (everyone, extremes) = (NewGroup("Everyone"), NewGroup("Extremes"));
        play.Settings.Content.DefaultCategoryIds = [everyone.Id];
        play.Settings.DutyTypeSettings[DutyCategory.ExtremeTrial] = new DutySettingsLayer { DefaultCategoryIds = [extremes.Id] };
        play.Run(HellOnRails, true, ["Extreme Friend"]);
        play.WaitUntil("joining the group of extremes", () => IsIn(play, "Extreme Friend", extremes));
        play.Expect("in the group for every duty", false, IsIn(play, "Extreme Friend", everyone));
    }

    [Rule("Someone in a group for two reasons stays until both are gone")]
    public static void TwoReasons(PretendPlay play)
    {
        var group = NewGroup("Friends");
        play.Run(HellOnRails, true, ["Double Friend"]);
        var player = play.Known("Double Friend");
        PlayerGroupService.AssignGroupToPlayer(player.Id, group.Id, GroupSource.Manual);
        PlayerGroupService.AssignGroupToPlayer(player.Id, group.Id, GroupSource.HuntDefault);
        play.WaitUntil("both reasons", () => play.Known("Double Friend").GroupLinks.Count == 2);
        PlayerGroupService.RemoveSourceFromPlayer(player.Id, group.Id, GroupSource.HuntDefault);
        play.WaitUntil("one reason left", () => play.Known("Double Friend").GroupLinks.Count == 1);
        play.Expect("in the group", true, IsIn(play, "Double Friend", group));
        PlayerGroupService.RemoveSourceFromPlayer(player.Id, group.Id, GroupSource.Manual);
        play.WaitUntil("leaving the group", () => !IsIn(play, "Double Friend", group));
    }

    [Rule("The highest group decides the name color, and a player's own color beats it")]
    public static void Colors(PretendPlay play)
    {
        var (high, low) = (ColoredGroup("High", RedColor), ColoredGroup("Low", BlueColor));
        play.Run(HellOnRails, true, ["Colorful Friend"]);
        var player = play.Known("Colorful Friend");
        PlayerGroupService.AssignGroupsToPlayer(player.Id, [low.Id, high.Id], GroupSource.Manual);
        play.WaitUntil("joining both", () => play.Known("Colorful Friend").AssignedGroups.Count == 2);
        play.Expect("color from groups", RedColor, PlayerConfigService.GetNameColor(play.Known("Colorful Friend")));
        ServiceContext.GroupService.ReorderSettingsGroups([low.Id, high.Id]);
        play.Expect("color once reordered", BlueColor, PlayerConfigService.GetNameColor(play.Known("Colorful Friend")));
        PlayerBatchChanges.SetNameColor([player.Id], RedColor);
        play.Expect("their own color", RedColor, PlayerConfigService.GetNameColor(play.Known("Colorful Friend")));
    }

    [Rule("Deleting a group takes everyone out and leaves the players")]
    public static void DeleteGroup(PretendPlay play)
    {
        var group = NewGroup("Short Lived");
        play.Settings.HuntDefaultGroupIds = [group.Id];
        play.Settings.FateDefaultGroupIds = [group.Id];
        play.Settings.FieldOps.DefaultGroupIds = [group.Id];
        play.Settings.Pvp.DefaultGroupIds = [group.Id];
        play.Run(HellOnRails, true, ["Grouped Friend"]);
        PlayerGroupService.AssignGroupToPlayer(play.Known("Grouped Friend").Id, group.Id, GroupSource.Manual);
        play.WaitUntil("joining", () => IsIn(play, "Grouped Friend", group));
        ServiceContext.GroupService.DeleteGroup(group);
        play.WaitUntil("leaving", () => ServiceContext.GroupService.GetGroup(group.Id) == null && !IsIn(play, "Grouped Friend", group));
        play.Expect("saved members", 0, play.Count($"player_group_sources WHERE category_id = {group.Id}"));
        play.Expect("default groups left", 0, play.Settings.HuntDefaultGroupIds.Count + play.Settings.FateDefaultGroupIds.Count + play.Settings.FieldOps.DefaultGroupIds.Count + play.Settings.Pvp.DefaultGroupIds.Count);
        play.ExpectOnPlayerList("Grouped Friend", true);
    }

    [Rule("A clear hands out its groups, tags and color, and a wipe doesn't")]
    public static void ClearRewards(PretendPlay play)
    {
        var group = NewGroup("Cleared With");
        ServiceContext.TagService.CreateTag("Clear Crew");
        var tag = ServiceContext.TagService.GetTagByName("Clear Crew")!;
        play.Settings.DutySettings[HellOnRails] = new DutySettingsLayer { UseClearSettings = true, ClearedCategoryIds = [group.Id], ClearedTagIds = [tag.Id], ClearedPlayerColorId = RedColor };
        play.Run(HellOnRails, false, ["Wiped Friend"], wipes: 2);
        play.Run(HellOnRails, true, ["Cleared Friend"]);
        play.WaitUntil("joining the group", () => IsIn(play, "Cleared Friend", group));
        play.Expect("tag from the clear", true, play.Known("Cleared Friend").AssignedTags.Any(t => t.Id == tag.Id));
        play.Expect("color from the clear", RedColor, PlayerConfigService.GetNameColor(play.Known("Cleared Friend")));
        play.Expect("group without a clear", false, IsIn(play, "Wiped Friend", group));
        play.Expect("tag without a clear", false, play.Known("Wiped Friend").AssignedTags.Any(t => t.Id == tag.Id));
    }

    [Rule("The search finds names, worlds, tags and notes, and ! leaves people out")]
    public static void Search(PretendPlay play)
    {
        play.Run(HellOnRails, true, ["Alpha Healer", "Beta Tank"]);
        ServiceContext.PlayerDataService.UpdatePlayerNotes(play.Known("Beta Tank").Id, "never stops talking");
        ExpectFound(play, "alpha", "Alpha Healer");
        ExpectFound(play, "!alpha", "Beta Tank");
        ExpectFound(play, "notes:*talking*", "Beta Tank");
        ExpectFound(play, "notes:!*talking*", "Alpha Healer");
        ExpectFound(play, $"world:{Sheets.GetWorldNameById(PretendPlay.HomeWorld)}", "Alpha Healer", "Beta Tank");
        ExpectFound(play, "tank world:nowhere");
    }

    [Rule("The times seen filter counts a run group once and can be set per type")]
    public static void SeenFilter(PretendPlay play)
    {
        play.Run(HellOnRails, true, ["Farm Leader"], "Farm Leader");
        play.Run(HellOnRails, true, ["Farm Leader"], "Farm Leader");
        play.Run(Everkeep, true, ["Regular Friend"]);
        play.Run(HellOnRails, true, ["Regular Friend"]);
        play.Settings.FilterByTimesSeen = true;
        play.Settings.HideSeenFewerThan = 2;
        play.ForgetGroups();
        ServiceContext.PlayerCacheService.InvalidatePlayerGroups();
        ExpectFound(play, string.Empty, "Regular Friend");
        play.Settings.FilterTimesSeenByContent = true;
        play.Settings.ContentSeenMinimums = new() { [DutyCategory.ExtremeTrial] = 1 };
        ServiceContext.PlayerCacheService.InvalidatePlayerGroups();
        ExpectFound(play, string.Empty, "Farm Leader", "Regular Friend");
    }

    [Rule("Deleting a player removes everything about them and nobody else")]
    public static void DeletePlayer(PretendPlay play)
    {
        play.Run(HellOnRails, true, ["Forgotten One", "Kept One"]);
        var player = play.Known("Forgotten One");
        ServiceContext.PlayerDataService.DeletePlayer(player.Id);
        play.ExpectOnPlayerList("Forgotten One", false);
        play.Expect("their meetings", 0, play.Count($"player_encounters WHERE player_id = {player.Id}"));
        play.Expect("their tags", 0, play.Count($"player_tags WHERE player_id = {player.Id}"));
        play.ExpectTimesSeen("Kept One", 1);
        play.Expect("meetings left", 1, play.Count("player_encounters"));
    }

    [Rule("Deleting a player takes their emotes and pinned run with them")]
    public static void DeletePlayerWithMemories(PretendPlay play)
    {
        play.Run(HellOnRails, true, ["Pinned Friend"]);
        var player = play.Known("Pinned Friend");
        PinnedRuns.Toggle(player.Id, (int)play.Number($"SELECT id FROM encounters WHERE territory_type_id = {HellOnRails}"));
        play.Update([play.Person("Pinned Friend")], emotes: new EmoteFrame([new SeenEmote(play.Person("Pinned Friend"), 16, false, false, play.Now, System.Numerics.Vector2.Zero, 1)], [], []));
        play.Expect("emotes", 1, play.Count("interactions"));
        ServiceContext.PlayerDataService.DeletePlayer(player.Id);
        play.Expect("emotes left", 0, play.Count("interactions"));
        play.Expect("interactions left", 0, play.Count("encounters WHERE interaction = 1"));
        ServiceContext.PlayerCacheService.UpdatePlayer(player);
        play.Expect("players on the list", 0, ServiceContext.PlayerCacheService.GetAllPlayersCount());
    }

    [Rule("Deleting the run you pinned someone for unpins them")]
    public static void DeletePinnedRun(PretendPlay play)
    {
        play.Run(HellOnRails, true, ["Pinned Friend"]);
        var player = play.Known("Pinned Friend");
        var runId = (int)play.Number($"SELECT id FROM encounters WHERE territory_type_id = {HellOnRails}");
        PinnedRuns.Toggle(player.Id, runId);
        play.Expect("pinned", true, PinnedRuns.IsPinned(player.Id, runId));
        PlayerEncounterService.DeleteEncounterForEveryone(runId);
        play.WaitUntil("coming off the pinned players", () => PinnedRuns.Of(player.Id) == null);
    }

    [Rule("A tag or group that is gone doesn't hide the players who had it")]
    public static void MissingTagAndGroup(PretendPlay play)
    {
        play.Run(HellOnRails, true, ["Tagged Healer", "Plain Friend"]);
        var player = play.Known("Tagged Healer");
        play.Change("PRAGMA foreign_keys = OFF");
        play.Change($"INSERT INTO player_tags (player_id, tag_id, created, updated) VALUES ({player.Id}, 99999, 0, 0)");
        play.Change($"INSERT INTO player_group_sources (player_id, category_id, source_type, source_id, created) VALUES ({player.Id}, 99999, 0, 0, 0)");
        ServiceContext.PlayerCacheService.LoadPlayers();
        play.Expect("players", 2, ServiceContext.PlayerCacheService.GetAllPlayersCount());
    }

    [Rule("The settings of a new group are saved with that group")]
    public static void GroupSettings(PretendPlay play)
    {
        var group = NewGroup("Colorful");
        ServiceContext.GroupService.MoveGroupToSettings(group.Id);
        var config = new PlayerConfig(PlayerConfigType.Group) { PlayerListNameColor = new InheritableSetting<uint>(InheritOverride.Override, RedColor) };
        PlayerConfigService.UpdateGroupConfig(group.Id, config);
        play.Expect("color after a reload", RedColor, new GroupService().GetGroup(group.Id)!.PlayerConfig.PlayerListNameColor.Value);
    }

    [Rule("With only players saved, stepping out of sight and back still counts once")]
    public static void OnlyPlayersSaved(PretendPlay play)
    {
        play.Settings.DutySettings[HellOnRails] = new DutySettingsLayer { AddEncounters = false, AddPlayers = true };
        play.Enter(HellOnRails);
        play.See("Wandering Tank");
        play.See();
        play.See("Wandering Tank");
        play.See();
        play.See("Wandering Tank");
        play.ExpectTimesSeen("Wandering Tank", 1);
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.See();
        play.Enter(HellOnRails);
        play.See("Wandering Tank");
        play.ExpectTimesSeen("Wandering Tank", 2);
    }

    [Rule("Deleting old encounters keeps the last 90 days and the types you didn't pick")]
    public static void DeleteEncounters(PretendPlay play)
    {
        play.Run(HellOnRails, true, ["Old Friend"]);
        play.Enter(SealRock);
        play.See("Old Rival");
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.Wait(60 * 24 * 100);
        play.Run(HellOnRails, true, ["New Friend"]);
        play.Settings.EncounterDataActionOptions = new EncounterDeletionOptions { DeleteCategories = [DutyCategory.ExtremeTrial], DeletePlayersLeftWithoutEncounters = true };
        ServiceContext.EncounterService.DeleteEncounters();
        play.Expect("extremes left", 1, play.Count($"encounters WHERE territory_type_id = {HellOnRails}"));
        play.Expect("Frontlines left", 1, play.Count($"encounters WHERE territory_type_id = {SealRock}"));
        play.ExpectOnPlayerList("Old Friend", false);
        play.ExpectOnPlayerList("Old Rival", true);
        play.ExpectOnPlayerList("New Friend", true);
        play.WaitUntil("the list refreshing", () => ServiceContext.PlayerCacheService.GetAllPlayersCount() == 2);
    }

    [Rule("A friend list saves everyone on it, keeps its group in step, and adds nobody to times seen")]
    public static void SocialLists(PretendPlay play)
    {
        using var character = FakeGame.LoadCharacter("Your Character", PretendPlay.HomeWorld);
        LocalPlayerService.AddOrUpdateLocalPlayer(LocalPlayerReader.Read());
        SocialListService.AddOrUpdateSocialList(new SocialList { ContentId = PretendPlay.YourContentId, ListType = SocialListType.FriendList, AddPlayers = true, SyncWithGroup = true });
        ReceiveFriends(play, "Best Friend", "Former Friend");
        play.WaitUntil("both in the group", () => MembersOfSyncedGroup() == 2);
        play.ExpectTimesSeen("Best Friend", 0);
        ReceiveFriends(play, "Best Friend");
        play.WaitUntil("one left in the group", () => MembersOfSyncedGroup() == 1);
        play.ExpectOnPlayerList("Former Friend", true);
        play.Expect("friends saved", 1, play.Count("social_list_members"));
    }

    [Rule("GOAT covers every run of the duty with them, and comes off all of them")]
    public static void Goat(PretendPlay play)
    {
        play.Run(HellOnRails, true, ["Goated Tank"]);
        play.Run(Everkeep, true, ["Goated Tank"]);
        play.Run(HellOnRails, true, ["Goated Tank"]);
        var playerId = play.Known("Goated Tank").Id;
        var runId = (int)play.Number($"SELECT MAX(id) FROM encounters WHERE territory_type_id = {HellOnRails}");
        PlayerEncounterService.ToggleMarker(runId, playerId, EncounterMarker.Goat);
        play.Expect("GOAT runs", 2, play.Count($"player_encounters WHERE ',' || marker_ids || ',' LIKE '%,{(int)EncounterMarker.Goat},%'"));
        play.Expect("in the list of marked players", true, MarkedPlayerLists.IsListedIn(PlayerListFilter.PlayersByMarker, (uint)EncounterMarker.Goat)(play.Known("Goated Tank")));
        PlayerEncounterService.ToggleMarker(runId, playerId, EncounterMarker.Goat);
        play.Expect("GOAT runs once taken off", 0, play.Count($"player_encounters WHERE ',' || marker_ids || ',' LIKE '%,{(int)EncounterMarker.Goat},%'"));
    }

    private static void ReceiveFriends(PretendPlay play, params string[] names)
    {
        SocialListService.HandleMembersList(SocialListType.FriendList, names.Select(n => new SocialListMemberData { ContentId = play.ContentIdOf(n), Name = n, HomeWorld = (ushort)PretendPlay.HomeWorld }).ToList());
    }

    private static int MembersOfSyncedGroup()
    {
        var group = ServiceContext.GroupService.GetGroups().FirstOrDefault(g => g.SocialListId != 0);
        return group == null ? 0 : ServiceContext.PlayerCacheService.GetGroupPlayers(group.Id).Count;
    }

    private static void ExpectFound(PretendPlay play, string search, params string[] names)
    {
        var found = ServiceContext.PlayerCacheService.GetAllPlayers(0, 10, search, SearchType.Contains).Select(p => p.Name).Order();
        play.Expect($"found with \"{search}\"", string.Join(", ", names.Order()), string.Join(", ", found));
    }

    private static Group NewGroup(string name)
    {
        ServiceContext.GroupService.CreateGroup(name);
        return ServiceContext.GroupService.GetGroups().Single(g => g.Name == name);
    }

    private static Group ColoredGroup(string name, uint color_id)
    {
        var group = NewGroup(name);
        ServiceContext.GroupService.MoveGroupToSettings(group.Id);
        var config = new PlayerConfig(PlayerConfigType.Group) { GroupId = group.Id };
        config.PlayerListNameColor = new InheritableSetting<uint>(InheritOverride.Override, color_id);
        PlayerConfigService.UpdateGroupConfig(group.Id, config);
        return group;
    }

    private static bool IsIn(PretendPlay play, string name, Group group) => play.Known(name).AssignedGroups.Any(g => g.Id == group.Id);
}
