using HaveWeMet;
using Lumina.Excel;
using Lumina.Excel.Sheets;

namespace ProcessingTests;

// Looks up the numbers the lists in HWM ask for, by any part of the English name: dotnet run -- find "Worqor"
public static class GameNumberFinder
{
    private const int MostShown = 40;

    #region Actions

    public static int Find(string search)
    {
        FakeGame.Start();
        FakeGame.DeleteFolder();
        if (string.IsNullOrWhiteSpace(search))
        {
            Console.WriteLine("Type part of a name after find, such as: find \"Worqor\"");
            return 1;
        }

        Show<ContentFinderCondition>("Duties (the number is the territory)", search, d => d.Name.ExtractText(), d => d.TerritoryType.RowId, Describe);
        Show<TerritoryType>("Zones", search, t => t.PlaceName.ValueNullable?.Name.ExtractText(), t => t.RowId, t => $"region {t.PlaceNameRegion.RowId} {t.PlaceNameRegion.ValueNullable?.Name}, area use {t.TerritoryIntendedUse.RowId}, expansion {t.ExVersion.RowId}");
        Show<ContentType>("Duty types", search, t => t.Name.ExtractText(), t => t.RowId, t => $"icon {t.Icon}");
        Show<BNpcName>("Monsters", search, n => n.Singular.ExtractText(), n => n.RowId);
        Show<Fate>("FATEs", search, f => f.Name.ExtractText(), f => f.RowId);
        Show<DynamicEvent>("Critical engagements and field op raids", search, e => e.Name.ExtractText(), e => e.RowId, e => $"type {e.EventType.RowId}");
        Show<DeepDungeon>("Deep dungeons", search, d => d.Name.ExtractText(), d => d.RowId);
        Show<ClassJob>("Classes", search, j => j.Name.ExtractText(), j => j.RowId, j => $"{j.Abbreviation}");
        Show<MKDSupportJob>("Phantom jobs", search, j => j.Name.ExtractText(), j => j.RowId);
        Show<Status>("Statuses", search, s => s.Name.ExtractText(), s => s.RowId);
        Show<Item>("Items", search, i => i.Name.ExtractText(), i => i.RowId);
        Show<LogMessage>("Chat messages", search, m => m.Text.ExtractText(), m => m.RowId);
        Show<Addon>("Window texts", search, a => a.Text.ExtractText(), a => a.RowId);
        return 0;
    }

    private static string Describe(ContentFinderCondition duty)
    {
        return $"{DutyCategories.Name(DutyCategories.Of(duty.TerritoryType.RowId))}, duty type {duty.ContentType.RowId}, area use {duty.TerritoryType.ValueNullable?.TerritoryIntendedUse.RowId}";
    }

    private static void Show<T>(string title, string search, Func<T, string?> name_of, Func<T, uint> number_of, Func<T, string>? details_of = null) where T : struct, IExcelRow<T>
    {
        var found = Plugin.DataManager.GetExcelSheet<T>().Where(r => name_of(r)?.Contains(search, StringComparison.OrdinalIgnoreCase) == true)
                                                         .Select(r => $"  {number_of(r),6}  {name_of(r)}{(details_of == null ? string.Empty : $"  ({details_of(r)})")}")
                                                         .Distinct()
                                                         .ToList();
        if (found.Count == 0)
        {
            return;
        }

        Console.WriteLine($"\n{title}");
        found.Take(MostShown).ToList().ForEach(Console.WriteLine);
        if (found.Count > MostShown)
        {
            Console.WriteLine($"  and {found.Count - MostShown} more, so type more of the name");
        }
    }

    #endregion
}
