using System.Numerics;
using FFXIVClientStructs.FFXIV.Client.Game.Fate;
using HaveWeMet;

namespace ProcessingTests;

public static class OverworldTests
{
    private const uint HellOnRails = 1308;
    private const uint MareLamentorum = 959;
    private const uint Garlemald = 958;
    private const uint Mist = 339;
    private const string SavedFate = "[Fate] Saved FATE";
    private static readonly Vector3 FateCenter = new(100, 0, 100);

    [Rule("Passing by never adds a stranger, but adds a friend")]
    public static void Strangers(PretendPlay play)
    {
        play.Settings.TrackPassersby = true;
        play.Friends.Add("Best Friend");
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.See("Total Stranger", "Best Friend");
        play.LogOut();
        play.ExpectOnPlayerList("Total Stranger", false);
        play.ExpectOnPlayerList("Best Friend", true);
    }

    [Rule("Passing someone you know is saved, but doesn't add to times seen")]
    public static void Known(PretendPlay play)
    {
        play.Settings.TrackPassersby = true;
        play.Run(HellOnRails, true, ["Old Friend"]);
        play.See("Old Friend");
        play.LogOut();
        play.ExpectTimesSeen("Old Friend", 1);
        play.Expect("times passed", 1, play.Number("SELECT overworld_seen_count FROM players WHERE name = 'Old Friend'"));
    }

    [Rule("Someone passed on another class has only the class from the duty as a class seen")]
    public static void PassedClass(PretendPlay play)
    {
        play.Settings.TrackPassersby = true;
        play.Run(HellOnRails, true, ["Old Friend"]);
        play.Update([play.Person("Old Friend", PretendPlay.BlackMage)]);
        play.LogOut();
        play.Expect("classes seen", 1, play.ClassesSeen("Old Friend"));
    }

    [Rule("A visit where nobody was passed is deleted")]
    public static void EmptyVisit(PretendPlay play)
    {
        play.Settings.TrackPassersby = true;
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.See("Total Stranger");
        play.LogOut();
        play.Expect("visits", 0, play.Count("encounters WHERE zone_visit = 1"));
    }

    [Rule("FATEs under 2 hours apart are one entry, across zones and duties")]
    public static void FatesTogether(PretendPlay play)
    {
        Fate(play, MareLamentorum, 1809, true);
        play.Wait(60);
        play.Run(HellOnRails, true, ["Tank One"]);
        Fate(play, Garlemald, 1789, true);
        play.Expect("FATE entries", 1, play.Count("encounters WHERE fate_farm = 1"));
        play.Expect("FATEs", 2, play.Count("fate_marks WHERE beaten = 1"));
    }

    [Rule("A FATE more than 2 hours later is a new entry")]
    public static void FatesApart(PretendPlay play)
    {
        Fate(play, MareLamentorum, 1809, true);
        play.Wait(125);
        Fate(play, MareLamentorum, 1810, true);
        play.Expect("FATE entries", 2, play.Count("encounters WHERE fate_farm = 1"));
    }

    [Rule("Standing in a FATE without fighting saves nothing")]
    public static void FateStanding(PretendPlay play)
    {
        Fate(play, MareLamentorum, 1809, false);
        play.Expect("FATE entries", 0, play.Count("encounters WHERE fate_farm = 1"));
    }

    [Rule("In a FATE, someone you know inside the circle is met, and a stranger or someone outside isn't")]
    public static void FatePeople(PretendPlay play)
    {
        play.Run(HellOnRails, true, ["Inside Friend", "Outside Friend"]);
        Fate(play, MareLamentorum, 1809, true);
        play.ExpectTimesSeen("Inside Friend", 2);
        play.ExpectTimesSeen("Outside Friend", 1);
        play.ExpectOnPlayerList("Total Stranger", false);
    }

    [Rule("Logging out starts a new session")]
    public static void Sessions(PretendPlay play)
    {
        play.Run(HellOnRails, true, ["Tank One"]);
        play.LogOut();
        play.Wait(5);
        play.Run(HellOnRails, true, ["Tank One"]);
        play.Expect("sessions", 2, play.Number($"SELECT COUNT(DISTINCT session_started) FROM encounters WHERE territory_type_id = {HellOnRails}"));
    }

    private static void Fate(PretendPlay play, uint territory_id, uint fate_id, bool are_you_fighting)
    {
        var savedBefore = FakeGame.TimesLogged(SavedFate);
        play.Enter(territory_id);
        var people = new List<PlayerData>
        {
            play.Person("Inside Friend", position: FateCenter),
            play.Person("Total Stranger", position: FateCenter),
            play.Person("Outside Friend", position: FateCenter + new Vector3(500, 0, 0)),
        };
        play.Update(people, Frame(territory_id, fate_id, are_you_fighting, FateState.Running, 10));
        play.Wait(3);
        play.Update(people, Frame(territory_id, fate_id, are_you_fighting, FateState.Running, 100));
        play.Update(people, Frame(territory_id, fate_id, are_you_fighting, FateState.Ended, 100));
        if (are_you_fighting)
        {
            play.WaitForSaves(SavedFate, savedBefore + 1);
        }

        play.Enter(PretendPlay.LimsaLowerDecks);
        play.See();
    }

    private static FateFrame Frame(uint territory_id, uint fate_id, bool are_you_fighting, FateState state, byte progress)
    {
        var isRunning = state == FateState.Running;
        return new FateFrame(territory_id, PretendPlay.HomeWorld, PretendPlay.BlackMage, isRunning ? new NearbyFate(fate_id, FateCenter, 40, are_you_fighting) : null, new Dictionary<uint, FateStatus> { [fate_id] = new(state, progress) });
    }

    [Rule("A failed FATE is kept apart from the beaten ones")]
    public static void FailedFate(PretendPlay play)
    {
        Fate(play, MareLamentorum, 1809, true);
        play.Wait(10);
        play.Enter(MareLamentorum);
        play.Update([], Frame(MareLamentorum, 1809, true, FateState.Running, 60));
        play.Update([], Frame(MareLamentorum, 1809, true, FateState.Failed, 60));
        play.WaitForSaves(SavedFate, 2);
        play.Expect("FATE entries", 1, play.Count("encounters WHERE fate_farm = 1"));
        var tally = FateFarms.Tallies((int)play.Number("SELECT id FROM encounters WHERE fate_farm = 1")).Single();
        play.Expect("beaten and failed", (1, 1), (tally.Beaten, tally.Failed));
    }

    [Rule("Going to another ward or world is another visit, and coming straight back is the same one")]
    public static void Wards(PretendPlay play)
    {
        play.Settings.TrackPassersby = true;
        play.Run(HellOnRails, true, ["Old Neighbor"]);
        foreach (var (ward, world) in new[] { (5, PretendPlay.HomeWorld), (5, PretendPlay.HomeWorld), (6, PretendPlay.HomeWorld), (6, 57u) })
        {
            play.Ward = ward;
            play.World = world;
            play.Enter(Mist);
            play.See("Old Neighbor");
        }

        play.LogOut();
        play.Expect("visits", 3, play.Count($"encounters WHERE zone_visit = 1 AND territory_type_id = {Mist}"));
        play.Expect("times passed", 3, play.Known("Old Neighbor").OverworldSeenCount);
        play.ExpectTimesSeen("Old Neighbor", 1);
    }

    [Rule("Passing people can be saved in cities only, or not at all")]
    public static void Areas(PretendPlay play)
    {
        play.Settings.TrackPassersby = true;
        play.Settings.OverworldAreas = OverworldAreas.Cities;
        play.Run(HellOnRails, true, ["Old Friend"]);
        play.Enter(MareLamentorum);
        play.See("Old Friend");
        play.Expect("times passed in the wild", 0, play.Known("Old Friend").OverworldSeenCount);
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.See("Old Friend");
        play.Expect("times passed in a city", 1, play.Known("Old Friend").OverworldSeenCount);
        play.Settings.TrackPassersby = false;
        play.Wait(120);
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.See("Old Friend");
        play.Expect("times passed once turned off", 1, play.Known("Old Friend").OverworldSeenCount);
    }
}
