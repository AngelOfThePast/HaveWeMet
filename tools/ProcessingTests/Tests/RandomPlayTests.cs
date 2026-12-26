using System.Numerics;
using FFXIVClientStructs.FFXIV.Client.Game.Fate;
using HaveWeMet;

namespace ProcessingTests;

// Evenings made up by dice, so HWM meets orders of things nobody would think to write a test for. The same number always gives the same evening.
public static class RandomPlayTests
{
    private const int StepsPerEvening = 60;
    private const int BackgroundMilliseconds = 200;
    private const int HighestBaseId = 20000;
    private const uint OtherWorld = 57;
    private const int PeopleCount = 14;
    private const uint Wave = 16;
    private const uint FirstFate = 1800;

    private static uint[] Duties { get; } = [1308, 1201, 1209, 1372, 1279, 1048, 1034, 431, 791];
    private static uint[] Overworlds { get; } = [PretendPlay.LimsaLowerDecks, 959, 958];
    private static uint[] FieldOps { get; } = [732, 1252];
    private static Vector3 Center { get; } = new(100, 0, 100);
    private static HuntMarkInfo[] Marks { get; } = Enumerable.Range(1, HighestBaseId).Select(i => HuntMarks.Of((uint)i))
                                                                                     .Where(m => m != null)
                                                                                     .Select(m => m!.Value)
                                                                                     .DistinctBy(m => m.MarkId)
                                                                                     .Where(m => m.Rank == HuntRank.A || m.Rank == HuntRank.S)
                                                                                     .ToArray();

    [Rule("However an evening goes, the counts match what is saved")]
    public static void Evenings(PretendPlay play) => Play(play, 1);

    [Rule("However an evening with crashes goes, the counts match what is saved")]
    public static void SecondEvening(PretendPlay play) => Play(play, 2);

    [Rule("However an evening with passersby goes, the counts match what is saved")]
    public static void ThirdEvening(PretendPlay play) => Play(play, 3);

    // Plays many evenings, for looking for bugs rather than guarding against them.
    public static int PlayMany(int count, int first)
    {
        FakeGame.Start(false);
        var failures = 0;
        for (var seed = first; seed < first + count; seed++)
        {
            var steps = new List<string>();
            string? problem = null;
            try
            {
                using var play = new PretendPlay();
                Play(play, seed, steps);
            }
            catch (Exception failure)
            {
                Thread.Sleep(BackgroundMilliseconds);
                problem = failure.Message;
            }

            problem ??= FakeGame.Errors.Count == 0 ? null : $"HWM logged an error: {FakeGame.Errors[0]}";
            if (problem != null)
            {
                failures++;
                Console.WriteLine($"Evening {seed}, after {steps.Count} steps: {problem}\n    last: {string.Join(" | ", steps.TakeLast(25))}");
            }
        }

        FakeGame.DeleteFolder();
        Console.WriteLine($"{count - failures} of {count} evenings passed");
        return failures == 0 ? 0 : 1;
    }

    private static void Play(PretendPlay play, int seed, List<string>? steps = null)
    {
        steps ??= [];
        var dice = new Random(seed);
        play.Settings.TrackPassersby = dice.Next(2) == 0;
        play.Settings.FieldOps.Tracking = dice.Next(2) == 0 ? FieldOpTracking.Events : play.Settings.FieldOps.Tracking;
        play.Settings.PlayerSortOrder = Pick(dice, Enum.GetValues<PlayerSortOrder>());
        play.Friends.Add(Name(0));
        play.Enter(PretendPlay.LimsaLowerDecks);
        for (var step = 0; step < StepsPerEvening; step++)
        {
            Step(play, dice, steps);
            ExpectMatchingCounts(play);
        }

        // Groups, tags and the player list are saved and loaded in the background.
        Thread.Sleep(BackgroundMilliseconds);
        play.Finish();
        play.LogOut();
        ExpectMatchingCounts(play);
        play.Expect("people still in something that ended", 0, play.Count("player_encounters pe JOIN encounters e ON e.id = pe.encounter_id WHERE pe.ended = 0 AND e.ended > 0"));
        play.Expect("things that never ended", 0, play.Count("encounters WHERE ended = 0"));
    }

    private static void Step(PretendPlay play, Random dice, List<string> steps)
    {
        switch (dice.Next(20))
        {
            case 0 or 1 or 2 or 3:
                PlayDuty(play, dice, steps, Pick(dice, Duties));
                break;
            case 4 or 5:
                PlayDuty(play, dice, steps, DeepDungeonTerritory(dice));
                break;
            case 6:
                PlayFieldOp(play, dice, steps);
                break;
            case 7 or 8:
                Wander(play, dice, steps);
                break;
            case 9:
                DeleteEncounter(play, dice, steps);
                break;
            case 10:
                DeletePlayer(play, dice, steps);
                break;
            case 11 or 12:
                RideTrain(play, dice, steps);
                break;
            case 13:
                Sort(play, dice, steps);
                break;
            case 14:
                Rename(play, dice, steps);
                break;
            case 15 or 16:
                UseGroups(play, dice, steps);
                break;
            case 17 or 18:
                ChangeMemory(play, dice, steps);
                break;
            default:
                steps.Add("log out");
                play.LogOut();
                play.Enter(PretendPlay.LimsaLowerDecks);
                break;
        }

        play.Wait(dice.Next(1, 90));
    }

    private static void PlayDuty(PretendPlay play, Random dice, List<string> steps, uint territory_id)
    {
        var party = People(dice, 7);
        play.Party.Clear();
        play.Party.UnionWith(party.Take(dice.Next(party.Length + 1)));
        play.Listing = dice.Next(3) == 0 && party.Length > 0 ? play.ListingBy(party[0], territory_id) : null;
        var entered = play.Now;
        play.Enter(territory_id);
        var entrySteps = steps.Count;
        steps.Add($"enter {territory_id} with {string.Join(",", party)}");
        for (var moment = dice.Next(1, 7); moment > 0; moment--)
        {
            HappenInDuty(play, dice, steps, party);
        }

        if (steps.Skip(entrySteps).Contains("clear") && DeepDungeonSets.Of(territory_id) == null && DutyCategories.HasClears(territory_id))
        {
            play.Expect("cleared duties saved as not cleared", 0, play.Count($"encounters WHERE territory_type_id = {territory_id} AND created >= {entered} AND cleared = 0"));
            play.Expect("runs saved for one duty", true, play.Count($"encounters WHERE territory_type_id = {territory_id} AND created >= {entered}") <= 1);
        }

        play.Listing = null;
        play.Enter(PretendPlay.LimsaLowerDecks);
        steps.Add("leave");
    }

    private static void HappenInDuty(PretendPlay play, Random dice, List<string> steps, string[] party)
    {
        var moment = dice.Next(9);
        if (moment < 4)
        {
            var seen = party.Where(_ => dice.Next(5) > 0).ToList();
            steps.Add($"see {string.Join(",", seen)}");
            play.Update(seen.Select(p => play.Person(p, dice.Next(4) == 0 ? PretendPlay.BlackMage : PretendPlay.WhiteMage, dice.Next(6) == 0)).ToList(), are_you_dead: dice.Next(6) == 0);
        }
        else if (moment == 4)
        {
            steps.Add("wipe");
            play.Wipe();
        }
        else if (moment == 5)
        {
            steps.Add("clear");
            play.Clear();
        }
        else
        {
            Interrupt(play, dice, steps, moment);
        }

        play.Wait(dice.Next(0, 15));
    }

    private static void Interrupt(PretendPlay play, Random dice, List<string> steps, int moment)
    {
        if (moment == 6)
        {
            steps.Add("reload");
            play.Reload();
        }
        else if (moment == 7 && dice.Next(2) == 0)
        {
            steps.Add("crash");
            play.Crash();
        }
    }

    private static void PlayFieldOp(PretendPlay play, Random dice, List<string> steps)
    {
        var people = People(dice, 8);
        play.Party.Clear();
        play.Party.UnionWith(people.Take(2));
        var territoryId = Pick(dice, FieldOps);
        play.Enter(territoryId);
        steps.Add($"field op {territoryId}");
        for (var moment = dice.Next(1, 6); moment > 0; moment--)
        {
            FieldOpEvent? fight = dice.Next(2) == 0 ? new FieldOpEvent(territoryId == FieldOps[0] ? EncounterEventType.NotoriousMonster : EncounterEventType.CriticalEngagement, territoryId == FieldOps[0] ? 1332u : 33u, Center, 40) : null;
            steps.Add(fight == null ? "walk" : "fight");
            play.Update(people.Select(p => play.Person(p, position: Center + new Vector3(dice.Next(2) * 500, 0, 0))).ToList(), field_op_event: fight);
            Interrupt(play, dice, steps, dice.Next(5, 9));
        }

        play.Enter(PretendPlay.LimsaLowerDecks);
        steps.Add("leave");
    }

    private static void Wander(PretendPlay play, Random dice, List<string> steps)
    {
        var territoryId = Pick(dice, Overworlds);
        play.Enter(territoryId);
        steps.Add($"wander {territoryId}");
        for (var moment = dice.Next(1, 8); moment > 0; moment--)
        {
            var people = People(dice, 5).Select(p => play.Person(p, position: Center)).ToList();
            var kind = dice.Next(5);
            if (kind == 0 && people.Count > 0)
            {
                steps.Add($"{people[0].Name} waves");
                play.Update(people, emotes: new EmoteFrame([new SeenEmote(people[0], Wave, dice.Next(2) == 0, false, play.Now, Vector2.Zero, 1)], [], []));
            }
            else if (kind == 1 && territoryId != PretendPlay.LimsaLowerDecks)
            {
                steps.Add("fate");
                Fate(play, dice, territoryId, people);
            }
            else
            {
                steps.Add($"pass {string.Join(",", people.Select(p => p.Name))}");
                play.Update(people);
            }

            play.Wait(dice.Next(0, 20));
            Interrupt(play, dice, steps, dice.Next(5, 9));
        }
    }

    private static void Fate(PretendPlay play, Random dice, uint territory_id, List<PlayerData> people)
    {
        const string savedFate = "[Fate] Saved FATE";
        var savedBefore = FakeGame.TimesLogged(savedFate);
        var fateId = FirstFate + (uint)dice.Next(12);
        foreach (var (state, progress) in new (FateState, byte)[] { (FateState.Running, 10), (FateState.Running, 100), (FateState.Ended, 100) })
        {
            var fight = state == FateState.Running ? new NearbyFate(fateId, Center, 40, true) : (NearbyFate?)null;
            play.Update(people, new FateFrame(territory_id, PretendPlay.HomeWorld, PretendPlay.BlackMage, fight, new Dictionary<uint, FateStatus> { [fateId] = new(state, progress) }));
        }

        play.WaitForSaves(savedFate, savedBefore + 1);
    }

    private static void RideTrain(PretendPlay play, Random dice, List<string> steps)
    {
        var rank = dice.Next(3) == 0 ? HuntRank.S : HuntRank.A;
        play.Enter(959);
        steps.Add($"hunt {rank}");
        for (var kill = dice.Next(1, 6); kill > 0; kill--)
        {
            var riders = People(dice, 6).Select(p => play.Person(p)).ToList();
            var mark = Pick(dice, Marks.Where(m => m.Rank == rank).ToArray());
            foreach (var hp in new uint[] { 100, 50, 0 })
            {
                play.Update(riders, marks: [new VisibleMark((ulong)play.Now, mark, hp, 100, Center)]);
            }

            steps.Add($"kill {mark.MarkId} with {string.Join(",", riders.Select(r => r.Name))}");
            play.Update(riders);
            play.Wait(dice.Next(0, 3));
            Interrupt(play, dice, steps, dice.Next(5, 9));
        }

        play.Wait(dice.Next(0, 12));
        play.See();
    }

    // Everything you can do to the people on your list by hand.
    private static void Sort(PretendPlay play, Random dice, List<string> steps)
    {
        var player = ServiceContext.PlayerDataService.GetPlayer(play.ContentIdOf(Name(dice.Next(PeopleCount))));
        if (player == null)
        {
            return;
        }

        var name = $"Mine {dice.Next(3)}";
        steps.Add($"sort {player.Name} into {name}");
        if (dice.Next(2) == 0)
        {
            ServiceContext.TagService.CreateTag(name);
            var tag = ServiceContext.TagService.GetTagByName(name)!;
            PlayerTagService.AssignTag(player.Id, tag.Id);
            if (dice.Next(3) == 0)
            {
                ServiceContext.TagService.DeleteTag(tag);
            }

            return;
        }

        var medalId = (int)play.Number($"SELECT id FROM player_encounters WHERE player_id = {player.Id} ORDER BY id DESC LIMIT 1");
        if (medalId > 0)
        {
            player.Notes = name;
            ServiceContext.PlayerDataService.UpdatePlayer(player);
        }
    }

    private static void UseGroups(PretendPlay play, Random dice, List<string> steps)
    {
        var groups = ServiceContext.GroupService.GetGroups();
        var kind = groups.Count == 0 ? 0 : dice.Next(6);
        var group = groups.Count == 0 ? null : Pick(dice, groups.ToArray());
        switch (kind)
        {
            case 0:
                steps.Add("create a group");
                ServiceContext.GroupService.CreateGroup($"Group {dice.Next(100)}");
                break;
            case 1:
                steps.Add($"delete group {group!.Id}");
                ServiceContext.GroupService.DeleteGroup(group);
                break;
            case 2:
                steps.Add($"duties add to group {group!.Id}");
                play.Settings.Content.DefaultCategoryIds = [group.Id];
                break;
            case 3:
                steps.Add($"settings for group {group!.Id}");
                ServiceContext.GroupService.MoveGroupToSettings(group.Id);
                break;
            default:
                var player = ServiceContext.PlayerDataService.GetPlayer(play.ContentIdOf(Name(dice.Next(PeopleCount))));
                if (player != null && kind == 4)
                {
                    steps.Add($"{player.Name} into group {group!.Id}");
                    PlayerGroupService.AssignGroupToPlayer(player.Id, group.Id, GroupSource.Manual);
                }
                else if (player != null)
                {
                    steps.Add($"{player.Name} out of group {group!.Id}");
                    PlayerGroupService.RemoveSourceFromPlayer(player.Id, group.Id, GroupSource.Manual);
                }

                break;
        }
    }

    // Correcting what HWM saved: clears, medals, and one person's meeting.
    private static void ChangeMemory(PretendPlay play, Random dice, List<string> steps)
    {
        var meetingId = (int)play.Number($"SELECT pe.id FROM player_encounters pe JOIN encounters e ON e.id = pe.encounter_id WHERE e.ended > 0 ORDER BY pe.id DESC LIMIT 1 OFFSET {dice.Next(12)}");
        if (meetingId <= 0)
        {
            return;
        }

        var encounterId = (int)play.Number($"SELECT encounter_id FROM player_encounters WHERE id = {meetingId}");
        var playerId = (int)play.Number($"SELECT player_id FROM player_encounters WHERE id = {meetingId}");
        switch (dice.Next(3))
        {
            case 0:
                steps.Add($"toggle clear of {encounterId}");
                PlayerEncounterService.SetEncounterCleared(encounterId, dice.Next(2) == 0);
                break;
            case 1:
                var medal = Pick(dice, Enum.GetValues<EncounterMarker>());
                steps.Add($"{medal} for {playerId} in {encounterId}");
                PlayerEncounterService.ToggleMarker(encounterId, playerId, medal);
                break;
            default:
                steps.Add($"delete meeting {meetingId} of {playerId}");
                PlayerEncounterService.DeletePlayerEncounter(meetingId);
                break;
        }
    }

    // Someone comes back with another name on another world.
    private static void Rename(PretendPlay play, Random dice, List<string> steps)
    {
        var renamed = play.Person(Name(dice.Next(PeopleCount)));
        renamed.Name = $"Renamed {dice.Next(100)}";
        renamed.HomeWorld = OtherWorld;
        steps.Add($"{renamed.ContentId} is now {renamed.Name}");
        play.Enter(Duties[0]);
        play.Update([renamed]);
        play.Enter(PretendPlay.LimsaLowerDecks);
    }

    private static void DeleteEncounter(PretendPlay play, Random dice, List<string> steps)
    {
        var encounterId = (int)play.Number($"SELECT id FROM encounters WHERE ended > 0 ORDER BY id LIMIT 1 OFFSET {dice.Next(8)}");
        if (encounterId > 0)
        {
            steps.Add($"delete encounter {encounterId}");
            PlayerEncounterService.DeleteEncountersForEveryone([encounterId]);
        }
    }

    private static void DeletePlayer(PretendPlay play, Random dice, List<string> steps)
    {
        var player = ServiceContext.PlayerDataService.GetPlayer(play.ContentIdOf(Name(dice.Next(PeopleCount))));
        if (player != null)
        {
            steps.Add($"delete {player.Name}");
            ServiceContext.PlayerDataService.DeletePlayer(player.Id);
        }
    }

    private static void ExpectMatchingCounts(PretendPlay play)
    {
        play.Expect("errors", "", FakeGame.Errors.FirstOrDefault() ?? "");
        const string meetings = "(SELECT COUNT(DISTINCT pe.encounter_id) FROM player_encounters pe JOIN encounters e ON e.id = pe.encounter_id WHERE pe.player_id = p.id AND e.zone_visit = 0 AND e.interaction = 0)";
        var wrongId = play.Number($"SELECT id FROM players p WHERE seen_count <> {meetings}");
        if (wrongId > 0)
        {
            play.Expect($"meetings of player {wrongId}", play.Number($"SELECT {meetings} FROM players p WHERE id = {wrongId}"), play.Number($"SELECT seen_count FROM players WHERE id = {wrongId}"));
        }

        const string passes = """
            (SELECT COUNT(DISTINCT pe.encounter_id) FROM player_encounters pe JOIN encounters e ON e.id = pe.encounter_id
             WHERE pe.player_id = p.id AND (e.zone_visit = 1 OR (e.interaction = 1 AND NOT EXISTS (
                 SELECT 1 FROM player_encounters passed JOIN encounters visit ON visit.id = passed.encounter_id
                 WHERE passed.player_id = p.id AND visit.zone_visit = 1 AND visit.territory_type_id = e.territory_type_id AND e.created >= visit.created AND (visit.ended = 0 OR e.created <= visit.ended)))))
            """;
        wrongId = play.Number($"SELECT id FROM players p WHERE overworld_seen_count <> {passes}");
        if (wrongId > 0)
        {
            play.Expect($"passes of player {wrongId}", play.Number($"SELECT {passes} FROM players p WHERE id = {wrongId}"), play.Number($"SELECT overworld_seen_count FROM players WHERE id = {wrongId}"));
        }

        ExpectSameGroups(play);
        var listed = ServiceContext.PlayerCacheService.GetAllPlayers(0, int.MaxValue, string.Empty, SearchType.Contains).Select(p => p.Id).ToList();
        play.Expect("people listed twice", 0, listed.Count - listed.Distinct().Count());
        play.Expect("people listed", play.Count("players WHERE content_id NOT IN (SELECT content_id FROM local_players)"), listed.Count);
        play.Expect("meetings with nobody", 0, play.Count("player_encounters WHERE player_id NOT IN (SELECT id FROM players)"));
        play.Expect("meetings in nothing", 0, play.Count("player_encounters WHERE encounter_id NOT IN (SELECT id FROM encounters)"));
        play.Expect("people saved twice in one encounter", 0, play.Count("(SELECT 1 FROM player_encounters pe JOIN encounters e ON e.id = pe.encounter_id WHERE e.zone_visit = 0 GROUP BY pe.player_id, pe.encounter_id HAVING COUNT(*) > 1)"));
        play.Expect("people at a missing event", 0, play.Count("encounter_event_players WHERE event_id NOT IN (SELECT id FROM encounter_events) OR player_id NOT IN (SELECT id FROM players)"));
        play.Expect("tags of nobody", 0, play.Count("player_tags WHERE player_id NOT IN (SELECT id FROM players)"));
        play.Expect("emotes in nothing", 0, play.Count("interactions WHERE encounter_id NOT IN (SELECT id FROM encounters)"));
        play.Expect("players saved twice", 0, play.Count("(SELECT 1 FROM players GROUP BY content_id HAVING COUNT(*) > 1)"));
    }

    private static void ExpectSameGroups(PretendPlay play)
    {
        var runIds = RepositoryContext.EncounterRepository.GetDutyRuns().Select(r => r.id).ToList();
        var whilePlaying = runIds.Select(RunGroups.MeetingId).ToList();
        play.ForgetGroups();
        var fresh = runIds.Select(RunGroups.MeetingId).ToList();
        play.Expect("run groups", string.Join(",", fresh), string.Join(",", whilePlaying));
    }

    private static uint DeepDungeonTerritory(Random dice)
    {
        var index = dice.Next(3);
        return Sheets.TerritoryLookup.Keys.First(t => DeepDungeonSets.Of(t) is { DeepDungeonId: 1 } set && set.Index == index);
    }

    private static string[] People(Random dice, int most) => Enumerable.Range(0, dice.Next(most + 1)).Select(_ => Name(dice.Next(PeopleCount))).Distinct().ToArray();

    private static T Pick<T>(Random dice, T[] choices) => choices[dice.Next(choices.Length)];

    private static string Name(int number) => $"Person {(char)('A' + number)}";
}
