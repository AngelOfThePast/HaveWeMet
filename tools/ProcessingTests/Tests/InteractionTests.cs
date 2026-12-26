using System.Numerics;
using HaveWeMet;

namespace ProcessingTests;

public static class InteractionTests
{
    private const uint HellOnRails = 1308;
    private const uint Everkeep = 1201;
    private const uint MareLamentorum = 959;
    private const uint Anemos = 732;
    private const uint Wave = 16;

    [Rule("An emote with a stranger saves them and an interaction, without adding to times seen")]
    public static void Stranger(PretendPlay play)
    {
        play.Settings.TrackPassersby = true;
        Arrive(play, PretendPlay.LimsaLowerDecks);
        ToYou(play, "Waving Stranger");
        play.Wait(1);
        ToYou(play, "Waving Stranger");
        play.LogOut();
        play.ExpectOnPlayerList("Waving Stranger", true);
        Expect(play, 1, 2);
        play.ExpectTimesSeen("Waving Stranger", 0);
    }

    [Rule("Leaving the zone ends an interaction, and the next emote starts a new one")]
    public static void Leaving(PretendPlay play)
    {
        Arrive(play, PretendPlay.LimsaLowerDecks);
        ToYou(play, "Waving Stranger");
        Arrive(play, MareLamentorum);
        Arrive(play, PretendPlay.LimsaLowerDecks);
        ToYou(play, "Waving Stranger");
        Expect(play, 2, 2);
    }

    [Rule("Two strangers emoting with each other are nobody's business")]
    public static void Others(PretendPlay play)
    {
        Arrive(play, PretendPlay.LimsaLowerDecks);
        Between(play, "Couple One", "Couple Two");
        Untargeted(play, "Couple One");
        Expect(play, 0, 0);
        play.ExpectOnPlayerList("Couple One", false);
    }

    [Rule("Two people who emote with you are two interactions, until they emote with each other")]
    public static void Grouped(PretendPlay play)
    {
        Arrive(play, PretendPlay.LimsaLowerDecks);
        GroupsWhenTheyEmote(play);
    }

    [Rule("Two interactions that become one keep the notes of both")]
    public static void NotesOfBoth(PretendPlay play)
    {
        Arrive(play, PretendPlay.LimsaLowerDecks);
        ToYou(play, "Waving One");
        ToYou(play, "Waving Two");
        play.Change("UPDATE encounters SET notes = 'met ' || id WHERE interaction = 1");
        Between(play, "Waving One", "Waving Two");
        play.Expect("notes kept", 1, play.Count("encounters WHERE interaction = 1 AND notes LIKE 'met %' || char(10) || 'met %'"));
    }

    [Rule("In a duty, people group the same way, and the duty itself stays one meeting")]
    public static void GroupedInDuty(PretendPlay play)
    {
        play.Settings.SaveAllInteractions = true;
        Arrive(play, HellOnRails, "Waving One", "Waving Two", "Quiet One");
        GroupsWhenTheyEmote(play);
        play.Clear();
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.See();
        play.Expect("duties", 1, play.Count($"encounters WHERE territory_type_id = {HellOnRails} AND interaction = 0"));
        play.Expect("people met in the duty", 3, play.Count("player_encounters p JOIN encounters e ON e.id = p.encounter_id WHERE e.interaction = 0"));
        foreach (var name in new[] { "Waving One", "Waving Two", "Quiet One" })
        {
            play.ExpectTimesSeen(name, 1);
        }
    }

    [Rule("In a field op, people group the same way")]
    public static void GroupedInFieldOp(PretendPlay play)
    {
        play.Settings.SaveAllInteractions = true;
        Arrive(play, Anemos);
        GroupsWhenTheyEmote(play);
    }

    [Rule("People who emoted with each other first are one interaction once both emote with you")]
    public static void LinkedFirst(PretendPlay play)
    {
        Arrive(play, PretendPlay.LimsaLowerDecks);
        Between(play, "Waving One", "Waving Two");
        ToYou(play, "Waving One");
        ToYou(play, "Waving Two");
        Expect(play, 1, 2);
    }

    [Rule("Three people linked through one of them are one interaction")]
    public static void Chain(PretendPlay play)
    {
        Arrive(play, PretendPlay.LimsaLowerDecks);
        ToYou(play, "Waving One");
        ToYou(play, "Waving Two");
        ToYou(play, "Waving Three");
        Between(play, "Waving One", "Waving Two");
        Between(play, "Waving Three", "Waving Two");
        Expect(play, 1, 5);
        play.Expect("people in it", 3, play.Number("SELECT COUNT(DISTINCT player_id) FROM interactions"));
    }

    [Rule("Someone who joins in later brings the emotes between them, with who each was for")]
    public static void Held(PretendPlay play)
    {
        Arrive(play, PretendPlay.LimsaLowerDecks);
        ToYou(play, "Waving One");
        Between(play, "Waving One", "Waving Two");
        Expect(play, 1, 1);
        play.ExpectOnPlayerList("Waving Two", false);
        ToYou(play, "Waving Two");
        Expect(play, 1, 3);
        play.Expect("emotes for the one who joined", 1, play.Count($"interactions WHERE target_player_id = {play.Known("Waving Two").Id}"));
    }

    [Rule("With grouping off, everyone keeps their own interaction")]
    public static void GroupingOff(PretendPlay play)
    {
        play.Settings.GroupInteractions = false;
        play.Settings.SaveAllInteractions = true;
        Arrive(play, PretendPlay.LimsaLowerDecks);
        ToYou(play, "Waving One");
        ToYou(play, "Waving Two");
        Between(play, "Waving One", "Waving Two");
        Expect(play, 2, 2);
        Arrive(play, HellOnRails, "Waving One", "Waving Two");
        ToYou(play, "Waving One");
        ToYou(play, "Waving Two");
        Between(play, "Waving One", "Waving Two");
        Expect(play, 4, 4);
    }

    [Rule("An emote at nobody belongs to whoever you or they last emoted with")]
    public static void AtNobody(PretendPlay play)
    {
        Arrive(play, PretendPlay.LimsaLowerDecks);
        Untargeted(play, null, "Waving One");
        Expect(play, 0, 0);
        ToYou(play, "Waving One");
        Untargeted(play, "Waving One");
        Untargeted(play, null, "Waving One");
        Untargeted(play, "Dancing Bystander");
        Expect(play, 1, 3);
        play.Expect("from you", 1, play.Count("interactions WHERE from_you = 1 AND is_untargeted = 1"));
        play.ExpectOnPlayerList("Dancing Bystander", false);
    }

    [Rule("Emotes in a duty are only saved when that is turned on")]
    public static void InDuty(PretendPlay play)
    {
        Arrive(play, HellOnRails, "Dancing Tank");
        ToYou(play, "Dancing Tank");
        Expect(play, 0, 0);
        play.Settings.SaveAllInteractions = true;
        ToYou(play, "Dancing Tank");
        Expect(play, 1, 1);
    }

    [Rule("The next duty starts new interactions, and who was grouped before doesn't matter")]
    public static void NextDuty(PretendPlay play)
    {
        play.Settings.SaveAllInteractions = true;
        Arrive(play, HellOnRails, "Waving One", "Waving Two");
        GroupsWhenTheyEmote(play);
        Arrive(play, Everkeep, "Waving One", "Waving Two");
        ToYou(play, "Waving One");
        ToYou(play, "Waving Two");
        Expect(play, 3, 5);
        play.ExpectTimesSeen("Waving One", 2);
    }

    [Rule("Emotes during a farm party don't break up its group or add runs")]
    public static void DuringFarm(PretendPlay play)
    {
        play.Settings.SaveAllInteractions = true;
        for (var run = 0; run < 2; run++)
        {
            play.Listing = play.ListingBy("Farm Leader", HellOnRails);
            Arrive(play, HellOnRails, "Farm Leader", "Farm Regular");
            ToYou(play, "Farm Leader");
            ToYou(play, "Farm Regular");
            Between(play, "Farm Leader", "Farm Regular");
            play.Wait(10);
            play.See("Farm Leader", "Farm Regular");
            play.Clear();
            Arrive(play, PretendPlay.LimsaLowerDecks);
        }

        Expect(play, 2, 6);
        play.ExpectTimesSeen("Farm Leader", 1);
        play.Expect("clears", 2, play.Count($"encounters WHERE territory_type_id = {HellOnRails} AND interaction = 0"));
        play.Expect("runs in the group", 2, RunGroups.Find((int)play.Number($"SELECT MIN(id) FROM encounters WHERE territory_type_id = {HellOnRails} AND interaction = 0"))?.Runs.Count ?? 0);
    }

    [Rule("A reload in a duty after an emote carries on the duty, not the interaction")]
    public static void ReloadInDuty(PretendPlay play)
    {
        play.Settings.SaveAllInteractions = true;
        Arrive(play, HellOnRails, "Dancing Tank");
        ToYou(play, "Dancing Tank");
        play.Reload();
        play.Settings.SaveAllInteractions = true;
        play.See("Dancing Tank");
        ToYou(play, "Dancing Tank");
        play.Expect("duties", 1, play.Count("encounters WHERE interaction = 0 AND zone_visit = 0"));
        play.ExpectTimesSeen("Dancing Tank", 1);
        play.Expect("emotes", 2, play.Count("interactions"));
    }

    private static void GroupsWhenTheyEmote(PretendPlay play)
    {
        ToYou(play, "Waving One");
        ToYou(play, "Waving Two");
        Expect(play, 2, 2);
        Between(play, "Waving One", "Waving Two");
        Expect(play, 1, 3);
        play.Expect("people in it", 2, play.Number("SELECT COUNT(DISTINCT player_id) FROM interactions"));
    }

    private static void Arrive(PretendPlay play, uint territory_id, params string[] names)
    {
        play.Enter(territory_id);
        play.See(names);
    }

    private static void ToYou(PretendPlay play, string name)
    {
        var person = play.Person(name);
        play.Update([person], emotes: new EmoteFrame([new SeenEmote(person, Wave, false, false, play.Now, Vector2.Zero, 1)], [], []));
    }

    private static void Between(PretendPlay play, string from, string to)
    {
        var (first, second) = (play.Person(from), play.Person(to));
        play.Update([first, second], emotes: new EmoteFrame([], [new EmoteBetweenOthers(first, second, Wave, false, play.Now, 1)], []));
    }

    private static void Untargeted(PretendPlay play, string? from, params string[] nearby)
    {
        var person = from == null ? null : play.Person(from);
        var people = nearby.Select(n => play.Person(n)).ToList();
        play.Update(person == null ? people : [person], emotes: new EmoteFrame([], [], [new UntargetedEmote(person, Wave, false, play.Now, 1)]));
    }

    private static void Expect(PretendPlay play, int interactions, int emotes)
    {
        play.Expect("interactions", interactions, play.Count("encounters WHERE interaction = 1"));
        play.Expect("emotes", emotes, play.Count("interactions"));
    }
}
