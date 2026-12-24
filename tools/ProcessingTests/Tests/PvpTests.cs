using HaveWeMet;

namespace ProcessingTests;

public static class PvpTests
{
    private const uint CloudNine = 1034;
    private const uint SealRock = 431;
    private const uint HiddenGorge = 791;

    [Rule("Results are saved with each player's own numbers, and someone missing from them left early")]
    public static void Results(PretendPlay play)
    {
        Play(play, CloudNine, new PvpMatch(PvpMode.CrystallineConflict, 1, new() { [1] = 100, [2] = 60 },
        [
            Result("Star Killer", 1, kills: 7, deaths: 1, assists: 4),
            Result("Rival Killer", 2, kills: 3, deaths: 5, assists: 2),
        ]), "Star Killer", "Rival Killer", "Rage Quitter");
        play.Expect("kills", 7, play.Number("SELECT misc_int_2 FROM player_encounters pe JOIN players p ON p.id = pe.player_id WHERE p.name = 'Star Killer'"));
        play.Expect("deaths", 5, play.Number("SELECT deaths FROM player_encounters pe JOIN players p ON p.id = pe.player_id WHERE p.name = 'Rival Killer'"));
        play.ExpectMedal("Rage Quitter", EncounterMarker.LeftEarly);
        play.ExpectMedal("Star Killer", EncounterMarker.LeftEarly, false);
    }

    [Rule("Best in the match and best on the team get different medals")]
    public static void Medals(PretendPlay play)
    {
        Play(play, CloudNine, new PvpMatch(PvpMode.CrystallineConflict, 1, new() { [1] = 100, [2] = 60 },
        [
            Result("Match Best", 1, kills: 7, deaths: 1, healed: 900),
            Result("Team Best", 2, kills: 3, deaths: 1, healed: 500),
            Result("Nobody Special", 2, kills: 1, deaths: 1, healed: 100),
        ]), "Match Best", "Team Best", "Nobody Special");
        play.ExpectMedal("Match Best", EncounterMarker.TopKiller);
        play.ExpectMedal("Match Best", EncounterMarker.MatchMvp);
        play.ExpectMedal("Match Best", EncounterMarker.TopBattleMedic);
        play.ExpectMedal("Team Best", EncounterMarker.Killer);
        play.ExpectMedal("Team Best", EncounterMarker.Mvp);
        play.ExpectMedal("Team Best", EncounterMarker.TopKiller, false);
        play.ExpectMedal("Nobody Special", EncounterMarker.Killer, false);
    }

    [Rule("The best with no deaths get the medals above those")]
    public static void Deathless(PretendPlay play)
    {
        Play(play, CloudNine, new PvpMatch(PvpMode.CrystallineConflict, 1, new() { [1] = 100, [2] = 60 },
        [
            Result("Pvp God", 1, kills: 9, assists: 5),
            Result("Angel Healer", 1, kills: 1, healed: 900),
            Result("Immortal Tank", 2, kills: 1, taken: 5000),
            Result("Rival One", 2, kills: 2, deaths: 3),
        ]), "Pvp God", "Angel Healer", "Immortal Tank", "Rival One");
        play.ExpectMedal("Pvp God", EncounterMarker.PvpGod);
        play.ExpectMedal("Pvp God", EncounterMarker.MatchMvp, false);
        play.ExpectMedal("Angel Healer", EncounterMarker.GuardianAngel);
        play.ExpectMedal("Immortal Tank", EncounterMarker.Immortal);
        play.ExpectMedal("Immortal Tank", EncounterMarker.Invincible, false);
    }

    [Rule("Frontline has a first, second and third, and the others a winner or a draw")]
    public static void Placings(PretendPlay play)
    {
        ExpectPlacings(play, SealRock, new PvpMatch(PvpMode.Frontline, 2, new() { [1] = 900, [2] = 1600, [3] = 400 }, []), PvpPlacing.Second, PvpPlacing.First, PvpPlacing.Third);
        ExpectPlacings(play, CloudNine, new PvpMatch(PvpMode.CrystallineConflict, 0, new() { [1] = 50, [2] = 50 }, []), PvpPlacing.Draw, PvpPlacing.Draw);
        ExpectPlacings(play, HiddenGorge, new PvpMatch(PvpMode.RivalWings, 1, [], []), PvpPlacing.First, PvpPlacing.Second);
        ExpectPlacings(play, HiddenGorge, new PvpMatch(PvpMode.RivalWings, PvpStats.NoWinner, [], []), PvpPlacing.Draw, PvpPlacing.Draw);
    }

    [Rule("Your own result gives you your score and your team")]
    public static void You(PretendPlay play)
    {
        using var character = FakeGame.LoadCharacter("Your Character", PretendPlay.HomeWorld);
        Play(play, CloudNine, new PvpMatch(PvpMode.CrystallineConflict, 2, new() { [1] = 80, [2] = 100 },
        [
            Result("Your Character", 2, kills: 4, deaths: 2, assists: 6),
            Result("Rival One", 1, kills: 1, deaths: 1),
        ]), "Rival One");
        var match = Latest(play, CloudNine);
        play.Expect("your score", new PvpScore(4, 2, 6), PvpStats.YourScore(match));
        play.Expect("your placing", PvpPlacing.First, PvpStats.YourMatchResult(match)?.Placing);
    }

    private static void ExpectPlacings(PretendPlay play, uint territory_id, PvpMatch finished_match, params PvpPlacing[] expected)
    {
        Play(play, territory_id, finished_match);
        var match = Latest(play, territory_id);
        for (var team = 1; team <= expected.Length; team++)
        {
            play.Expect($"{finished_match.Mode} team {team}", expected[team - 1], PvpStats.Placing(match, team));
        }
    }

    private static Encounter Latest(PretendPlay play, uint territory_id)
    {
        return EncounterService.GetEncounter((int)play.Number($"SELECT MAX(id) FROM encounters WHERE territory_type_id = {territory_id}"))!;
    }

    private static void Play(PretendPlay play, uint territory_id, PvpMatch finished_match, params string[] names)
    {
        play.Enter(territory_id);
        play.See(names);
        play.Wait(5);
        play.See(names);
        PvpStats.Record(ServiceContext.EncounterService.CurrentEncounter!, finished_match);
        play.Clear();
        play.Enter(PretendPlay.LimsaLowerDecks);
    }

    private static PvpPlayerResult Result(string name, int team, int kills = 0, int deaths = 0, int assists = 0, int taken = 0, int healed = 0)
    {
        return new PvpPlayerResult(name, PretendPlay.HomeWorld, PretendPlay.WhiteMage, team, kills, deaths, assists, 1000, taken, healed, 0, null);
    }
}
