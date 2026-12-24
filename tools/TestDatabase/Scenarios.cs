namespace TestDatabase;

public sealed class Scenarios
{
    #region Fields

    private const int HellOnRails = 1308;
    private const int Everkeep = 1201;
    private const int Recollection = 1271;
    private const int Unmaking = 1362;
    private const int PortaDecumana = 1048;
    private const int WindwardWilds = 1306;
    private const int WorqorLarDor = 1196;
    private const int AbyssalFracture = 1169;
    private const int StormsCrown = 1072;
    private const int ShinryuUnreal = 1372;
    private const int CenoteJaJaGural = 1209;
    private const int VaultOneiron = 1279;
    private const int ShiftingOubliettes = 924;
    private const int LimsaLowerDecks = 129;
    private const int CrowdSize = 450;

    #endregion

    #region Properties

    private TestData Database { get; }

    public List<string> Checklist { get; } = ["# What the test database should show", string.Empty];
    public int Count { get; private set; }

    #endregion

    #region Constructors

    public Scenarios(TestData database)
    {
        this.Database = database;
    }

    #endregion

    #region Add

    public void AddAll()
    {
        using var transaction = this.Database.Begin();
        this.AddRunGroups();
        this.AddTreasureMaps();
        this.AddOverworld();
        this.AddPlayers();
        transaction.Commit();
    }

    private void AddRunGroups()
    {
        this.Heading("Run groups (encounter list, All Encounters)");
        this.Expect("Hell on Rails: one Farm Party row with 3 runs. Farm Leader, Regular, Leaver and Joiner are each seen 1 time, and Farm Leader has 3 completions.");
        this.Database.AddRun(new Run(HellOnRails, true, "Farm Leader") { Players = ["Farm Regular", "Farm Leaver"] });
        this.Database.AddRun(new Run(HellOnRails, true, "Farm Leader") { Players = ["Farm Regular", "Farm Joiner"] });
        this.Database.AddRun(new Run(HellOnRails, true, "Farm Leader") { Players = ["Farm Regular", "Farm Joiner"] });

        this.Expect("Everkeep: 3 separate rows, because the middle run was not cleared. Wipe Leader is seen 3 times.");
        this.Database.AddRun(new Run(Everkeep, true, "Wipe Leader"));
        this.Database.AddRun(new Run(Everkeep, false, "Wipe Leader", Wipes: 4));
        this.Database.AddRun(new Run(Everkeep, true, "Wipe Leader"));

        this.Expect("Recollection: 2 separate rows, because the leader changed. Same Member is seen 2 times.");
        this.Database.AddRun(new Run(Recollection, true, "First Leader") { Players = ["Same Member"] });
        this.Database.AddRun(new Run(Recollection, true, "Second Leader") { Players = ["Same Member"] });

        this.Expect("The Unmaking: 2 separate rows with the Porta Decumana between them. Break Leader is seen 2 times.");
        this.Database.AddRun(new Run(Unmaking, true, "Break Leader"));
        this.Database.AddRun(new Run(PortaDecumana, true) { Players = ["Dungeon Stranger"] });
        this.Database.AddRun(new Run(Unmaking, true, "Break Leader"));

        this.Expect("The Windward Wilds: 2 separate rows, because each run took over an hour. Slow Leader is seen 2 times.");
        this.Database.AddRun(new Run(WindwardWilds, true, "Slow Leader", 65));
        this.Database.AddRun(new Run(WindwardWilds, true, "Slow Leader", 65));

        this.Expect("Worqor Lar Dor: one Focused row with 3 runs, 1 completed. Pulls are 2, 2 and 1. Focus Tank is seen 1 time.");
        this.Database.AddRun(new Run(WorqorLarDor, false, Wipes: 2) { Players = ["Focus Tank", "Focus Healer"] });
        this.Database.AddRun(new Run(WorqorLarDor, false, Wipes: 2) { Players = ["Focus Tank", "Focus Healer"] });
        this.Database.AddRun(new Run(WorqorLarDor, true) { Players = ["Focus Tank", "Focus Healer"] });

        this.Expect("The Abyssal Fracture: 2 separate rows, because the party changed. Swap Stayer is seen 2 times.");
        this.Database.AddRun(new Run(AbyssalFracture, true) { Players = ["Swap Stayer", "Swap Old"] });
        this.Database.AddRun(new Run(AbyssalFracture, true) { Players = ["Swap Stayer", "Swap New"] });

        this.Expect("Storm's Crown: one Focused row with 2 runs, only under the Solo filter.");
        this.Database.AddRun(new Run(StormsCrown, true));
        this.Database.AddRun(new Run(StormsCrown, true));

        this.Expect("Shinryu's Domain (Unreal): one Tell/Retell row. Retell Friend is seen 1 time.");
        this.Database.AddRun(new Run(ShinryuUnreal, true) { Players = ["Retell Friend"] });
        this.Database.AddRun(new Run(ShinryuUnreal, true) { Players = ["Retell Friend"] });
    }

    private void AddTreasureMaps()
    {
        this.Heading("Treasure maps (encounter list, All Encounters)");
        this.Expect("One Farm Party - Treasure Dungeons row with 3 runs and no clears. Its Encounters tab shows each dungeon. A run opened from there has no listing and no Party Finder tab. Map Leader is seen 1 time.");
        this.Database.AddRun(new Run(CenoteJaJaGural, false, "Map Leader") { Players = ["Map Friend"] });
        this.Database.AddRun(new Run(VaultOneiron, false, "Map Leader") { Players = ["Map Friend"] });
        this.Database.AddSummons(this.Database.AddRun(new Run(ShiftingOubliettes, false, "Map Leader") { Players = ["Map Friend"] }), 2, 3, 1);

        this.Expect("The Shifting Oubliettes on its own: 5 invocations on the right, and the listing in a Party Finder tab.");
        this.Database.AddSummons(this.Database.AddRun(new Run(ShiftingOubliettes, false, "Single Leader")), 2, 3, 4, 3, 5);

        this.Expect("Cenote Ja Ja Gural on its own: nothing on the right, and the listing in a Party Finder tab.");
        this.Database.AddRun(new Run(CenoteJaJaGural, false, "Plain Leader"));
    }

    private void AddOverworld()
    {
        var session = this.Database.Now;
        this.Heading("Overworld list");
        this.Expect("One FATE entry with 2 zones: 3 attempts, 2 beaten and 1 failed. Fate Friend is seen 1 time.");
        var fateFarm = this.Database.AddOverworld("fate_farm", 959, 40, session: session);
        this.Database.AddCompanion(fateFarm, "Fate Friend");
        this.Database.AddFate(fateFarm, 1809, 959, 573.1, 305.1, 0, true, "Fate Friend");
        this.Database.AddFate(fateFarm, 1814, 959, -561.3, -399.3, 10, false, "Fate Friend");
        this.Database.AddFate(fateFarm, 1789, 958, 147.3, 296.2, 25, true, "Fate Friend");
        this.Database.FinishOverworld(fateFarm);

        this.Expect("One DT Train entry with 6 marks in 3 zones, each on its map.");
        var huntTrain = this.Database.AddOverworld("hunt_train", 1189, 30, "DT Train", session);
        this.Database.AddCompanion(huntTrain, "Train Conductor");
        this.Database.AddHuntMark(huntTrain, 254, 1189, 260.3, -602.3, 0);
        this.Database.AddHuntMark(huntTrain, 255, 1189, 108.9, -363.0, 4);
        this.Database.AddHuntMark(huntTrain, 265, 1190, 69.7, -131.0, 9);
        this.Database.AddHuntMark(huntTrain, 264, 1190, 9.1, 601.2, 13);
        this.Database.AddHuntMark(huntTrain, 244, 1188, -294.5, 123.8, 18);
        this.Database.AddHuntMark(huntTrain, 245, 1188, -789.3, 363.7, 23);
        this.Database.FinishOverworld(huntTrain);

        this.Expect("One session holding the FATEs, the DT Train and one Porta Decumana run.");
        this.Database.AddRun(new Run(PortaDecumana, true, Session: session) { Players = ["Session Friend"] });
    }

    private void AddPlayers()
    {
        this.Heading("Player list");
        this.Expect($"{CrowdSize} players named Crowd once the hide filter is off, passed in Limsa. The list has page buttons, and a Crowd player's times seen is N/A, with 1 in the overworld.");
        var visit = this.Database.AddOverworld("zone_visit", LimsaLowerDecks, 30, session: this.Database.Now);
        for (var number = 1; number <= CrowdSize; number++)
        {
            this.Database.AddPasserby(visit, $"Crowd {number:000}");
        }

        this.Database.FinishOverworld(visit);

        this.Expect("Marked Players, Groups: Test Friends first with Farm Leader and Both Groups, then Test Rivals with Wipe Leader. Both Groups shows under Test Friends.");
        this.Database.AddRun(new Run(PortaDecumana, true) { Players = ["Both Groups"] });
        this.Database.AddGroup("Test Friends", 1, "Farm Leader", "Both Groups");
        this.Database.AddGroup("Test Rivals", 2, "Wipe Leader", "Both Groups");

        this.Expect("Wwwwwwwwwwwww Mmmmmm has the longest name the game allows. It never overlaps anything, and its notes wrap.");
        this.Database.SetEncounterNotes(this.Database.AddRun(new Run(PortaDecumana, true) { Players = ["Wwwwwwwwwwwww Mmmmmm"] }), "These are run notes, made up for testing.");
        this.Database.SetPlayerNotes("Wwwwwwwwwwwww Mmmmmm", string.Join(' ', Enumerable.Repeat("These are long player notes, made up for testing.", 12)));

        this.Heading("Things to click");
        this.Expect("Each of the five lists: open, close, right-click, search and scroll.");
        this.Expect("Delete Dungeon Stranger from the player list: the prompt appears, and the player is gone afterwards.");
        this.Expect("The hide filter button: off shows everyone, on hides them again right away.");
        this.Expect("Open a player, then one of their runs, then use Back to return to the player.");
        this.Expect("Every settings page opens, and a changed setting is still changed after closing and opening HWM.");
    }

    #endregion

    #region Checklist

    private void Heading(string text)
    {
        this.Checklist.Add($"## {text}");
        this.Checklist.Add(string.Empty);
    }

    private void Expect(string text)
    {
        this.Count++;
        this.Checklist.Add($"- [ ] {this.Count}. {text}");
    }

    #endregion
}
