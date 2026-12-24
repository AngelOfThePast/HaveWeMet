using HaveWeMet;

namespace ProcessingTests;

public static class RunGroupTests
{
    private const uint HellOnRails = 1308;
    private const uint Everkeep = 1201;
    private const uint PortaDecumana = 1048;
    private const uint ShinryuUnreal = 1372;
    private const uint CenoteJaJaGural = 1209;
    private const uint VaultOneiron = 1279;
    private const uint CloudNine = 1034;

    [Rule("Farm Party: back to back clears with one leader are one meeting, even if the rest change")]
    public static void FarmParty(PretendPlay play)
    {
        play.Run(HellOnRails, true, ["Farm Leader", "Farm Regular", "Farm Leaver"], "Farm Leader");
        play.Run(HellOnRails, true, ["Farm Leader", "Farm Regular", "Farm Joiner"], "Farm Leader");
        play.Run(HellOnRails, true, ["Farm Leader", "Farm Regular", "Farm Joiner"], "Farm Leader");
        play.ExpectListRows(1, HellOnRails);
        play.ExpectTimesSeen("Farm Leader", 1);
        play.ExpectTimesSeen("Farm Joiner", 1);
    }

    [Rule("Farm Party: a run without a clear breaks it up")]
    public static void FarmWipe(PretendPlay play)
    {
        play.Run(Everkeep, true, ["Farm Leader"], "Farm Leader");
        play.Run(Everkeep, false, ["Farm Leader"], "Farm Leader", wipes: 2);
        play.Run(Everkeep, true, ["Farm Leader"], "Farm Leader");
        play.ExpectListRows(3, Everkeep);
        play.ExpectTimesSeen("Farm Leader", 3);
    }

    [Rule("Farm Party: a new leader is a new meeting")]
    public static void FarmNewLeader(PretendPlay play)
    {
        play.Run(Everkeep, true, ["First Leader", "Same Member"], "First Leader");
        play.Run(Everkeep, true, ["Second Leader", "Same Member"], "Second Leader");
        play.ExpectListRows(2, Everkeep);
        play.ExpectTimesSeen("Same Member", 2);
    }

    [Rule("Farm Party: 59 minute runs group, 61 minute runs don't")]
    public static void FarmHour(PretendPlay play)
    {
        play.Run(HellOnRails, true, ["Quick Leader"], "Quick Leader", 59);
        play.Run(HellOnRails, true, ["Quick Leader"], "Quick Leader", 59);
        play.Run(Everkeep, true, ["Slow Leader"], "Slow Leader", 61);
        play.Run(Everkeep, true, ["Slow Leader"], "Slow Leader", 61);
        play.ExpectListRows(1, HellOnRails);
        play.ExpectListRows(2, Everkeep);
    }

    [Rule("Another duty in between breaks a group")]
    public static void AnotherDuty(PretendPlay play)
    {
        play.Run(Everkeep, true, ["Focus Tank"]);
        play.Run(PortaDecumana, true, ["Focus Tank"]);
        play.Run(Everkeep, true, ["Focus Tank"]);
        play.ExpectListRows(2, Everkeep);
        play.ExpectTimesSeen("Focus Tank", 3);
    }

    [Rule("Focused: the same party groups without clears, a changed party doesn't")]
    public static void Focused(PretendPlay play)
    {
        play.Run(Everkeep, false, ["Focus Tank", "Focus Healer"], wipes: 2);
        play.Run(Everkeep, true, ["Focus Healer", "Focus Tank"]);
        play.Run(HellOnRails, true, ["Swap Stayer", "Swap Old"]);
        play.Run(HellOnRails, true, ["Swap Stayer", "Swap New"]);
        play.ExpectListRows(1, Everkeep);
        play.ExpectListRows(2, HellOnRails);
        play.ExpectTimesSeen("Focus Tank", 1);
        play.ExpectTimesSeen("Swap Stayer", 2);
    }

    [Rule("Tell/Retell: two Unreal clears are one meeting")]
    public static void TellRetell(PretendPlay play)
    {
        play.Run(ShinryuUnreal, true, ["Retell Friend"]);
        play.Run(ShinryuUnreal, true, ["Retell Friend"]);
        play.ExpectListRows(1, ShinryuUnreal);
        play.ExpectTimesSeen("Retell Friend", 1);
    }

    [Rule("Tell/Retell: three Unreal clears in a row are Focused, still one meeting")]
    public static void ThreeUnreals(PretendPlay play)
    {
        for (var run = 0; run < 3; run++)
        {
            play.Run(ShinryuUnreal, true, ["Retell Friend"]);
        }

        play.ExpectListRows(1, ShinryuUnreal);
        play.Expect("Focused groups", true, play.IsFocusedGroup(ShinryuUnreal));
    }

    [Rule("Solo runs of one duty group too")]
    public static void Solo(PretendPlay play)
    {
        play.Run(PortaDecumana, true, []);
        play.Run(PortaDecumana, true, []);
        play.ExpectListRows(1, PortaDecumana);
    }

    [Rule("Treasure dungeons from Party Finder group by leader without clears, even if the rest change")]
    public static void PartyFinderMaps(PretendPlay play)
    {
        play.Run(CenoteJaJaGural, false, ["Map Leader", "Map Leaver"], "Map Leader");
        play.Run(VaultOneiron, false, ["Map Leader", "Map Joiner"], "Map Leader");
        play.ExpectListRows(1, CenoteJaJaGural, VaultOneiron);
        play.ExpectTimesSeen("Map Leader", 1);
    }

    [Rule("PvP never groups")]
    public static void Pvp(PretendPlay play)
    {
        play.Run(CloudNine, false, ["Rival One"]);
        play.Run(CloudNine, false, ["Rival One"]);
        play.ExpectListRows(2, CloudNine);
    }

    [Rule("Treasure dungeons: a night of different maps with one party is one meeting, without clears")]
    public static void Maps(PretendPlay play)
    {
        play.Run(CenoteJaJaGural, false, ["Map Friend"]);
        play.Run(VaultOneiron, false, ["Map Friend"]);
        play.ExpectListRows(1, CenoteJaJaGural, VaultOneiron);
        play.ExpectTimesSeen("Map Friend", 1);
    }

    [Rule("The most seen class counts a farm party once per class, not once per run")]
    public static void MostSeenClass(PretendPlay play)
    {
        FarmAs(play, PretendPlay.WhiteMage, PretendPlay.WhiteMage, PretendPlay.WhiteMage);
        MeetAs(play, Everkeep, PretendPlay.BlackMage);
        MeetAs(play, PortaDecumana, PretendPlay.BlackMage);
        ExpectMostSeen(play, ListIconSource.MostSeenJob, PretendPlay.BlackMage);
    }

    [Rule("Changing class in a farm party counts each class once")]
    public static void ClassChange(PretendPlay play)
    {
        FarmAs(play, PretendPlay.WhiteMage, PretendPlay.WhiteMage, PretendPlay.WhiteMage, PretendPlay.BlackMage);
        MeetAs(play, Everkeep, PretendPlay.BlackMage);
        ExpectMostSeen(play, ListIconSource.MostSeenJob, PretendPlay.BlackMage);
    }

    [Rule("The most seen duty type counts a farm party once")]
    public static void MostSeenDutyType(PretendPlay play)
    {
        FarmAs(play, PretendPlay.WhiteMage, PretendPlay.WhiteMage, PretendPlay.WhiteMage);
        MeetAs(play, CloudNine, PretendPlay.WhiteMage);
        MeetAs(play, CloudNine, PretendPlay.WhiteMage);
        var icon = SetIcon(play, ListIconSource.MostSeenDutyType);
        play.Expect("most seen duty type", DefaultTagCatalog.DutyTypeIcon(DefaultTagCatalog.DutyTypeId(CloudNine)!.Value), icon.Icon.Id);
    }

    [Rule("Your own character on the list counts your farm parties once too")]
    public static void YourCharacter(PretendPlay play)
    {
        FarmAs(play, PretendPlay.WhiteMage, PretendPlay.WhiteMage, PretendPlay.WhiteMage);
        MeetAs(play, CloudNine, PretendPlay.WhiteMage);
        MeetAs(play, CloudNine, PretendPlay.WhiteMage);
        PlayerTrackingService.CreateNewPlayer("Your Character", PretendPlay.HomeWorld, PretendPlay.YourContentId, false);
        ServiceContext.PlayerCacheService.LoadPlayers();
        var yourself = ServiceContext.PlayerDataService.GetPlayer(PretendPlay.YourContentId)!;
        PlayerBatchChanges.SetListIcon([yourself.Id], 0, new ListIconSlot(ListIconSource.MostSeenDutyType));
        play.Expect("your most seen duty type", DefaultTagCatalog.DutyTypeIcon(DefaultTagCatalog.DutyTypeId(CloudNine)!.Value), ServiceContext.PlayerDataService.GetPlayer(yourself.Id)!.ListIcons[0].Icon.Id);
    }

    [Rule("The icon is right as soon as a farm run ends, even for someone who left before you")]
    public static void IconAfterRun(PretendPlay play)
    {
        MeetAs(play, Everkeep, PretendPlay.BlackMage);
        SetIcon(play, ListIconSource.MostSeenJob);
        MeetAs(play, PortaDecumana, PretendPlay.BlackMage);
        FarmAs(play, PretendPlay.WhiteMage, PretendPlay.WhiteMage, PretendPlay.WhiteMage);
        play.Expect("most seen class", TagIcon(PretendPlay.BlackMage), play.Known("Farm Leader").ListIcons[0].Icon.Id);
    }

    private static void FarmAs(PretendPlay play, params uint[] job_ids)
    {
        foreach (var jobId in job_ids)
        {
            play.Listing = play.ListingBy("Farm Leader", HellOnRails);
            MeetAs(play, HellOnRails, jobId);
        }

        play.Listing = null;
        play.ExpectListRows(1, HellOnRails);
    }

    private static void MeetAs(PretendPlay play, uint territory_id, uint job_id)
    {
        play.Enter(territory_id);
        play.Update([play.Person("Farm Leader", job_id)]);
        play.Clear();
        play.See();
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.See();
        play.Wait(1);
    }

    private static ListIcon SetIcon(PretendPlay play, ListIconSource source)
    {
        PlayerBatchChanges.SetListIcon([play.Known("Farm Leader").Id], 0, new ListIconSlot(source));
        return play.Known("Farm Leader").ListIcons[0];
    }

    private static void ExpectMostSeen(PretendPlay play, ListIconSource source, uint job_id)
    {
        play.Expect("most seen class", TagIcon(job_id), SetIcon(play, source).Icon.Id);
        ServiceContext.PlayerCacheService.LoadPlayers();
        play.Expect("most seen class after a reload", TagIcon(job_id), play.Known("Farm Leader").ListIcons[0].Icon.Id);
    }

    private static uint TagIcon(uint job_id) => ServiceContext.TagService.GetDefaultTag(TagType.Job, job_id)!.IconId;
}
