using System.Reflection;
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

    // Quest battles, novice training, seasonal events, the Masked Carnivale and the Final Verse, which HWM has no duty type for.
    private static uint[] TypesLeftAsOther { get; } = [7, 20, 22, 27, 39];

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
        var unknown = Sheet<ContentFinderCondition>().Where(d => d.TerritoryType.RowId != 0 && d.ContentType.RowId != 0 && d.Name.ExtractText().Length > 0 && !TypesLeftAsOther.Contains(d.ContentType.RowId))
                                                     .Where(d => DutyCategories.Of(d.TerritoryType.RowId) == DutyCategory.Other)
                                                     .GroupBy(d => d.ContentType.RowId);
        ExpectNothingNew("Processing/Activities/Duties/DutyCategories.cs (Of)", unknown.Select(t => $"content type {t.Key} {t.First().ContentType.Value.Name}, such as {t.First().Name}"));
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
