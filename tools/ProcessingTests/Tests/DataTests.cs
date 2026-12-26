using System.Data.SQLite;
using System.IO.Compression;
using HaveWeMet;

namespace ProcessingTests;

public static class DataTests
{
    private const uint HellOnRails = 1308;
    private const uint UnknownId = 999999;

    [Rule("A backup has everything saved up to that moment, even when an earlier one broke off halfway")]
    public static void Backup(PretendPlay play)
    {
        var folder = Plugin.PluginInterface.PluginBackupDirectory();
        File.WriteAllText(Path.Combine(folder, "data.db"), "left over");
        play.Run(HellOnRails, true, ["Saved Friend"]);
        ServiceContext.BackupService.Startup();
        var backup = BackupService.GetBackups().First();
        var unpacked = FakeGame.Folder.CreateSubdirectory(Guid.NewGuid().ToString("N")).FullName;
        ZipFile.ExtractToDirectory(Path.Combine(folder, backup.Name), unpacked);
        using var copy = new SQLiteConnection($"Data Source={Path.Combine(unpacked, "data.db")}");
        copy.Open();
        using var command = new SQLiteCommand("SELECT COUNT(*) FROM players WHERE name = 'Saved Friend'", copy);
        play.Expect("players in the backup", 1L, (long)command.ExecuteScalar());
        play.Expect("left over files", false, File.Exists(Path.Combine(folder, "data.db")));
    }

    [Rule("A setting that can't be read goes back to its default and leaves the others alone")]
    public static void UnreadableSetting(PretendPlay play)
    {
        play.Settings.HideSeenFewerThan = 7;
        play.Settings.MainWindowWidth = 900;
        ServiceContext.ConfigService.SaveConfig(play.Settings);
        play.Change("UPDATE configs SET value = 'nonsense' WHERE key = 'MainWindowWidth'");
        play.Change("UPDATE configs SET value = '{broken' WHERE key = 'FieldOps'");
        var settings = new ConfigService().GetConfig();
        play.Expect("a setting that is fine", 7, settings.HideSeenFewerThan);
        play.Expect("the unreadable one", new PluginConfig().MainWindowWidth, settings.MainWindowWidth);
        play.Expect("errors logged", 2, FakeGame.Errors.Count);
        FakeGame.Errors.Clear();
    }

    [Rule("The SQL box can read the database but never change it")]
    public static void SqlBox(PretendPlay play)
    {
        play.Run(HellOnRails, true, ["Safe Friend"]);
        play.Expect("reading", true, RepositoryContext.ExecuteSqlQuery("SELECT name FROM players").Contains("Safe Friend"));
        RepositoryContext.ExecuteSqlQuery("SELECT 1; DELETE FROM player_encounters");
        play.Expect("meetings left", 1, play.Count("player_encounters"));
        FakeGame.Errors.Clear();
    }

    [Rule("After a crash, a duty and the people in it end when HWM last saved something about them")]
    public static void Crash(PretendPlay play)
    {
        play.Enter(HellOnRails);
        play.See("Early Friend");
        play.Wait(20);
        play.See("Early Friend", "Late Friend");
        var lastSaved = play.Number("SELECT MAX(created) FROM player_encounters");
        play.Wait(600);
        EncounterService.EnsureNoOpenEncounters();
        play.Expect("end of the duty", lastSaved, play.Number("SELECT ended FROM encounters"));
        play.Expect("people who ended with it", 2, play.Count($"player_encounters WHERE ended = {lastSaved}"));
    }

    [Rule("Nobody is first to leave when HWM reloads after the clear")]
    public static void ReloadAfterClear(PretendPlay play)
    {
        play.Enter(HellOnRails);
        play.See("First Out", "Last Out");
        play.Clear();
        play.Reload();
        play.See("Last Out");
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.Expect("runs", 1, play.Count($"encounters WHERE territory_type_id = {HellOnRails}"));
        play.ExpectMedal("First Out", EncounterMarker.FirstToLeave, false);
        play.ExpectMedal("Last Out", EncounterMarker.FirstToLeave, false);
    }

    [Rule("Your own duties count once per class, also when you have a medal in them")]
    public static void YourClasses(PretendPlay play)
    {
        using var character = FakeGame.LoadCharacter("Your Character", PretendPlay.HomeWorld);
        LocalPlayerService.AddOrUpdateLocalPlayer(LocalPlayerReader.Read());
        play.Run(HellOnRails, true, ["Party Friend"]);
        var run = EncounterService.GetEncounter((int)play.Number($"SELECT id FROM encounters WHERE territory_type_id = {HellOnRails}"))!;
        PlayerEncounterService.AddYourCharacter(run, PretendPlay.BlackMage);
        play.Expect("still in the ended duty", 0, play.Count("player_encounters WHERE ended = 0"));
        ServiceContext.PlayerCacheService.LoadPlayers();
        var you = ServiceContext.PlayerDataService.GetPlayer(PretendPlay.YourContentId)!;
        play.Expect("duties as Black Mage", 1, you.EncounterTallies.Jobs[PretendPlay.BlackMage].Count);
    }

    [Rule("Deleting one of your characters deletes its friend lists too")]
    public static void DeleteYourCharacter(PretendPlay play)
    {
        using var character = FakeGame.LoadCharacter("Your Character", PretendPlay.HomeWorld);
        LocalPlayerService.AddOrUpdateLocalPlayer(LocalPlayerReader.Read());
        SocialListService.AddOrUpdateSocialList(new SocialList { ContentId = PretendPlay.YourContentId, ListType = SocialListType.FriendList });
        play.Expect("lists before", 1, play.Count("social_lists"));
        LocalPlayerService.DeleteYourCharacter(ServiceContext.PlayerDataService.GetPlayer(PretendPlay.YourContentId)!);
        play.Expect("lists after", 0, play.Count("social_lists"));
        play.Expect("characters after", 0, play.Count("local_players"));
    }

    [Rule("The tag filter follows tags as they are made, renamed and deleted")]
    public static void TagFilter(PretendPlay play)
    {
        play.Run(HellOnRails, true, ["Tagged Friend"]);
        ServiceContext.TagService.CreateTag("Old Tag");
        ExpectTagFilter(play, "Old Tag", true);
        var tag = ServiceContext.TagService.GetTagByName("Old Tag")!.Clone();
        PlayerTagService.AssignTag(play.Known("Tagged Friend").Id, tag.Id);
        tag.Name = "New Tag";
        ServiceContext.TagService.UpdateTag(tag);
        ExpectTagFilter(play, "Old Tag", false);
        ExpectTagFilter(play, "New Tag", true);
        ServiceContext.TagService.DeleteTag(tag);
        ExpectTagFilter(play, "New Tag", false);
        play.WaitUntil("the player losing it", () => play.Known("Tagged Friend").AssignedTags.All(t => t.Id != tag.Id));
    }

    [Rule("A place or look HWM doesn't know shows as not available")]
    public static void UnknownIds(PretendPlay play)
    {
        play.Expect("place", PlayerViewMapper.GetLastLocation(0), PlayerViewMapper.GetLastLocation(UnknownId));
        play.Expect("race", string.Empty, new Player { Customize = [.. Enumerable.Repeat((byte)200, 26)] }.RaceName());
    }

    private static void ExpectTagFilter(PretendPlay play, string name, bool expected)
    {
        play.Expect($"{name} in the filter", expected, ServiceContext.TagService.GetTagFilters().FilterNames.Contains(name));
    }
}
