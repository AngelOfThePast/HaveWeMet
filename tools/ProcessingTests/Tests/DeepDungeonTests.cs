using HaveWeMet;

namespace ProcessingTests;

public static class DeepDungeonTests
{
    private const uint PalaceOfTheDead = 1;
    private const uint HeavenOnHigh = 2;
    private const int FinalHeavenSet = 9;

    [Rule("Floor sets done one after another with one party are one run and one meeting")]
    public static void OneRun(PretendPlay play)
    {
        play.Party.Add("Floor Friend");
        ClearSet(play, HeavenOnHigh, 0);
        ClearSet(play, HeavenOnHigh, 1);
        ClearSet(play, HeavenOnHigh, 2);
        play.Expect("runs", 1, Runs(play));
        play.Expect("cleared floor sets", 3, play.Count("encounter_events WHERE cleared = 1"));
        play.Expect("floor reached", 30, play.Number("SELECT misc_int_1 FROM encounters WHERE misc_int_2 IS NOT NULL"));
        ExpectStatus(play, DeepDungeonRunStatus.Ongoing);
        play.Expect("runs marked cleared", 0, play.Count("encounters WHERE cleared = 1"));
        play.ExpectTimesSeen("Floor Friend", 1);
    }

    [Rule("A run carries on days later, with other duties in between")]
    public static void DaysLater(PretendPlay play)
    {
        play.Party.Add("Floor Friend");
        ClearSet(play, HeavenOnHigh, 0);
        play.Wait(60 * 24 * 3);
        play.Run(1308, true, ["Tank One"]);
        play.Party.Clear();
        play.Party.Add("Floor Friend");
        ClearSet(play, HeavenOnHigh, 1);
        play.Expect("runs", 1, Runs(play));
        play.ExpectTimesSeen("Floor Friend", 1);
    }

    [Rule("The next floor set with someone else is a new run")]
    public static void OtherParty(PretendPlay play)
    {
        play.Party.Add("Floor Friend");
        ClearSet(play, HeavenOnHigh, 0);
        play.Party.Clear();
        play.Party.Add("Floor Stranger");
        ClearSet(play, HeavenOnHigh, 1);
        play.Expect("runs", 2, Runs(play));
        play.ExpectTimesSeen("Floor Friend", 1);
        play.ExpectTimesSeen("Floor Stranger", 1);
    }

    [Rule("Two saves with the same party are told apart by their pomanders")]
    public static void Pomanders(PretendPlay play)
    {
        play.Party.Add("Floor Friend");
        play.Poms = "1:3";
        ClearSet(play, HeavenOnHigh, 0);
        play.Poms = "2:3,5:1";
        ClearSet(play, HeavenOnHigh, 0);
        play.Poms = "1:3";
        ClearSet(play, HeavenOnHigh, 1);
        play.Expect("runs", 2, Runs(play));
        play.Expect("floor sets in the first run", 2, play.Count("encounter_events WHERE encounter_id = (SELECT MIN(encounter_id) FROM encounter_events)"));
        play.ExpectTimesSeen("Floor Friend", 2);
    }

    [Rule("Clearing the last floors clears the run")]
    public static void FinalSet(PretendPlay play)
    {
        play.Party.Add("Floor Friend");
        ClearSet(play, HeavenOnHigh, FinalHeavenSet - 1);
        ClearSet(play, HeavenOnHigh, FinalHeavenSet);
        play.Expect("runs", 1, Runs(play));
        play.Expect("cleared runs", 1, play.Count("encounters WHERE cleared = 1"));
        ExpectStatus(play, DeepDungeonRunStatus.Cleared);
    }

    [Rule("A wipe on the early floors can be tried again as the same run")]
    public static void EarlyWipe(PretendPlay play)
    {
        play.Party.Add("Floor Friend");
        ClearSet(play, HeavenOnHigh, 0);
        WipeSet(play, HeavenOnHigh, 1);
        ExpectStatus(play, DeepDungeonRunStatus.FloorWipe);
        ClearSet(play, HeavenOnHigh, 1);
        play.Expect("runs", 1, Runs(play));
        play.Expect("wiped floor sets", 1, play.Count("encounter_events WHERE wiped = 1"));
        ExpectStatus(play, DeepDungeonRunStatus.Ongoing);
        play.ExpectTimesSeen("Floor Friend", 1);
    }

    [Rule("A wipe past floor 30 ends the run, but Palace of the Dead allows it until floor 100")]
    public static void LateWipe(PretendPlay play)
    {
        play.Party.Add("Floor Friend");
        ClearSet(play, HeavenOnHigh, 3);
        WipeSet(play, HeavenOnHigh, 4);
        play.Expect("Heaven-on-High saves left", 0, play.Count("deep_dungeon_saves WHERE active = 1"));
        ClearSet(play, PalaceOfTheDead, 3);
        WipeSet(play, PalaceOfTheDead, 4);
        play.Expect("Palace of the Dead saves left", 1, play.Count("deep_dungeon_saves WHERE active = 1"));
    }

    [Rule("The floor sets of today's deep dungeons keep the numbers already saved with everyone's runs")]
    public static void SavedSetNumbers(PretendPlay play)
    {
        const uint PilgrimsTraverse = 4;
        var sets = Sheets.TerritoryLookup.Keys.Select(DeepDungeonSets.Of)
                                              .Where(s => s != null && s.Value.DeepDungeonId <= PilgrimsTraverse)
                                              .Select(s => s!.Value)
                                              .ToList();
        play.Expect("deep dungeons", 4, sets.Select(s => s.DeepDungeonId).Distinct().Count());
        play.Expect("renumbered floor sets", string.Empty, string.Join(", ", sets.Where(s => s.Index != (s.FirstFloor - 1) / 10).Select(s => $"{s.DeepDungeonId} {s.FloorRange}")));
    }

    [Rule("Leaving before the floors are cleared counts as a floor wipe")]
    public static void Leaving(PretendPlay play)
    {
        play.Party.Add("Floor Friend");
        play.Enter(TerritoryOf(HeavenOnHigh, 0));
        play.See("Floor Friend");
        play.Enter(PretendPlay.LimsaLowerDecks);
        ExpectStatus(play, DeepDungeonRunStatus.FloorWipe);
    }

    [Rule("Deleting the save from the game's menu abandons the run")]
    public static void Abandoned(PretendPlay play)
    {
        play.Party.Add("Floor Friend");
        ClearSet(play, HeavenOnHigh, 0);
        ServiceContext.DeepDungeonService.ReconcileSaves(PretendPlay.YourContentId, HeavenOnHigh, [new SaveSlot(0, 0, [PretendPlay.BlackMage, PretendPlay.WhiteMage])]);
        ExpectStatus(play, DeepDungeonRunStatus.Ongoing);
        ServiceContext.DeepDungeonService.ReconcileSaves(PretendPlay.YourContentId, HeavenOnHigh, []);
        ExpectStatus(play, DeepDungeonRunStatus.Abandoned);
    }

    private static void ClearSet(PretendPlay play, uint deep_dungeon_id, int index)
    {
        PlaySet(play, deep_dungeon_id, index);
        play.Clear();
        Leave(play);
    }

    private static void WipeSet(PretendPlay play, uint deep_dungeon_id, int index)
    {
        PlaySet(play, deep_dungeon_id, index);
        play.Wipe();
        Leave(play);
    }

    private static void PlaySet(PretendPlay play, uint deep_dungeon_id, int index)
    {
        var territoryId = TerritoryOf(deep_dungeon_id, index);
        play.Enter(territoryId);
        play.See([.. play.Party]);
        play.Wait(30);
        play.Floor = DeepDungeonSets.Of(territoryId)!.Value.LastFloor;
        play.See([.. play.Party]);
    }

    private static void Leave(PretendPlay play)
    {
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.See();
        play.Wait(5);
    }

    private static uint TerritoryOf(uint deep_dungeon_id, int index)
    {
        return Sheets.TerritoryLookup.Keys.First(t => DeepDungeonSets.Of(t) is { } set && set.DeepDungeonId == deep_dungeon_id && set.Index == index);
    }

    private static long Runs(PretendPlay play) => play.Number("SELECT COUNT(DISTINCT encounter_id) FROM encounter_events");

    private static void ExpectStatus(PretendPlay play, DeepDungeonRunStatus expected)
    {
        play.Expect("run status", expected, (DeepDungeonRunStatus)play.Number("SELECT misc_int_2 FROM encounters WHERE misc_int_2 IS NOT NULL ORDER BY id DESC LIMIT 1"));
    }
}
