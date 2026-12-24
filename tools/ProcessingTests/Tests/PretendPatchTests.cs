using System.Numerics;
using System.Reflection;
using FFXIVClientStructs.FFXIV.Client.Game.Fate;
using HaveWeMet;

namespace ProcessingTests;

// Plays through the made-up expansion in PretendPatch, to see what HWM does with content nobody has added anything for: dotnet run -- patch
public static class PretendPatchTests
{
    private const uint HellOnRails = 1308;
    private const string SavedHunt = "[HuntTrain] Saved";
    private const string SavedFate = "[Fate] Saved FATE";
    private static readonly Vector3 FightCenter = new(100, 0, 100);

    [Rule("Every new duty of a kind HWM knows gets its duty type, tag, icon, clear and meeting")]
    public static void Duties(PretendPlay play)
    {
        (uint TerritoryId, DutyCategory Type)[] duties =
        [
            (PretendPatch.Dungeon, DutyCategory.Dungeon), (PretendPatch.Guildhest, DutyCategory.Guildhest), (PretendPatch.Trial, DutyCategory.Trial), (PretendPatch.Extreme, DutyCategory.ExtremeTrial),
            (PretendPatch.Unreal, DutyCategory.UnrealTrial), (PretendPatch.Raid, DutyCategory.NormalRaid), (PretendPatch.Fierce, DutyCategory.FierceRaid), (PretendPatch.Savage, DutyCategory.SavageRaid), (PretendPatch.Alliance, DutyCategory.AllianceRaid),
            (PretendPatch.Chaotic, DutyCategory.ChaoticAllianceRaid), (PretendPatch.Ultimate, DutyCategory.UltimateRaid), (PretendPatch.Variant, DutyCategory.VariantCriterion), (PretendPatch.Criterion, DutyCategory.VariantCriterion),
            (PretendPatch.TreasureDungeon, DutyCategory.TreasureDungeon), (PretendPatch.Gate, DutyCategory.GoldSaucer), (PretendPatch.OceanFishing, DutyCategory.OceanFishing), (PretendPatch.SoloDuty, DutyCategory.Other),
        ];
        foreach (var (territoryId, type) in duties)
        {
            var name = Sheets.TerritoryLookup[territoryId].ContentName;
            var friend = $"Friend Of{territoryId}";
            play.Run(territoryId, true, [friend]);
            var tag = DefaultTagCatalog.Duty(territoryId);
            play.Expect($"{name} duty type", type, DutyCategories.Of(territoryId));
            play.Expect($"{name} runs", 1, play.Count($"encounters WHERE territory_type_id = {territoryId}"));
            play.Expect($"{name} clears", DutyCategories.HasClears(type) ? 1 : 0, play.Count($"encounters WHERE territory_type_id = {territoryId} AND cleared = 1"));
            play.Expect($"{name} has its name in the tag", true, tag?.Name.EndsWith(DefaultTagCatalog.CapitalizeFirst(name)));
            play.Expect($"{name} has an icon", true, tag?.IconId > 0);
            play.ExpectTimesSeen(friend, 1);
        }
    }

    [Rule("Fierce raids are listed between Normal and Savage, and never count as either")]
    public static void FierceRaids(PretendPlay play)
    {
        play.Expect("raids in lists", "NormalRaid, FierceRaid, SavageRaid", string.Join(", ", DutyCategories.All.SkipWhile(c => c != DutyCategory.NormalRaid).Take(3)));
        play.Expect("Fierce raids with a setting", true, DutySettings.DutiesOf(DutyCategory.FierceRaid).Any(d => d.TerritoryId == PretendPatch.Fierce));
        play.Expect("Fierce raids under Savage", false, DutySettings.DutiesOf(DutyCategory.SavageRaid).Any(d => d.TerritoryId == PretendPatch.Fierce));
    }

    [Rule("A new kind of duty is saved under Other with its clears, and has the game's name and icon")]
    public static void NewDutyType(PretendPlay play)
    {
        play.Run(PretendPatch.DutyOfNewType, true, ["Pretend Friend"]);
        play.Expect("duty type", DutyCategory.Other, DutyCategories.Of(PretendPatch.DutyOfNewType));
        play.Expect("clears", 1, play.Count($"encounters WHERE territory_type_id = {PretendPatch.DutyOfNewType} AND cleared = 1"));
        play.Expect("name of the type", "Pretend Expeditions", DefaultTagCatalog.DutyType(PretendPatch.DutyOfNewType).Name);
        play.Expect("has an icon", true, DefaultTagCatalog.Duty(PretendPatch.DutyOfNewType)!.IconId > 0);
        play.ExpectTimesSeen("Pretend Friend", 1);
    }

    [Rule("Farming a new trial from Party Finder is one meeting, and so is a night of new maps")]
    public static void Groups(PretendPlay play)
    {
        for (var run = 0; run < 3; run++)
        {
            play.Run(PretendPatch.Extreme, true, ["Farm Leader", "Farm Friend"], "Farm Leader");
        }

        play.ExpectTimesSeen("Farm Friend", 1);
        play.Run(PretendPatch.TreasureDungeon, false, ["Map Leader", "Map Friend"], "Map Leader");
        play.Run(PretendPatch.TreasureDungeon, false, ["Map Leader", "Map Friend"], "Map Leader");
        play.ExpectTimesSeen("Map Friend", 1);
    }

    [Rule("A new roulette is saved")]
    public static void Roulette(PretendPlay play)
    {
        play.QueueRoulette(PretendPatch.Roulette, "Duo Partner");
        play.Run(PretendPatch.Dungeon, true, ["Duo Partner"]);
        play.Expect("roulette", PretendPatch.Roulette, play.Number($"SELECT roulette_id FROM encounters WHERE territory_type_id = {PretendPatch.Dungeon}"));
    }

    [Rule("New jobs have their role, short name and icon, and count as a class seen")]
    public static void Jobs(PretendPlay play)
    {
        play.Expect("tank role", JobRole.Tank, JobRoleLookup.RoleOf(PretendPatch.WardenOfIce));
        play.Expect("ranged role", JobRole.PhysicalRanged, JobRoleLookup.RoleOf(PretendPatch.IceArcher));
        play.Expect("short name", "WOI", JobRoleLookup.CodeOf(PretendPatch.WardenOfIce));
        play.Expect("tag", "ICA", DefaultTagCatalog.Job(PretendPatch.IceArcher)?.Name);
        play.Enter(PretendPatch.Dungeon);
        play.Update([play.Person("New Tank", PretendPatch.WardenOfIce)]);
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.Expect("class seen", true, play.Known("New Tank").EncounterTallies.Jobs.ContainsKey(PretendPatch.WardenOfIce));
    }

    [Rule("A new race has its name, and a new clan and gender are saved")]
    public static void Looks(PretendPlay play)
    {
        const byte NewGender = 2;
        var person = play.Person("New Face");
        person.Customize![(int)CustomizeIndex.Race] = (byte)PretendPatch.Race;
        person.Customize[(int)CustomizeIndex.Tribe] = (byte)PretendPatch.Clan;
        person.Customize[(int)CustomizeIndex.Gender] = NewGender;
        play.Enter(PretendPatch.Dungeon);
        play.Update([person]);
        play.Enter(PretendPlay.LimsaLowerDecks);
        var saved = CharacterAppearance.Read(play.Known("New Face").Customize!);
        play.Expect("race name", "Pretender", play.Known("New Face").RaceName());
        play.Expect("clan", PretendPatch.Clan, saved.Tribe);
        play.Expect("gender", NewGender, saved.Gender);
    }

    [Rule("In a new town, field and kind of area, passing someone you know is saved with the place's name and an emblem")]
    public static void Zones(PretendPlay play)
    {
        play.Settings.TrackPassersby = true;
        play.Run(HellOnRails, true, ["Old Friend"]);
        foreach (var territoryId in new[] { PretendPatch.Town, PretendPatch.Field, PretendPatch.NewKindOfArea })
        {
            var name = Sheets.TerritoryLookup[territoryId].TerritoryName;
            play.Enter(territoryId);
            play.See("Old Friend", "Total Stranger");
            play.Enter(PretendPlay.LimsaLowerDecks);
            var tag = DefaultTagCatalog.Area(territoryId);
            play.Expect($"visits to {name}", 1, play.Count($"encounters WHERE zone_visit = 1 AND territory_type_id = {territoryId}"));
            play.Expect($"{name} tag", name, tag?.Name);
            play.Expect($"{name} emblem", TagIconType.Region, tag?.IconType);
        }

        play.ExpectOnPlayerList("Total Stranger", false);
        play.Expect("times passed", 3, play.Known("Old Friend").OverworldSeenCount);
    }

    [Rule("A new emote is saved as an interaction")]
    public static void Emotes(PretendPlay play)
    {
        play.Enter(PretendPatch.Town);
        var person = play.Person("Waving Stranger");
        play.Update([person], emotes: new EmoteFrame([new SeenEmote(person, (ushort)PretendPatch.Emote, false, false, play.Now, Vector2.Zero, 1)], [], []));
        play.Expect("emotes", 1, play.Count($"interactions WHERE emote_id = {PretendPatch.Emote}"));
    }

    [Rule("A new FATE in a new zone is saved with its name")]
    public static void Fates(PretendPlay play)
    {
        play.Run(HellOnRails, true, ["Fate Friend"]);
        play.Enter(PretendPatch.Field);
        var people = new List<PlayerData> { play.Person("Fate Friend", position: FightCenter) };
        foreach (var (state, progress) in new[] { (FateState.Running, (byte)10), (FateState.Running, (byte)100), (FateState.Ended, (byte)100) })
        {
            NearbyFate? nearby = state == FateState.Running ? new NearbyFate(PretendPatch.Fate, FightCenter, 40, true) : null;
            play.Update(people, new FateFrame(PretendPatch.Field, PretendPlay.HomeWorld, PretendPlay.BlackMage, nearby, new Dictionary<uint, FateStatus> { [PretendPatch.Fate] = new(state, progress) }));
        }

        play.WaitForSaves(SavedFate, 1);
        play.Expect("FATEs", 1, play.Count($"fate_marks WHERE beaten = 1 AND fate_id = {PretendPatch.Fate}"));
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.See();
        play.ExpectTimesSeen("Fate Friend", 2);
    }

    [Rule("New hunt marks have their rank and name, and a train of them is named after the expansion")]
    public static void Hunts(PretendPlay play)
    {
        play.Run(HellOnRails, true, ["Train Friend"]);
        play.Enter(PretendPatch.Field);
        foreach (var (baseId, index) in PretendPatch.ARankBaseIds.Select((b, i) => (b, i)))
        {
            var mark = HuntMarks.Of(baseId);
            play.Expect("rank", HuntRank.A, mark?.Rank);
            Kill(play, (ulong)index + 1, mark!.Value);
        }

        play.Wait(9);
        play.See();
        play.WaitForSaves(SavedHunt, 1);
        play.Expect("train name", $"{PretendPatch.ExpansionName} Train", HuntNames.TrainOf([PretendPatch.Field]));
        play.ExpectTimesSeen("Train Friend", 2);
        var sRank = HuntMarks.Of(PretendPatch.SRankBaseId);
        play.Expect("S rank", HuntRank.S, sRank?.Rank);
        play.Expect("S rank name", "The Pretender", HuntMarks.Name(sRank!.Value.MarkId));
        play.Enter(PretendPatch.Field);
        Kill(play, 50, sRank.Value);
        play.Wait(0.5);
        play.See();
        play.WaitForSaves(SavedHunt, 2);
        play.ExpectTimesSeen("Train Friend", 3);
    }

    private static void Kill(PretendPlay play, ulong object_id, HuntMarkInfo mark)
    {
        foreach (var hp in new uint[] { 100, 50, 0 })
        {
            play.Update([play.Person("Train Friend")], marks: [new VisibleMark(object_id, mark, hp, 100, Vector3.Zero)]);
        }

        play.See("Train Friend");
    }

    [Rule("A new deep dungeon is one run across its floor sets, cleared by its last floors")]
    public static void DeepDungeon(PretendPlay play)
    {
        play.Party.Add("Floor Friend");
        foreach (var territoryId in Enumerable.Range((int)PretendPatch.DeepDungeonFirstFloors, 10).Select(i => (uint)i))
        {
            play.Enter(territoryId);
            play.See("Floor Friend");
            play.Wait(20);
            play.Floor = DeepDungeonSets.Of(territoryId)!.Value.LastFloor;
            play.See("Floor Friend");
            play.Clear();
            play.Enter(PretendPlay.LimsaLowerDecks);
            play.See();
        }

        play.Expect("name", "The Pretend Depths", DeepDungeonSets.RunName(PretendPatch.DeepDungeonFirstFloors));
        play.Expect("floors", "Caverns 91-100", DeepDungeonSets.Of(PretendPatch.DeepDungeonLastFloors)!.Value.FloorRange);
        play.Expect("cleared floor sets", 10, play.Count("encounter_events WHERE cleared = 1"));
        play.Expect("runs", 1, play.Count("encounters WHERE misc_int_2 IS NOT NULL"));
        play.Expect("cleared runs", 1, play.Count("encounters WHERE cleared = 1"));
        play.ExpectTimesSeen("Floor Friend", 1);
    }

    [Rule("A deep dungeon of 1000 floors, in sets of 100, is still one run, and its save menu can be read")]
    public static void EndlessDungeon(PretendPlay play)
    {
        play.Party.Add("Floor Friend");
        var territoryIds = Enumerable.Range((int)PretendPatch.EndlessDungeonFirstFloors, 10).Select(i => (uint)i).ToList();
        foreach (var territoryId in territoryIds)
        {
            play.Enter(territoryId);
            play.See("Floor Friend");
            play.Wait(20);
            play.Floor = DeepDungeonSets.Of(territoryId)!.Value.LastFloor;
            play.See("Floor Friend");
            play.Clear();
            play.Enter(PretendPlay.LimsaLowerDecks);
            play.See();
        }

        play.Expect("last floors", (901, 1000), (DeepDungeonSets.Of(territoryIds[^1])!.Value.FirstFloor, DeepDungeonSets.Of(territoryIds[^1])!.Value.LastFloor));
        play.Expect("cleared floor sets", 10, play.Count("encounter_events WHERE cleared = 1"));
        play.Expect("runs", 1, play.Count("encounters WHERE misc_int_2 IS NOT NULL"));
        play.Expect("cleared runs that reached floor 1000", 1, play.Count("encounters WHERE cleared = 1 AND misc_int_1 = 1000"));
        play.ExpectTimesSeen("Floor Friend", 1);

        List<AddonValue> menu = [new("Save Slot 1", 0), new(string.Empty, 0), new("Floor 901", 0), new("Save Slot 2", 0), new(string.Empty, 1), new("Floor 1,000", 0)];
        var slots = DeepDungeonSaveSlots.Parse(menu, PretendPatch.EndlessDungeon);
        play.Expect("last sets in the save menu", "8, 9", string.Join(", ", slots?.Select(s => s.LastSet) ?? []));
    }

    [Rule("New maps for the PvP modes HWM knows save their results")]
    public static void PvpMaps(PretendPlay play)
    {
        PlayMatch(play, PretendPatch.Frontline, PvpMode.Frontline);
        PlayMatch(play, PretendPatch.CrystallineConflict, PvpMode.CrystallineConflict);
        play.Expect("Frontline mode", PvpMode.Frontline, PvpModes.Of(PretendPatch.Frontline));
        play.Expect("Crystalline Conflict mode", PvpMode.CrystallineConflict, PvpModes.Of(PretendPatch.CrystallineConflict));
        play.Expect("winners placed", 2, play.Count("encounters WHERE misc_int_2 = 1"));
        play.ExpectMedal("Star Killer", EncounterMarker.TopKiller);
        play.ExpectTimesSeen("Star Killer", 2);
    }

    [Rule("A new PvP mode is saved as PvP with everyone in it, and never grouped")]
    public static void PvpModeNobodyKnows(PretendPlay play)
    {
        for (var match = 0; match < 3; match++)
        {
            play.Run(PretendPatch.NewPvpMode, true, ["Flag Carrier"]);
        }

        play.Expect("duty type", DutyCategory.PvP, DutyCategories.Of(PretendPatch.NewPvpMode));
        play.Expect("mode", null, PvpModes.Of(PretendPatch.NewPvpMode));
        play.ExpectTimesSeen("Flag Carrier", 3);
        play.ExpectMedal("Flag Carrier", EncounterMarker.LeftEarly, false);
        play.ExpectMedal("Flag Carrier", EncounterMarker.FirstToLeave, false);
    }

    private static void PlayMatch(PretendPlay play, uint territory_id, PvpMode mode)
    {
        play.Enter(territory_id);
        play.See("Star Killer", "Other Killer");
        play.Wait(5);
        PvpPlayerResult[] results =
        [
            new("Star Killer", PretendPlay.HomeWorld, PretendPlay.WhiteMage, 1, 7, 1, 4, 1000, 0, 0, 0, null),
            new("Other Killer", PretendPlay.HomeWorld, PretendPlay.WhiteMage, 2, 3, 5, 2, 900, 0, 0, 0, null),
        ];
        PvpStats.Record(ServiceContext.EncounterService.CurrentEncounter!, new PvpMatch(mode, 1, new() { [1] = 100, [2] = 60 }, [.. results]));
        play.Clear();
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.See();
    }

    [Rule("In a new zone of a field op HWM knows, new engagements, raids, notorious monsters and phantom jobs are saved with their names")]
    public static void FieldOpZone(PretendPlay play)
    {
        play.Settings.FieldOps.Tracking = FieldOpTracking.Events;
        play.YourStatuses = [PretendPatch.PhantomJobStatus];
        play.Enter(PretendPatch.FieldOpZone);
        Fight(play, EncounterEventType.CriticalEngagement, PretendPatch.CriticalEngagement);
        Fight(play, EncounterEventType.NotoriousMonster, PretendPatch.NotoriousMonster);
        Fight(play, EncounterEventType.FieldOpRaid, PretendPatch.FieldOpRaid);
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.Expect("events", 3, play.Count("encounter_events"));
        play.Expect("engagement", "Pretend and Punishment", DefaultTagCatalog.CriticalEngagement(PretendPatch.CriticalEngagement)?.Name);
        play.Expect("raid", "The Forked Tower: Pretend", FieldOpRaids.Name(PretendPatch.FieldOpRaid));
        play.Expect("notorious monster", "Pretend Till You Mend", DefaultTagCatalog.NotoriousMonster(PretendPatch.NotoriousMonster)?.Name);
        play.Expect("phantom job", "pPRE", DefaultTagCatalog.PhantomJob(PretendPatch.PhantomJob)?.Name);
        play.Expect("your phantom job", 1, play.Count($"encounters WHERE your_job_pairs LIKE '%{PretendPatch.PhantomJob}%'"));
        play.ExpectTimesSeen("Event Friend", 1);
        play.ExpectOnPlayerList("Far Stranger", false);
    }

    private static void Fight(PretendPlay play, EncounterEventType type, uint game_id)
    {
        List<PlayerData> people = [play.Person("Event Friend", position: FightCenter), play.Person("Far Stranger", position: FightCenter + new Vector3(500, 0, 0))];
        play.Update(people, field_op_event: new FieldOpEvent(type, game_id, FightCenter, 40));
        play.Update(people, field_op_event: new FieldOpEvent(type, game_id, FightCenter, 40));
        play.Update(people);
    }

    [Rule("A whole new field op follows your field op settings, instead of adding everyone nearby to your player list")]
    public static void NewFieldOp(PretendPlay play)
    {
        play.Settings.FieldOps.Tracking = FieldOpTracking.Party;
        play.Party.Add("Party Friend");
        play.Enter(PretendPatch.NewFieldOp);
        play.See("Party Friend", "Far Stranger");
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.Expect("duty type", DutyCategory.FieldOperation, DutyCategories.Of(PretendPatch.NewFieldOp));
        play.ExpectOnPlayerList("Party Friend", true);
        play.Settings.FieldOps.Tracking = FieldOpTracking.Events;
        play.Enter(PretendPatch.NewFieldOp);
        Fight(play, EncounterEventType.CriticalEngagement, PretendPatch.CriticalEngagement);
        play.Enter(PretendPlay.LimsaLowerDecks);
        play.ExpectTimesSeen("Event Friend", 1);
        play.ExpectOnPlayerList("Far Stranger", false);
    }

    [Rule("The tests to run after a patch name everything here that needs adding by hand")]
    public static void Noticed(PretendPlay play)
    {
        ExpectNoticed(play, nameof(NewContentTests.Expansions), PretendPatch.ExpansionName);
        ExpectNoticed(play, nameof(NewContentTests.Regions), "Pretend Region");
        ExpectNoticed(play, nameof(NewContentTests.DutyTypes), "Pretend Expeditions", "Pretend Frontier");
        ExpectNoticed(play, nameof(NewContentTests.Difficulties), "(Pretending)");
        ExpectNoticed(play, nameof(NewContentTests.PvpModeOfEveryMap), "Pretend Capture the Flag");
        ExpectNoticed(play, nameof(NewContentTests.AreaUses), "Pretend Settlement");
        ExpectNoticed(play, nameof(NewContentTests.DeepDungeons), "the Pretend Depths");
        ExpectNoticed(play, nameof(NewContentTests.FieldOps), "The Forked Tower: Pretend");
        ExpectNoticed(play, nameof(NewContentTests.Frontlines), "Pretend Glacier");
    }

    private static void ExpectNoticed(PretendPlay play, string test, params string[] names)
    {
        var message = string.Empty;
        try
        {
            typeof(NewContentTests).GetMethod(test)!.Invoke(null, [play]);
        }
        catch (TargetInvocationException failure) when (failure.InnerException is WrongResultException)
        {
            message = failure.InnerException.Message;
        }

        foreach (var name in names)
        {
            play.Expect($"{test} names {name} (it said \"{message}\")", true, message.Contains(name));
        }
    }
}
