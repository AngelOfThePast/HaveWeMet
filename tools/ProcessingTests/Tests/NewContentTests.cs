using System.Reflection;
using System.Text.RegularExpressions;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using HaveWeMet;
using Lumina.Excel.Sheets;

namespace ProcessingTests;

// Run these after a patch: dotnet run -- NewContent
// Each failure names something new in the game and the file to add it to. HWM keeps working until then, with a plainer name or icon.
public static class NewContentTests
{
    private const uint DeepDungeonType = 21;
    private const uint FrontlineUse = 18;
    private const uint FieldsOfGlory = 554;
    private const uint OnsalHakair = 888;

    private const uint PvpType = 6;
    private const uint FinalVerse = 1333;
    private const uint FinalVerseQuantum = 1311;
    private const uint PilgrimsTraverse = 1281;
    private const uint MaskedCarnivale = 796;
    private const uint MaskedCarnivaleType = 27;
    private const uint FuathTrickster = 8682;
    private const uint KeeperOfTheKeys = 8683;

    // Every kind of area outside duties that HWM has been checked in, by the number the game gives it (TerritoryIntendedUse).
    private static uint[] CheckedAreaUses { get; } = [0, 1, 2, 3, 5, 6, 7, 12, 13, 14, 15, 18, 21, 22, 23, 28, 30, 32, 40, 49, 54, 56, 60, 63];

    // What the game puts in brackets after a duty's name, for every one that HWM gives the right duty type.
    private static string[] CheckedDifficulties { get; } = ["(Hard)", "(Extreme)", "(Savage)", "(Ultimate)", "(Chaotic)", "(Quantum)", "(Advanced)", "(Unreal)", "(Fierce)"];

    // Dungeons, guildhests, trials, raids, Ultimates, Variant and Criterion, Chaotic, and the Final Verse. Other duties have maps and match rules in brackets.
    private static uint[] TypesWithDifficulties { get; } = [2, 3, 4, 5, 28, 30, 37, 39];

    // Party Finder categories whose listings aren't for one duty, so HWM doesn't tie them to one.
    private static AgentLookingForGroup.DutyCategory[] PartyFinderWithoutOneDuty { get; } =
    [
        AgentLookingForGroup.DutyCategory.None, AgentLookingForGroup.DutyCategory.Roulette, AgentLookingForGroup.DutyCategory.GoldSaucer, AgentLookingForGroup.DutyCategory.FATEs,
        AgentLookingForGroup.DutyCategory.TreasureHunts, AgentLookingForGroup.DutyCategory.TheHunt, AgentLookingForGroup.DutyCategory.GatheringForays, AgentLookingForGroup.DutyCategory.DeepDungeons,
    ];

    private static uint[] FrontlinesWithoutObjectives { get; } = [FieldsOfGlory, OnsalHakair];

    [Rule("Every job has a role and an icon, straight from the game")]
    public static void Jobs(PretendPlay play)
    {
        var jobs = Sheet<ClassJob>().Where(j => j.Role != 0)
                                    .ToList();
        ExpectNothingNew("Game/Sheets/JobRoleLookup.cs", jobs.Where(j => JobRoleLookup.RoleOf(j.RowId) == null)
                                                             .Select(j => $"{j.RowId} {j.Name}"));
        ExpectNothingNew("Processing/Players/PlayerIdentifiers/Tags/DefaultTagCatalog.cs (JobIconBase)", jobs.Where(j => !Plugin.DataManager.FileExists($"ui/icon/062000/{62100 + j.RowId:D6}.tex"))
                                                                                                              .Select(j => $"{j.RowId} {j.Name}"));
        play.Expect("a gladiator's job", 19u, JobRoleLookup.ResolveJob(1));
        play.Expect("an arcanist's job", 27u, JobRoleLookup.ResolveJob(26));
        play.Expect("a scholar's job", 28u, JobRoleLookup.ResolveJob(28));
        play.Expect("a red mage's role", JobRole.Caster, JobRoleLookup.RoleOf(35));
        play.Expect("a dancer's role", JobRole.PhysicalRanged, JobRoleLookup.RoleOf(38));
        play.Expect("a miner's role", null, JobRoleLookup.RoleOf(16));
    }

    [Rule("Every expansion has a short name for its hunt trains and the hunters who post its marks")]
    public static void Expansions(PretendPlay play)
    {
        var expansions = Sheet<ExVersion>().Where(e => e.Name.ExtractText().Length > 0)
                                           .Select(e => (Id: (int)e.RowId, Name: e.Name.ExtractText()))
                                           .ToList();
        ExpectNothingNew("Processing/Activities/HuntTrains/HuntNames.cs (Expansions)", expansions.Where(e => e.Id >= Table<string[]>(typeof(HuntNames), "Expansions").Length)
                                                                                                 .Select(e => e.Name));
        ExpectNothingNew("Processing/Activities/HuntTrains/HuntDescriptions.cs (Associations)", expansions.Where(e => e.Id >= Table<string[]>(typeof(HuntDescriptions), "Associations").Length)
                                                                                                           .Select(e => e.Name));
        ExpectNothingNew("Frontend/Windows/Pages/Encounters/EncounterPage/HuntTrains/HuntBills.cs (Posters)", expansions.Where(e => e.Id >= Table<Array>(typeof(HuntBills), "Posters").Length)
                                                                                                                         .Select(e => e.Name));
    }

    [Rule("Every region you can teleport to has its own emblem and color")]
    public static void Regions(PretendPlay play)
    {
        var known = Table<Dictionary<uint, RegionEmblem>>(typeof(RegionEmblems), "ByRegion");
        var regions = Sheet<Aetheryte>().Where(a => a.IsAetheryte && a.Territory.ValueNullable?.PlaceNameRegion.RowId > 0)
                                        .Select(a => a.Territory.Value.PlaceNameRegion.Value)
                                        .DistinctBy(r => r.RowId)
                                        .ToList();
        play.Expect("a region without any emblem", false, regions.Any(r => RegionEmblems.Of(r.RowId) == null));
        ExpectNothingNew("Processing/Activities/ZoneVisits/RegionEmblems.cs (ByRegion)", regions.Where(r => !known.ContainsKey(r.RowId))
                                                                                                .Select(r => $"{r.RowId} {r.Name}"));
    }

    [Rule("Every kind of duty has a duty type")]
    public static void DutyTypes(PretendPlay play)
    {
        var unknown = Sheet<ContentFinderCondition>().Where(d => d.TerritoryType.RowId != 0 && d.Name.ExtractText().Length > 0 && DutyCategories.IsNewType(d.TerritoryType.RowId))
                                                     .GroupBy(d => d.ContentType.RowId);
        ExpectNothingNew("Processing/Activities/Duties/DutyCategories.cs (KnownCategory)", unknown.Select(t => $"content type {t.Key} {t.First().ContentType.Value.Name}, such as {t.First().Name}"));
    }

    [Rule("Every difficulty in a duty's name is one HWM knows")]
    public static void Difficulties(PretendPlay play)
    {
        var unknown = Sheet<ContentFinderCondition>().Where(d => d.TerritoryType.RowId != 0 && TypesWithDifficulties.Contains(d.ContentType.RowId))
                                                     .Select(d => (Name: d.Name.ExtractText(), Difficulty: Regex.Match(d.Name.ExtractText(), @"\([^()]+\)$").Value))
                                                     .Where(d => d.Difficulty.Length > 0 && !CheckedDifficulties.Contains(d.Difficulty))
                                                     .GroupBy(d => d.Difficulty);
        ExpectNothingNew("Processing/Activities/Duties/DutyCategories.cs (RaidCategory or TrialCategory), then to CheckedDifficulties in this test", unknown.Select(d => $"{d.Key}, such as {d.First().Name}"));
    }

    [Rule("Every duty type has a name, an icon and a text for mark rules")]
    public static void DutyTypeTexts(PretendPlay play)
    {
        var types = DutyCategories.All.Where(c => c != DutyCategory.Other)
                                      .ToList();
        ExpectNothingNew("Processing/Activities/Duties/DutyCategories.cs (Name)", types.Where(c => DutyCategories.Name(c) == DutyCategories.Name(DutyCategory.Other))
                                                                                       .Select(c => $"{c}"));
        ExpectNothingNew("Processing/Activities/Duties/DutyCategories.cs (IconContentType)", types.Where(c => DutyCategories.Icon(c).Id == 0)
                                                                                                  .Select(c => $"{c}"));
        var anyOf = typeof(MarkRuleDescription).GetMethod("AnyOf", BindingFlags.NonPublic | BindingFlags.Static) ?? throw new WrongResultException("MarkRuleDescription has no AnyOf anymore, so update this test");
        ExpectNothingNew("Processing/Players/PlayerIdentifiers/NameplateMarks/MarkRuleDescription.cs (AnyOf)", types.Except([DutyCategory.ZoneVisit, DutyCategory.Interaction])
                                                                                                                    .Where(c => (string)anyOf.Invoke(null, [c])! == DutyCategories.Name(c))
                                                                                                                    .Select(c => $"{c}"));
    }

    [Rule("A clear in a kind of duty HWM doesn't know yet is saved anyway")]
    public static void ClearOfNewType(PretendPlay play)
    {
        var leftAsOther = Table<HashSet<uint>>(typeof(DutyCategories), "TypesLeftAsOther");
        leftAsOther.Remove(MaskedCarnivaleType);
        try
        {
            play.Run(MaskedCarnivale, true, ["Tank One"]);
            play.Expect("cleared runs", 1, play.Count($"encounters WHERE territory_type_id = {MaskedCarnivale} AND cleared = 1"));
        }
        finally
        {
            leftAsOther.Add(MaskedCarnivaleType);
        }
    }

    [Rule("The Final Verse is a trial that looks like a deep dungeon")]
    public static void FinalVerseIsTrial(PretendPlay play)
    {
        var deepDungeonTag = DefaultTagCatalog.Duty(PilgrimsTraverse)!;
        foreach (var territoryId in new[] { FinalVerse, FinalVerseQuantum })
        {
            play.Run(territoryId, true, ["Tank One"]);
            play.Expect($"cleared runs of {territoryId}", 1, play.Count($"encounters WHERE territory_type_id = {territoryId} AND cleared = 1"));
            var tag = DefaultTagCatalog.Duty(territoryId)!;
            play.Expect("duty type", DutyCategory.Trial, DutyCategories.Of(territoryId));
            play.Expect("duty type in the tag", "Trials", DefaultTagCatalog.DutyType(territoryId).Name);
            play.Expect("icon", deepDungeonTag.IconId, tag.IconId);
            play.Expect("color", deepDungeonTag.Color, tag.Color);
        }
    }

    [Rule("Every PvP duty has a PvP mode")]
    public static void PvpModeOfEveryMap(PretendPlay play)
    {
        var maps = Sheet<ContentFinderCondition>().Where(d => d.ContentType.RowId == PvpType && d.TerritoryType.RowId != 0);
        ExpectNothingNew("Processing/Activities/Pvp/PvpModes.cs (Of)", maps.Where(d => PvpModes.Of(d.TerritoryType.RowId) == null)
                                                                           .Select(d => $"{d.TerritoryType.RowId} {d.Name}, area use {d.TerritoryType.Value.TerritoryIntendedUse.RowId}"));
    }

    [Rule("Every kind of area outside duties has been checked")]
    public static void AreaUses(PretendPlay play)
    {
        var areas = Sheet<TerritoryType>().Where(t => t.PlaceName.ValueNullable?.Name.ExtractText().Length > 0 && !LocationTypeExtensions.IsDutyTerritory(t.RowId) && !CheckedAreaUses.Contains(t.TerritoryIntendedUse.RowId))
                                          .GroupBy(t => t.TerritoryIntendedUse.RowId);
        ExpectNothingNew("Processing/Players/PlayerIdentifiers/Tags/DefaultTagCatalog.cs (AreaIcon), then to CheckedAreaUses in this test", areas.Select(a => $"area use {a.Key}, such as {a.First().RowId} {a.First().PlaceName.Value.Name}"));
    }

    [Rule("Every Party Finder category is tied to a duty or known not to be")]
    public static void PartyFinderCategories(PretendPlay play)
    {
        var field = typeof(PartyFinderListing).GetField("SingleDutyCategories", BindingFlags.NonPublic | BindingFlags.Static) ?? throw new WrongResultException("PartyFinderListing has no SingleDutyCategories anymore, so update this test");
        var tied = (AgentLookingForGroup.DutyCategory)field.GetRawConstantValue()!;
        ExpectNothingNew("Game/Activities/Duties/PartyFinder/PartyFinderListing.cs (SingleDutyCategories)", Enum.GetValues<AgentLookingForGroup.DutyCategory>().Where(c => (c & tied) == 0 && !PartyFinderWithoutOneDuty.Contains(c))
                                                                                                                                                              .Select(c => $"{c}"));
    }

    [Rule("Every rare guest in a treasure dungeon is on the list")]
    public static void RareGuests(PretendPlay play)
    {
        var known = Table<uint[]>(typeof(TreasureDungeonTracker), "RareGuestNameIds");
        var guestNames = new[] { FuathTrickster, KeeperOfTheKeys }.Select(MonsterName)
                                                                  .ToHashSet(StringComparer.OrdinalIgnoreCase);
        ExpectNothingNew("Game/Activities/TreasureDungeons/TreasureDungeonTracker.cs (RareGuestNameIds)", Sheet<BNpcName>().Where(n => guestNames.Contains(n.Singular.ExtractText()) && !known.Contains(n.RowId))
                                                                                                                           .Select(n => $"{n.RowId} {n.Singular}"));
    }

    [Rule("The game's numbers HWM listens for still mean the same thing")]
    public static void FixedNumbers(PretendPlay play)
    {
        ExpectMessage(typeof(TreasureDungeonTracker), "SummonReplacedMessage", "drives off");
        ExpectMessage(typeof(TreasureDungeonTracker), "SlotSummonAppearsMessage", "hypnoslot");
        ExpectMessage(typeof(TreasureDungeonTracker), "SlotSummonBeatenMessage", "enemies have been defeated");
        ExpectMessage(typeof(TreasureDungeonTracker), "GateOpensMessage", "chamber opens");
        ExpectMessage(typeof(TreasureDungeonTracker), "LaterGateOpensMessage", "The gate to");
        ExpectMessage(typeof(TreasureDungeonTracker), "TrappedMessage", "A trap is triggered");
        ExpectMessage(typeof(FirstClearWatcher), "AchievementEarnedMessage", "achievement");
        ExpectMessage(typeof(FieldOpRaidClearWatcher), "ObtainedCurrencyMessage", "You obtain");
        ExpectMessage(typeof(FieldOpRaidClearWatcher), "CurrencyCappedMessage", "cannot carry any more");
        ExpectMessage(typeof(FieldOpRaidClearWatcher), "MettleGainedMessage", "mettle");
        ExpectMessage(typeof(HuntShoutWatcher), "SsMinionsMessage", "extraordinarily powerful mark");
        ExpectName(typeof(DeepDungeonSaveSlots), "EntranceAddonId", "Entrance", i => Sheet<Addon>().GetRow(i).Text.ExtractText());
        ExpectName(typeof(DeepDungeonSaveMenuWatcher), "ResetPromptAddonId", "Select data to reset.", i => Sheet<Addon>().GetRow(i).Text.ExtractText());
        ExpectName(typeof(FieldOpReader), "DutiesAsAssignedStatusId", "Duties as Assigned", i => Sheet<Status>().GetRow(i).Name.ExtractText());
        ExpectName(typeof(FieldOpReader), "HoofingItStatusId", "Hoofing It", i => Sheet<Status>().GetRow(i).Name.ExtractText());
        ExpectName(typeof(FieldOpReader), "EurekaResurrectionRestrictedStatusId", "Resurrection Restricted", i => Sheet<Status>().GetRow(i).Name.ExtractText());
    }

    [Rule("The game's pictures HWM draws with are still there")]
    public static void Pictures(PretendPlay play)
    {
        var posters = Table<Array>(typeof(HuntBills), "Posters").Cast<object>()
                                                                .Select(p => (string)p.GetType().GetProperty("TexturePath")!.GetValue(p)!);
        string[] pictures =
        [
            .. posters, RegionEmblems.TexturePath, Number<string>(typeof(UldIcon), "MainCommandTexture"), Number<string>(typeof(PvpTeamStyle), "FrontlineFlagsPath"), Number<string>(typeof(TreasureTiles), "VaultTilesPath"),
            "ui/uld/PvPMKSResult_hr1.tex", "ui/uld/PVPSimulationResult_hr1.tex",
        ];
        ExpectNothingNew("the file that names it (the picture moved or was renamed)", pictures.Where(p => !Plugin.DataManager.FileExists(p)));
    }

    [Rule("Every deep dungeon has floor sets HWM can read and an entrance")]
    public static void DeepDungeons(PretendPlay play)
    {
        var entrances = Table<Dictionary<uint, uint>>(typeof(DeepDungeonSaveSlots), "DeepDungeonByEntrance");
        ExpectNothingNew("Processing/Activities/DeepDungeons/DeepDungeonSaveSlots.cs (DeepDungeonByEntrance)", Sheet<DeepDungeon>().Where(d => d.Name.ExtractText().Length > 0 && !entrances.ContainsValue(d.RowId))
                                                                                                                                    .Select(d => $"{d.RowId} {d.Name}"));
        ExpectNothingNew("Processing/Activities/DeepDungeons/DeepDungeonSets.cs (FloorPattern)", Sheet<ContentFinderCondition>().Where(d => d.ContentType.RowId == DeepDungeonType && d.TerritoryType.RowId != 0 && !DeepDungeonSets.IsSet(d.TerritoryType.RowId))
                                                                                                                                 .Select(d => d.Name.ExtractText()));
    }

    [Rule("Every field op raid has a last boss to know a clear by, and every phantom job a short name")]
    public static void FieldOps(PretendPlay play)
    {
        ExpectNothingNew("Processing/Activities/FieldOps/FieldOpRaids.cs (FinalBossNameId)", FieldOpRaids.All.Where(r => !FieldOpRaids.HasClearSignal(r.Id))
                                                                                                             .Select(r => $"{r.Id} {r.Name}"));
        var codes = Table<string[]>(typeof(PhantomJobs), "Codes");
        ExpectNothingNew("Processing/Activities/FieldOps/PhantomJobs.cs (Codes)", Sheet<MKDSupportJob>().Where(j => j.RowId >= codes.Length && j.Name.ExtractText().Length > 0)
                                                                                                        .Select(j => $"{j.RowId} {j.Name}"));
    }

    [Rule("Every Frontline map has a name for its objective score")]
    public static void Frontlines(PretendPlay play)
    {
        var maps = Sheet<ContentFinderCondition>().Where(d => d.TerritoryType.ValueNullable?.TerritoryIntendedUse.RowId == FrontlineUse && d.Name.ExtractText().Length > 0);
        ExpectNothingNew("Processing/Activities/Pvp/PvpStats.cs (FrontlineObjectiveName)", maps.Where(d => PvpStats.ObjectiveName(d.TerritoryType.RowId) == null && !FrontlinesWithoutObjectives.Contains(d.TerritoryType.RowId))
                                                                                               .Select(d => $"{d.TerritoryType.RowId} {d.Name}"));
    }

    private static void ExpectMessage(Type owner, string name, string words)
    {
        var messageId = Number<uint>(owner, name);
        var text = Sheet<LogMessage>().GetRow(messageId).Text.ExtractText();
        if (!text.Contains(words, StringComparison.OrdinalIgnoreCase))
        {
            throw new WrongResultException($"{owner.Name}.{name} is {messageId}, which now says \"{text}\" instead of \"{words}\"");
        }
    }

    private static void ExpectName(Type owner, string name, string expected, Func<uint, string> text_of)
    {
        var number = Number<uint>(owner, name);
        var text = text_of(number);
        if (!text.Equals(expected, StringComparison.OrdinalIgnoreCase))
        {
            throw new WrongResultException($"{owner.Name}.{name} is {number}, which is now \"{text}\" instead of \"{expected}\"");
        }
    }

    private static string MonsterName(uint name_id) => Sheet<BNpcName>().GetRow(name_id).Singular.ExtractText();

    private static T Number<T>(Type owner, string name)
    {
        var field = owner.GetField(name, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static) ?? throw new WrongResultException($"{owner.Name} has no {name} anymore, so update this test");
        return (T)field.GetRawConstantValue()!;
    }

    private static Lumina.Excel.ExcelSheet<T> Sheet<T>() where T : struct, Lumina.Excel.IExcelRow<T> => Plugin.DataManager.GetExcelSheet<T>();

    private static T Table<T>(Type owner, string name) where T : class
    {
        return owner.GetProperty(name, BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null) as T ?? throw new WrongResultException($"{owner.Name} has no {name} list anymore, so update this test");
    }

    private static void ExpectNothingNew(string file, IEnumerable<string> missing)
    {
        var found = missing.ToList();
        if (found.Count > 0)
        {
            throw new WrongResultException($"add to {file}: {string.Join("; ", found)}");
        }
    }
}
