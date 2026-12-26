using System.Numerics;
using HaveWeMet;

namespace ProcessingTests;

public static class HuntTests
{
    private const uint HellOnRails = 1308;
    private const uint MareLamentorum = 959;
    private const uint HighestBaseId = 20000;
    private const uint OtherWorld = 57;
    private const string SavedHunt = "[HuntTrain] Saved";
    private const string EndedTrain = "Hunt train watch ended";

    private static List<HuntMarkInfo> ARanks { get; } = Enumerable.Range(1, (int)HighestBaseId).Select(i => HuntMarks.Of((uint)i))
                                                                                                .Where(m => m?.Rank == HuntRank.A)
                                                                                                .Select(m => m!.Value)
                                                                                                .DistinctBy(m => m.MarkId)
                                                                                                .Take(6)
                                                                                                .ToList();

    [Rule("A ranks one after another are one train, saved with everyone you know who rode it")]
    public static void Train(PretendPlay play)
    {
        play.Run(HellOnRails, true, ["Train Rider", "Train Tourist"]);
        play.Enter(MareLamentorum);
        for (var mark = 0; mark < 5; mark++)
        {
            Kill(play, mark, mark == 0 ? ["Train Rider", "Train Tourist", "Total Stranger"] : ["Train Rider", "Total Stranger"]);
            play.Wait(3);
        }

        play.Wait(9);
        play.See();
        play.WaitForSaves(SavedHunt, 1);
        play.Expect("trains", 1, play.Count("encounters WHERE id IN (SELECT encounter_id FROM hunt_train_marks)"));
        play.Expect("marks", 5, play.Count("hunt_train_marks"));
        play.ExpectTimesSeen("Train Rider", 2);
        play.ExpectTimesSeen("Train Tourist", 1);
        play.ExpectOnPlayerList("Total Stranger", false);
    }

    [Rule("8 minutes without a mark ends the train")]
    public static void Quiet(PretendPlay play)
    {
        play.Enter(MareLamentorum);
        Kill(play, 0, []);
        play.Wait(9);
        play.See();
        Kill(play, 1, []);
        play.Wait(9);
        play.See();
        play.WaitForSaves(SavedHunt, 2);
        play.Expect("trains", 2, play.Number("SELECT COUNT(DISTINCT encounter_id) FROM hunt_train_marks"));
    }

    [Rule("Hunts saved at the same moment are all kept")]
    public static void SavedTogether(PretendPlay play)
    {
        const int Hunts = 40;
        play.Enter(MareLamentorum);
        Parallel.For(0, Hunts, i =>
        {
            var mark = new HuntTrainMark(ARanks[0].MarkId, MareLamentorum, 0, 0, play.Now + i, play.Now + i + 1);
            RepositoryContext.HuntTrainRepository.CreateTrain(new HuntTrainRecord(MareLamentorum, play.Now + i, play.Now + i + 1, PretendPlay.YourContentId, [PretendPlay.BlackMage], [], [mark], play.Now, "Test Train", []));
        });
        play.Expect("hunts", Hunts, play.Count("encounters WHERE hunt_train = 1"));
        play.Expect("marks", Hunts, play.Count("hunt_train_marks"));
    }

    private static void Kill(PretendPlay play, int mark, string[] names) => Kill(play, (ulong)mark + 1, ARanks[mark], names);

    private static void Kill(PretendPlay play, ulong object_id, HuntMarkInfo info, string[] names)
    {
        var people = names.Select(n => play.Person(n)).ToList();
        foreach (var hp in new uint[] { 100, 50, 0 })
        {
            play.Update(people, marks: [new VisibleMark(object_id, info, hp, 100, Vector3.Zero)]);
        }

        play.Update(people);
    }

    [Rule("An S rank is its own hunt, over 20 seconds after it dies, with everyone you know who was there")]
    public static void SRank(PretendPlay play)
    {
        play.Run(HellOnRails, true, ["Mark Friend"]);
        play.Enter(MareLamentorum);
        Kill(play, 50, MarkOf(HuntRank.S), ["Mark Friend", "Total Stranger"]);
        play.Wait(0.5);
        play.See();
        play.WaitForSaves(SavedHunt, 1);
        play.Expect("marks", 1, play.Count("hunt_train_marks"));
        play.ExpectTimesSeen("Mark Friend", 2);
        play.ExpectOnPlayerList("Total Stranger", false);
    }

    [Rule("A train and an S rank ending together add someone new once, and count both")]
    public static void EndingTogether(PretendPlay play)
    {
        play.Settings.HuntEncounters = ActivityEncounters.All;
        play.Enter(MareLamentorum);
        for (var mark = 0; mark < 4; mark++)
        {
            Kill(play, mark, ["Busy Hunter"]);
        }

        Kill(play, 50, MarkOf(HuntRank.S), ["Busy Hunter"]);
        play.Enter(HellOnRails);
        play.See();
        play.WaitForSaves(SavedHunt, 2);
        play.ExpectOnPlayerList("Busy Hunter", true);
        play.ExpectTimesSeen("Busy Hunter", 2);
    }

    [Rule("When an SS rank follows, the S rank waits for it and they are one hunt")]
    public static void SsRank(PretendPlay play)
    {
        play.Enter(MareLamentorum);
        Kill(play, 50, MarkOf(HuntRank.S), []);
        HuntShoutWatcher.Restore(new HuntShoutsState([], play.Now));
        play.Wait(2);
        play.See();
        Kill(play, 51, MarkOf(HuntRank.SS), []);
        play.WaitForSaves(SavedHunt, 1);
        play.Expect("hunts", 1, play.Count("encounters WHERE hunt_train = 1"));
        play.Expect("marks", 2, play.Count("hunt_train_marks"));
    }

    [Rule("One person sharing 6 map links is the conductor, two are co-conductors")]
    public static void Conductors(PretendPlay play)
    {
        play.Enter(MareLamentorum);
        Shout(play, "Solo Conductor", 6);
        Shout(play, "Helpful Shouter", 5);
        RideTrain(play, 0, 5);
        play.WaitForSaves(SavedHunt, 1);
        play.ExpectMedal("Solo Conductor", EncounterMarker.Conductor);
        play.ExpectOnPlayerList("Helpful Shouter", false);
        play.Wait(240);
        Shout(play, "First Conductor", 7);
        Shout(play, "Second Conductor", 6);
        RideTrain(play, 0, 5);
        play.WaitForSaves(SavedHunt, 2);
        play.ExpectMedal("First Conductor", EncounterMarker.CoConductor);
        play.ExpectMedal("Second Conductor", EncounterMarker.CoConductor);
    }

    [Rule("Entering a duty, changing worlds or 3 minutes in a city ends a train")]
    public static void Endings(PretendPlay play)
    {
        play.Enter(MareLamentorum);
        Kill(play, 0, []);
        play.Enter(HellOnRails);
        play.See();
        play.WaitForSaves(SavedHunt, 1);
        play.Enter(MareLamentorum);
        Kill(play, 1, []);
        play.World = OtherWorld;
        play.See();
        play.WaitForSaves(SavedHunt, 2);
        Kill(play, 2, []);
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.See();
        play.Wait(2);
        play.See();
        play.Expect("trains ended after 2 minutes in a city", 2, FakeGame.TimesLogged(EndedTrain));
        play.Wait(1.5);
        play.See();
        play.WaitForSaves(SavedHunt, 3);
    }

    [Rule("5 tyfts and the party disbanding ends a train")]
    public static void Tyfts(PretendPlay play)
    {
        play.Party.Add("Train Leader");
        play.Enter(MareLamentorum);
        Kill(play, 0, ["Train Leader"]);
        var tyfts = Enumerable.Range(0, 5).Select(i => new HuntShout(play.Now, $"Thankful {i}", PretendPlay.HomeWorld, false, true)).ToList();
        HuntShoutWatcher.Restore(new HuntShoutsState(tyfts, 0));
        play.See("Train Leader");
        play.Expect("trains ended while partied", 0, FakeGame.TimesLogged(EndedTrain));
        play.Party.Clear();
        play.See();
        play.See();
        play.WaitForSaves(SavedHunt, 1);
    }

    [Rule("A reload in the middle of a train carries on the same train")]
    public static void ReloadInTrain(PretendPlay play)
    {
        play.Run(HellOnRails, true, ["Train Rider"]);
        play.Enter(MareLamentorum);
        Kill(play, 0, ["Train Rider"]);
        Kill(play, 1, ["Train Rider"]);
        play.Reload();
        Kill(play, 2, ["Train Rider"]);
        Kill(play, 3, ["Train Rider"]);
        play.Wait(9);
        play.See();
        play.WaitForSaves(SavedHunt, 1);
        play.Expect("trains", 1, play.Count("encounters WHERE hunt_train = 1"));
        play.Expect("marks", 4, play.Count("hunt_train_marks"));
        play.ExpectTimesSeen("Train Rider", 2);
    }

    [Rule("Someone passed in the zone of a train they rode is met on the train, not passed too")]
    public static void PassedOnTrain(PretendPlay play)
    {
        play.Settings.TrackPassersby = true;
        play.Run(HellOnRails, true, ["Train Rider"]);
        play.Enter(MareLamentorum);
        Kill(play, 0, []);
        RideTrain(play, 1, 4, "Train Rider");
        play.WaitForSaves(SavedHunt, 1);
        play.ExpectTimesSeen("Train Rider", 2);
        play.Expect("times passed", 0, play.Known("Train Rider").OverworldSeenCount);
    }

    [Rule("Trains and S ranks can each be turned off")]
    public static void TurnedOff(PretendPlay play)
    {
        play.Settings.TrackHunts = HuntTracking.SRanks;
        play.Enter(MareLamentorum);
        Kill(play, 0, []);
        play.Wait(9);
        play.See();
        play.WaitForSaves(EndedTrain, 1);
        Kill(play, 50, MarkOf(HuntRank.S), []);
        play.Wait(1);
        play.See();
        play.WaitForSaves(SavedHunt, 1);
        play.Expect("hunts", 1, play.Count("encounters WHERE hunt_train = 1"));
    }

    private static void RideTrain(PretendPlay play, int first, int count, params string[] riders)
    {
        for (var mark = first; mark < first + count; mark++)
        {
            Kill(play, mark, riders);
            play.Wait(2);
        }

        play.Wait(9);
        play.See();
    }

    private static void Shout(PretendPlay play, string name, int times)
    {
        HuntShoutWatcher.Restore(new HuntShoutsState(Enumerable.Repeat(new HuntShout(play.Now, name, PretendPlay.HomeWorld, true, false), times).ToList(), 0));
    }

    private static HuntMarkInfo MarkOf(HuntRank rank)
    {
        return Enumerable.Range(1, (int)HighestBaseId).Select(i => HuntMarks.Of((uint)i)).First(m => m?.Rank == rank)!.Value;
    }
}
