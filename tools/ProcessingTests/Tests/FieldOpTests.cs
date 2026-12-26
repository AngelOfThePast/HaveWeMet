using System.Numerics;
using HaveWeMet;

namespace ProcessingTests;

public static class FieldOpTests
{
    private const uint Anemos = 732;
    private const uint SabotenderCorrido = 1332;
    private const uint TheLordOfAnemos = 1337;
    private const uint OccultCrescent = 1252;
    private const uint ForkedTower = 48;
    private const uint CriticalEngagement = 33;
    private const uint ForkedTowerStatus = 4228;
    private static readonly Vector3 FightCenter = new(100, 0, 100);

    [Rule("At a notorious monster, everyone inside the circle is there, and nobody outside it")]
    public static void Circle(PretendPlay play)
    {
        play.Settings.FieldOps.Tracking = FieldOpTracking.Events;
        play.Enter(Anemos);
        Fight(play, SabotenderCorrido);
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.Expect("events", 1, play.Count("encounter_events"));
        play.Expect("people at it", 1, play.Count("encounter_event_players"));
        play.ExpectOnPlayerList("Inside Fighter", true);
        play.ExpectOnPlayerList("Far Away", false);
    }

    [Rule("Coming back to the same fight within 15 minutes is one event, later is another")]
    public static void Rejoin(PretendPlay play)
    {
        play.Settings.FieldOps.Tracking = FieldOpTracking.Events;
        play.Enter(Anemos);
        Fight(play, SabotenderCorrido);
        play.See();
        play.Wait(14);
        Fight(play, SabotenderCorrido);
        play.See();
        play.Expect("events after 14 minutes", 1, play.Count("encounter_events"));
        play.Wait(16);
        Fight(play, SabotenderCorrido);
        play.Expect("events after 16 more", 2, play.Count("encounter_events"));
    }

    [Rule("A visit with several fights is one meeting")]
    public static void OneVisit(PretendPlay play)
    {
        play.Settings.FieldOps.Tracking = FieldOpTracking.Events;
        play.Enter(Anemos);
        Fight(play, SabotenderCorrido);
        play.See();
        Fight(play, TheLordOfAnemos);
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.Expect("events", 2, play.Count("encounter_events"));
        play.ExpectTimesSeen("Inside Fighter", 1);
    }

    private static void Fight(PretendPlay play, uint fate_id, EncounterEventType type = EncounterEventType.NotoriousMonster)
    {
        var people = new List<PlayerData>
        {
            play.Person("Inside Fighter", position: FightCenter),
            play.Person("Far Away", position: FightCenter + new Vector3(500, 0, 0)),
        };
        var fight = new FieldOpEvent(type, fate_id, FightCenter, 40);
        play.Update(people, field_op_event: fight);
        play.Update(people, field_op_event: fight);
    }

    [Rule("Each raid is its own event with its own clear, and one visit is still one meeting")]
    public static void Raids(PretendPlay play)
    {
        play.Settings.FieldOps.Tracking = FieldOpTracking.Events;
        play.Enter(OccultCrescent);
        for (var raid = 0; raid < 2; raid++)
        {
            Fight(play, ForkedTower, EncounterEventType.FieldOpRaid);
            play.Expect($"raids cleared before clearing raid {raid + 1}", raid, play.Count("encounter_events WHERE cleared = 1"));
            ServiceContext.FieldOpService.MarkOpenRaidCleared();
            play.See();
            play.Wait(5);
        }

        play.Enter(PretendPlay.LimsaLowerDecks);
        play.Expect("raids", 2, play.Count("encounter_events"));
        play.Expect("cleared raids", 2, play.Count("encounter_events WHERE cleared = 1"));
        play.ExpectTimesSeen("Inside Fighter", 1);
        play.Expect("raids together", (2, 2), RepositoryContext.PlayerEncounterRepository.GetFieldOpRaidCounts(play.Known("Inside Fighter").Id)[ForkedTower]);
    }

    [Rule("A raid that wasn't cleared stays that way, and a reward outside a raid clears nothing")]
    public static void NoClear(PretendPlay play)
    {
        play.Settings.FieldOps.Tracking = FieldOpTracking.Events;
        play.Enter(OccultCrescent);
        Fight(play, ForkedTower, EncounterEventType.FieldOpRaid);
        play.See();
        Fight(play, CriticalEngagement, EncounterEventType.CriticalEngagement);
        ServiceContext.FieldOpService.MarkOpenRaidCleared();
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.Expect("events", 2, play.Count("encounter_events"));
        play.Expect("cleared events", 0, play.Count("encounter_events WHERE cleared = 1"));
    }

    [Rule("In a raid, only people with its status are there, however close the others stand")]
    public static void JoinedStatus(PretendPlay play)
    {
        play.Settings.FieldOps.Tracking = FieldOpTracking.Events;
        play.Enter(OccultCrescent);
        var raider = play.Person("Inside Raider");
        raider.StatusIds = [ForkedTowerStatus];
        play.Update([raider, play.Person("Outside Watcher")], field_op_event: new FieldOpEvent(EncounterEventType.FieldOpRaid, ForkedTower, Vector3.Zero, 100, [ForkedTowerStatus]));
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.ExpectOnPlayerList("Inside Raider", true);
        play.ExpectOnPlayerList("Outside Watcher", false);
    }

    [Rule("Critical engagements and notorious monsters can each be turned off")]
    public static void TurnedOff(PretendPlay play)
    {
        play.Settings.FieldOps.Tracking = FieldOpTracking.Events;
        play.Settings.FieldOps.TrackCriticalEngagements = false;
        play.Enter(OccultCrescent);
        Fight(play, CriticalEngagement, EncounterEventType.CriticalEngagement);
        play.Expect("critical engagements", 0, play.Count("encounter_events"));
        play.ExpectOnPlayerList("Inside Fighter", false);
        play.Settings.FieldOps.TrackCriticalEngagements = true;
        Fight(play, CriticalEngagement, EncounterEventType.CriticalEngagement);
        play.Expect("critical engagements once on", 1, play.Count("encounter_events"));
    }

    [Rule("Field ops can save nobody, only your party, or everyone nearby")]
    public static void Who(PretendPlay play)
    {
        play.Party.Add("Party Member");
        foreach (var (tracking, party, nearby) in new[] { (FieldOpTracking.DontTrack, 0, 0), (FieldOpTracking.Party, 1, 0), (FieldOpTracking.Instance, 2, 1) })
        {
            play.Settings.FieldOps.Tracking = tracking;
            play.Enter(Anemos);
            play.See("Party Member", "Near Stranger");
            play.Enter(PretendPlay.LimsaLowerDecks);
            play.Expect($"party member meetings with {tracking}", party, play.Count("player_encounters pe JOIN players p ON p.id = pe.player_id WHERE p.name = 'Party Member'"));
            play.Expect($"stranger meetings with {tracking}", nearby, play.Count("player_encounters pe JOIN players p ON p.id = pe.player_id WHERE p.name = 'Near Stranger'"));
        }
    }

    [Rule("Two visits put together are one meeting, with the fights of both")]
    public static void Merge(PretendPlay play)
    {
        play.Settings.FieldOps.Tracking = FieldOpTracking.Events;
        play.Enter(Anemos);
        Fight(play, SabotenderCorrido);
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.See();
        play.Wait(30);
        play.Enter(Anemos);
        Fight(play, TheLordOfAnemos);
        play.Enter(PretendPlay.LimsaLowerDecks);
        var laterId = (int)play.Number($"SELECT MAX(id) FROM encounters WHERE territory_type_id = {Anemos}");
        var earlierId = FieldOpVisits.EarlierVisit(laterId);
        play.Expect("found the earlier visit", true, earlierId != null);
        RepositoryContext.EncounterRepository.SetNotes(earlierId!.Value, "good party");
        RepositoryContext.EncounterRepository.SetNotes(laterId, "bad party");
        RepositoryContext.EncounterRepository.SetRating(laterId, EncounterRating.Favorite);
        PinnedRuns.Toggle(play.Known("Inside Fighter").Id, laterId);
        FieldOpVisits.RequestMerge(laterId, earlierId!.Value);
        play.See();
        play.Expect("visits", 1, play.Count($"encounters WHERE territory_type_id = {Anemos}"));
        play.Expect("fights in it", 2, play.Count($"encounter_events WHERE encounter_id = {earlierId}"));
        var (rating, notes) = RepositoryContext.EncounterRepository.GetMemory(earlierId.Value);
        play.Expect("notes of both", "good party\nbad party", notes);
        play.Expect("rating", EncounterRating.Favorite, rating);
        play.Expect("pinned to the one visit", true, PinnedRuns.IsPinned(play.Known("Inside Fighter").Id, earlierId.Value));
        play.ExpectTimesSeen("Inside Fighter", 1);
    }

    [Rule("Phantom jobs are saved with the class they were used on")]
    public static void PhantomJob(PretendPlay play)
    {
        play.Settings.FieldOps.Tracking = FieldOpTracking.Instance;
        var phantomKnight = PhantomJobs.Get(1)!;
        play.YourStatuses = [phantomKnight.StatusId];
        play.Enter(OccultCrescent);
        var knight = play.Person("Phantom Friend");
        knight.StatusIds = [phantomKnight.StatusId];
        play.Update([knight]);
        play.Update([knight]);
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.Expect("their pairs", 1, play.Count($"player_encounters WHERE job_pairs LIKE '%{PretendPlay.WhiteMage}%{phantomKnight.Id}%'"));
        play.Expect("your pairs", 1, play.Count($"encounters WHERE your_job_pairs LIKE '%{PretendPlay.BlackMage}%{phantomKnight.Id}%'"));
    }

    [Rule("Deaths at a fight are counted for the fight and the visit")]
    public static void Deaths(PretendPlay play)
    {
        play.Settings.FieldOps.Tracking = FieldOpTracking.Events;
        play.Enter(Anemos);
        Fight(play, SabotenderCorrido);
        var fight = new FieldOpEvent(EncounterEventType.NotoriousMonster, SabotenderCorrido, FightCenter, 40);
        play.Update([play.Person("Inside Fighter", is_dead: true, position: FightCenter)], are_you_dead: true, field_op_event: fight);
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.Expect("their deaths at the fight", 1, play.Number("SELECT SUM(deaths) FROM encounter_event_players"));
        play.Expect("your deaths at the fight", 1, play.Number("SELECT your_deaths FROM encounter_events"));
        play.Expect("their deaths on the visit", 1, play.Number("SELECT SUM(deaths) FROM player_encounters"));
    }

    [Rule("Putting the visit you are on together with the last one keeps counting right")]
    public static void MergeWhileThere(PretendPlay play)
    {
        play.Settings.FieldOps.Tracking = FieldOpTracking.Events;
        play.Enter(Anemos);
        Fight(play, SabotenderCorrido);
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.See();
        play.Enter(Anemos);
        Fight(play, TheLordOfAnemos);
        var visitId = ServiceContext.EncounterService.CurrentEncounter!.Id;
        FieldOpVisits.RequestMerge(visitId, FieldOpVisits.EarlierVisit(visitId)!.Value);
        Fight(play, TheLordOfAnemos);
        play.See();
        play.Wait(20);
        Fight(play, SabotenderCorrido);
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.Expect("visits", 1, play.Count($"encounters WHERE territory_type_id = {Anemos}"));
        play.Expect("fights in it", 3, play.Count("encounter_events"));
        play.ExpectTimesSeen("Inside Fighter", 1);
    }

    [Rule("HWM reloading in the middle of a fight carries on the same fight and visit")]
    public static void ReloadInFight(PretendPlay play)
    {
        play.Settings.FieldOps.Tracking = FieldOpTracking.Events;
        play.Enter(Anemos);
        Fight(play, SabotenderCorrido);
        play.Reload();
        play.Settings.FieldOps.Tracking = FieldOpTracking.Events;
        Fight(play, SabotenderCorrido);
        play.See();
        Fight(play, TheLordOfAnemos);
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.Expect("visits", 1, play.Count($"encounters WHERE territory_type_id = {Anemos}"));
        play.Expect("fights", 2, play.Count("encounter_events"));
        play.ExpectTimesSeen("Inside Fighter", 1);
    }
}
