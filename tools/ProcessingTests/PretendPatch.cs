using System.Globalization;
using Lumina.Excel;
using Lumina.Excel.Sheets;

namespace ProcessingTests;

// A made-up expansion. Each row is a copy of a real one with a new number and name, the way new content usually looks in the game's files.
public static class PretendPatch
{
    #region Fields

    public const string ExpansionName = "Pretend Expansion";
    public const uint WardenOfIce = 44;
    public const uint IceArcher = 45;
    public const string DeepDungeonName = "the Pretend Depths";
    public const string EndlessDungeonName = "the Pretend Abyss";
    private const uint Dawntrail = 5;
    private const uint Tuliyollal = 1185;
    private const uint Urqopacha = 1187;
    private const uint UrqopachaAetheryte = 200;
    private const uint Paladin = 19;
    private const uint Machinist = 31;

    #endregion

    #region Properties

    public static bool IsInstalled { get; private set; }

    public static uint Expansion { get; private set; }
    public static uint Region { get; private set; }
    public static uint Town { get; private set; }
    public static uint Field { get; private set; }
    public static uint NewKindOfArea { get; private set; }
    public static uint Dungeon { get; private set; }
    public static uint Guildhest { get; private set; }
    public static uint Trial { get; private set; }
    public static uint Extreme { get; private set; }
    public static uint Unreal { get; private set; }
    public static uint Raid { get; private set; }
    public static uint Fierce { get; private set; }
    public static uint Savage { get; private set; }
    public static uint NewDifficulty { get; private set; }
    public static uint Alliance { get; private set; }
    public static uint Chaotic { get; private set; }
    public static uint Ultimate { get; private set; }
    public static uint Variant { get; private set; }
    public static uint Criterion { get; private set; }
    public static uint TreasureDungeon { get; private set; }
    public static uint Gate { get; private set; }
    public static uint OceanFishing { get; private set; }
    public static uint SoloDuty { get; private set; }
    public static uint NewDutyType { get; private set; }
    public static uint DutyOfNewType { get; private set; }
    public static uint DeepDungeon { get; private set; }
    public static uint DeepDungeonFirstFloors { get; private set; }
    public static uint DeepDungeonLastFloors { get; private set; }
    public static uint EndlessDungeon { get; private set; }
    public static uint EndlessDungeonFirstFloors { get; private set; }
    public static uint Frontline { get; private set; }
    public static uint CrystallineConflict { get; private set; }
    public static uint NewPvpMode { get; private set; }
    public static uint FieldOpZone { get; private set; }
    public static uint NewFieldOpType { get; private set; }
    public static uint NewFieldOp { get; private set; }
    public static uint CriticalEngagement { get; private set; }
    public static uint FieldOpRaid { get; private set; }
    public static uint PhantomJob { get; private set; }
    public static uint PhantomJobStatus { get; private set; }
    public static uint Fate { get; private set; }
    public static uint NotoriousMonster { get; private set; }
    public static uint Race { get; private set; }
    public static uint Clan { get; private set; }
    public static uint Emote { get; private set; }
    public static uint Roulette { get; private set; }
    public static List<uint> ARankBaseIds { get; } = [];
    public static uint SRankBaseId { get; private set; }

    private static ExcelModule Excel { get; set; } = null!;

    #endregion

    #region Actions

    public static void Install(ExcelModule excel)
    {
        Excel = excel;
        IsInstalled = true;
        Expansion = GameSheetEditor.Add<ExVersion>(Excel, Dawntrail, ("Name", ExpansionName));
        AddCharacters();
        AddOverworld();
        AddDuties();
        AddDeepDungeon();
        AddEndlessDungeon();
        AddPvp();
        AddFieldOps();
        AddHunts();
    }

    private static void AddCharacters()
    {
        GameSheetEditor.Put<ClassJob>(Excel, WardenOfIce, Paladin, ("Name", "warden of ice"), ("Abbreviation", "WOI"), ("JobIndex", 24), ("ClassJobParent", WardenOfIce));
        GameSheetEditor.Put<ClassJob>(Excel, IceArcher, Machinist, ("Name", "ice archer"), ("Abbreviation", "ICA"), ("JobIndex", 25), ("ClassJobParent", IceArcher));
        Race = GameSheetEditor.Add<Race>(Excel, 8, ("Masculine", "Pretender"), ("Feminine", "Pretender"));
        Clan = GameSheetEditor.Add<Tribe>(Excel, 16, ("Masculine", "Snowborn"), ("Feminine", "Snowborn"));
        Emote = GameSheetEditor.Add<Emote>(Excel, 1, ("Name", "Pretend Wave"));
    }

    private static void AddOverworld()
    {
        Region = GameSheetEditor.Add<PlaceName>(Excel, 4500, ("Name", "Pretend Region"));
        Town = AddZone(Tuliyollal, "Pretend Town");
        Field = AddZone(Urqopacha, "Pretend Field");
        var newUse = GameSheetEditor.Add<TerritoryIntendedUse>(Excel, 1);
        NewKindOfArea = AddZone(Urqopacha, "Pretend Settlement", newUse);
        GameSheetEditor.Add<Aetheryte>(Excel, UrqopachaAetheryte, ("Territory", Field), ("IsAetheryte", true));
        Fate = GameSheetEditor.Add<Fate>(Excel, 1809, ("Name", "Pretend to Be Surprised"));
    }

    private static uint AddZone(uint copied_territory_id, string name, uint? area_use = null)
    {
        var placeName = GameSheetEditor.Add<PlaceName>(Excel, 4500, ("Name", name));
        var use = area_use ?? Excel.GetSheet<TerritoryType>().GetRow(copied_territory_id).TerritoryIntendedUse.RowId;
        return GameSheetEditor.Add<TerritoryType>(Excel, copied_territory_id, ("PlaceName", placeName), ("PlaceNameRegion", Region), ("ExVersion", Expansion), ("TerritoryIntendedUse", use));
    }

    private static void AddDuties()
    {
        Dungeon = AddDuty(1314, "Pretend Dungeon");
        Guildhest = AddDuty(300, "Pretend Guildhest");
        Trial = AddDuty(1048, "the Pretend Primal");
        Extreme = AddDuty(1362, "the Pretend Primal (Extreme)");
        Unreal = AddDuty(1372, "the Pretend Primal (Unreal)");
        Raid = AddDuty(1326, "Pretend Raid M1");
        Fierce = AddDuty(1327, "Pretend Raid M1 (Fierce)");
        Savage = AddDuty(1327, "Pretend Raid M1 (Savage)");
        NewDifficulty = AddDuty(1327, "Pretend Raid M1 (Pretending)");
        Alliance = AddDuty(1368, "Pretend City: The First Walk");
        Chaotic = AddDuty(1241, "the Pretend Cloud (Chaotic)");
        Ultimate = AddDuty(1363, "Pretending Forever (Ultimate)");
        Variant = AddDuty(1315, "The Pretender's Tale");
        Criterion = AddDuty(1317, "Another Pretender's Tale");
        TreasureDungeon = AddDuty(1279, "Vault Pretendia");
        Gate = AddDuty(1165, "Pretenderville");
        OceanFishing = AddDuty(1163, "Pretend Ocean Fishing");
        SoloDuty = AddDuty(1371, "A Pretend Quest");
        NewDutyType = GameSheetEditor.Add<ContentType>(Excel, 2, ("Name", "Pretend Expeditions"));
        DutyOfNewType = AddDuty(1314, "the First Pretend Expedition", NewDutyType);
        Roulette = GameSheetEditor.Add<ContentRoulette>(Excel, 1, ("Name", "Duty Roulette: Pretending"));
    }

    private static uint AddDuty(uint copied_territory_id, string name, uint? duty_type = null, uint? area_use = null)
    {
        var copiedDuty = Excel.GetSheet<ContentFinderCondition>().First(d => d.TerritoryType.RowId == copied_territory_id);
        var territoryId = AddZone(copied_territory_id, name, area_use);
        GameSheetEditor.Add<ContentFinderCondition>(Excel, copiedDuty.RowId, ("Name", name), ("TerritoryType", territoryId), ("ContentType", duty_type ?? copiedDuty.ContentType.RowId));
        return territoryId;
    }

    private static void AddDeepDungeon()
    {
        DeepDungeon = GameSheetEditor.Add<DeepDungeon>(Excel, 4, ("Name", DeepDungeonName));
        DeepDungeonFirstFloors = AddDuty(1290, $"{DeepDungeonName} (Caverns 1-10)");
        for (var floor = 11; floor < 91; floor += 10)
        {
            AddDuty(1290, $"{DeepDungeonName} (Caverns {floor}-{floor + 9})");
        }

        DeepDungeonLastFloors = AddDuty(1290, $"{DeepDungeonName} (Caverns 91-100)");
    }

    // 1000 floors in sets of 100, with a comma in the last number.
    private static void AddEndlessDungeon()
    {
        EndlessDungeon = GameSheetEditor.Add<DeepDungeon>(Excel, 4, ("Name", EndlessDungeonName));
        EndlessDungeonFirstFloors = AddDuty(1290, $"{EndlessDungeonName} (Pits 1-100)");
        for (var floor = 101; floor < 1000; floor += 100)
        {
            AddDuty(1290, $"{EndlessDungeonName} (Pits {floor}-{(floor + 99).ToString("N0", CultureInfo.InvariantCulture)})");
        }
    }

    private static void AddPvp()
    {
        Frontline = AddDuty(1313, "Pretend Glacier (Shatter)");
        CrystallineConflict = AddDuty(1357, "the Pretend Arena");
        var newUse = GameSheetEditor.Add<TerritoryIntendedUse>(Excel, 18);
        NewPvpMode = AddDuty(1357, "Pretend Capture the Flag", area_use: newUse);
    }

    private static void AddFieldOps()
    {
        FieldOpZone = AddDuty(1346, "the Occult Crescent: Pretend Horn");
        NewFieldOpType = GameSheetEditor.Add<ContentType>(Excel, 38, ("Name", "Pretend Frontier"));
        NewFieldOp = AddDuty(1346, "the Pretend Frontier", NewFieldOpType);
        CriticalEngagement = GameSheetEditor.Add<DynamicEvent>(Excel, 63, ("Name", "Pretend and Punishment"));
        FieldOpRaid = GameSheetEditor.Add<DynamicEvent>(Excel, 64, ("Name", "The Forked Tower: Pretend"));
        PhantomJob = GameSheetEditor.Add<MKDSupportJob>(Excel, 1, ("Name", "Phantom Pretender"), ("NameEnglish", "Phantom Pretender"));
        PhantomJobStatus = GameSheetEditor.Add<Status>(Excel, 4242, ("Name", "Phantom Pretender"));
        NotoriousMonster = GameSheetEditor.Add<Fate>(Excel, 1332, ("Name", "Pretend Till You Mend"));
    }

    // Copies one Dawntrail zone's marks in their order: two B ranks, two A ranks and the S rank.
    private static void AddHunts()
    {
        AddMark(282, "pretend beetle");
        AddMark(283, "pretend toad");
        ARankBaseIds.Add(AddMark(284, "pretend sweeper"));
        ARankBaseIds.Add(AddMark(285, "pretend eye"));
        SRankBaseId = AddMark(286, "the Pretender");
    }

    private static uint AddMark(uint copied_mark_id, string name)
    {
        var copiedMark = Excel.GetSheet<NotoriousMonster>().GetRow(copied_mark_id);
        var nameId = GameSheetEditor.Add<BNpcName>(Excel, copiedMark.BNpcName.RowId, ("Singular", name));
        var baseId = GameSheetEditor.Add<BNpcBase>(Excel, copiedMark.BNpcBase.RowId);
        GameSheetEditor.Add<NotoriousMonster>(Excel, copied_mark_id, ("BNpcName", nameId), ("BNpcBase", baseId));
        return baseId;
    }

    #endregion
}
