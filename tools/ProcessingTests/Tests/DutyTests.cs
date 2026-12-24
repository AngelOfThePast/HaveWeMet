using HaveWeMet;

namespace ProcessingTests;

public static class DutyTests
{
    private const uint HellOnRails = 1308;
    private const uint CenoteJaJaGural = 1209;
    private const uint SealRock = 431;

    [Rule("A cleared duty is saved as cleared, with everyone in it")]
    public static void Clear(PretendPlay play)
    {
        play.Run(HellOnRails, true, ["Tank One", "Healer One"]);
        play.Expect("cleared runs", 1, play.Count($"encounters WHERE territory_type_id = {HellOnRails} AND cleared = 1 AND ended > created"));
        play.Expect("people in the run", 2, play.Count($"player_encounters pe JOIN encounters e ON e.id = pe.encounter_id WHERE e.territory_type_id = {HellOnRails}"));
        play.ExpectTimesSeen("Tank One", 1);
    }

    [Rule("Wipes are counted, and a run without a clear isn't cleared")]
    public static void Wipes(PretendPlay play)
    {
        play.Run(HellOnRails, false, ["Tank One"], wipes: 3);
        play.Expect("wipes", 3, play.Number($"SELECT wipes FROM encounters WHERE territory_type_id = {HellOnRails}"));
        play.Expect("cleared runs", 0, play.Count("encounters WHERE cleared = 1"));
    }

    [Rule("Someone who leaves and their replacement are both saved, and the first one out is marked")]
    public static void Replacement(PretendPlay play)
    {
        play.Enter(HellOnRails);
        play.See("Tank One", "Quitter One");
        play.Wait(5);
        play.See("Tank One");
        play.Wait(2);
        play.See("Tank One", "Newcomer One");
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.ExpectOnPlayerList("Quitter One", true);
        play.ExpectOnPlayerList("Newcomer One", true);
        play.Expect("first to leave", 1, play.Count($"player_encounters pe JOIN players p ON p.id = pe.player_id WHERE p.name = 'Quitter One' AND ',' || pe.marker_ids || ',' LIKE '%,{(int)EncounterMarker.FirstToLeave},%'"));
        play.Expect("others marked first to leave", 1, play.Count($"player_encounters WHERE ',' || marker_ids || ',' LIKE '%,{(int)EncounterMarker.FirstToLeave},%'"));
    }

    [Rule("Leaving a duty and rejoining as another class is one meeting with both classes")]
    public static void RejoinAsAnotherClass(PretendPlay play)
    {
        play.Enter(HellOnRails);
        play.See("Swapper One", "Tank One");
        play.Wait(5);
        play.See("Tank One");
        play.Wait(2);
        play.Update([play.Person("Swapper One", PretendPlay.BlackMage), play.Person("Tank One")]);
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.ExpectTimesSeen("Swapper One", 1);
        ExpectBothClasses(play, HellOnRails);
    }

    [Rule("Swapping class inside a map or Frontline saves both classes")]
    public static void SwapInside(PretendPlay play)
    {
        foreach (var territoryId in new[] { CenoteJaJaGural, SealRock })
        {
            play.Enter(territoryId);
            play.Update([play.Person("Swapper One")]);
            play.Update([play.Person("Swapper One", PretendPlay.BlackMage)]);
            play.Enter(PretendPlay.LimsaLowerDecks);
            ExpectBothClasses(play, territoryId);
        }
    }

    [Rule("Each death counts once, however long they stay down")]
    public static void Deaths(PretendPlay play)
    {
        play.Enter(HellOnRails);
        play.See("Floor Tank");
        foreach (var isDead in new[] { true, true, true, false, true, false })
        {
            play.Update([play.Person("Floor Tank", is_dead: isDead)], are_you_dead: isDead);
        }

        play.Enter(PretendPlay.LimsaLowerDecks);
        play.Expect("their deaths", 2, play.Number("SELECT deaths FROM player_encounters"));
        play.Expect("your deaths", 2, play.Number($"SELECT your_deaths FROM encounters WHERE territory_type_id = {HellOnRails}"));
    }

    [Rule("Stepping out of sight and back is still one meeting")]
    public static void BackAgain(PretendPlay play)
    {
        play.Enter(HellOnRails);
        play.See("Tank One");
        play.See();
        play.See("Tank One");
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.ExpectTimesSeen("Tank One", 1);
    }

    [Rule("The Party Finder listing and its leader are saved with the run")]
    public static void PartyFinder(PretendPlay play)
    {
        play.Run(HellOnRails, true, ["Farm Leader", "Farm Regular"], leader: "Farm Leader");
        play.Expect("runs with a listing", 1, play.Count("encounters WHERE party_finder_listing_id IS NOT NULL"));
        play.Expect("marked leaders", 1, play.Count($"player_encounters pe JOIN players p ON p.id = pe.player_id WHERE p.name = 'Farm Leader' AND ',' || pe.marker_ids || ',' LIKE '%,{(int)EncounterMarker.PartyFinderLeader},%'"));
    }

    private static void ExpectBothClasses(PretendPlay play, uint territory_id)
    {
        play.Expect("people with both classes", 1, play.Count($"player_encounters pe JOIN encounters e ON e.id = pe.encounter_id WHERE e.territory_type_id = {territory_id} AND ',' || pe.job_ids || ',' LIKE '%,{PretendPlay.WhiteMage},%' AND ',' || pe.job_ids || ',' LIKE '%,{PretendPlay.BlackMage},%'"));
    }

    [Rule("Several pulls in one lockout are one run, which keeps the longest pull")]
    public static void Lockout(PretendPlay play)
    {
        play.Enter(HellOnRails);
        play.See("Prog Tank");
        var runId = ServiceContext.EncounterService.CurrentEncounter!.Id;
        foreach (var (pull, minutes) in new[] { (1, 3), (2, 7), (3, 5) })
        {
            RepositoryContext.EncounterRepository.KeepLongestPull(runId, new LongestPull(pull, minutes * 60000L, 1, 500));
            play.Wait(minutes);
            play.Wipe();
            play.See("Prog Tank");
        }

        play.Clear();
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.Expect("runs", 1, play.Count($"encounters WHERE territory_type_id = {HellOnRails}"));
        play.Expect("wipes", 3, play.Number($"SELECT wipes FROM encounters WHERE id = {runId}"));
        play.Expect("cleared", 1, play.Number($"SELECT cleared FROM encounters WHERE id = {runId}"));
        play.Expect("longest pull", 2, play.Number($"SELECT longest_pull_number FROM encounters WHERE id = {runId}"));
        play.ExpectTimesSeen("Prog Tank", 1);
    }

    [Rule("Someone gone before the clear left early, and nobody left early after it")]
    public static void LeftEarly(PretendPlay play)
    {
        play.Enter(HellOnRails);
        play.See("Quitter One", "Tank One", "Healer One");
        play.See("Tank One", "Healer One");
        play.Clear();
        play.See("Healer One");
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.ExpectMedal("Quitter One", EncounterMarker.LeftEarly);
        play.ExpectMedal("Tank One", EncounterMarker.LeftEarly, false);
        play.ExpectMedal("Tank One", EncounterMarker.FirstToLeave, false);
    }

    [Rule("Nobody is first to leave a treasure dungeon, since everyone is thrown out together")]
    public static void ThrownOut(PretendPlay play)
    {
        play.Enter(CenoteJaJaGural);
        play.See("Map One", "Map Two");
        play.See("Map Two");
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.ExpectMedal("Map One", EncounterMarker.FirstToLeave, false);
    }

    [Rule("Coming back after a disconnect is the same run for an hour, and a new one after that")]
    public static void Disconnect(PretendPlay play)
    {
        play.Enter(HellOnRails);
        play.See("Tank One");
        play.LogOut();
        play.Wait(50);
        play.Enter(HellOnRails);
        play.See("Tank One");
        play.Expect("runs after 50 minutes", 1, play.Count("encounters"));
        play.ExpectTimesSeen("Tank One", 1);
        play.LogOut();
        play.Wait(61);
        play.Enter(HellOnRails);
        play.See("Tank One");
        play.Expect("runs after 61 more", 2, play.Count("encounters"));
    }

    [Rule("Queueing a roulette saves which one, and who queued with you")]
    public static void Roulette(PretendPlay play)
    {
        play.QueueRoulette(5, "Duo Partner");
        play.Run(HellOnRails, true, ["Duo Partner", "Random Healer"]);
        play.Expect("roulette", 5, play.Number($"SELECT roulette_id FROM encounters WHERE territory_type_id = {HellOnRails}"));
        play.ExpectMedal("Duo Partner", EncounterMarker.QueuedTogether);
        play.ExpectMedal("Random Healer", EncounterMarker.QueuedTogether, false);
    }

    [Rule("A duty type that is turned off saves nobody, unless the duty itself is turned on")]
    public static void TurnedOff(PretendPlay play)
    {
        play.Settings.DutyTypeSettings[DutyCategory.ExtremeTrial] = new DutySettingsLayer { AddPlayers = false, AddEncounters = false };
        play.Run(HellOnRails, true, ["Tank One"]);
        play.ExpectOnPlayerList("Tank One", false);
        play.Settings.DutySettings[HellOnRails] = new DutySettingsLayer { AddPlayers = true, AddEncounters = true };
        play.Run(HellOnRails, true, ["Tank One"]);
        play.ExpectOnPlayerList("Tank One", true);
        play.ExpectTimesSeen("Tank One", 1);
    }

    [Rule("Every type of duty is saved, and only those with clears are cleared")]
    public static void EveryType(PretendPlay play)
    {
        var duties = Sheets.TerritoryLookup.Keys.Where(t => LocationTypeExtensions.IsDutyTerritory(t) && !DeepDungeonSets.IsSet(t) && !DutyCategories.IsFieldOp(t))
                                                .GroupBy(DutyCategories.Of)
                                                .Select(g => g.Min())
                                                .ToList();
        foreach (var territoryId in duties)
        {
            play.Run(territoryId, true, ["Every Duty"]);
            var hasClears = DutyCategories.HasClears(territoryId) ? 1 : 0;
            play.Expect($"{DutyCategories.Of(territoryId)} ({territoryId}) cleared", hasClears, play.Number($"SELECT cleared FROM encounters WHERE territory_type_id = {territoryId}"));
        }

        play.ExpectTimesSeen("Every Duty", duties.Count);
    }
}
