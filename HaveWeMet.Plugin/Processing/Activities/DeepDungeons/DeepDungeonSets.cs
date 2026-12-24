using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public static partial class DeepDungeonSets
{
    #region Fields

    private const uint DeepDungeonContentType = 21;

    #endregion

    #region Properties

    private static Lazy<Dictionary<uint, DeepDungeonSet>> ByTerritory { get; } = new(BuildSets);
    private static Lazy<Dictionary<uint, string>> Names { get; } = new(BuildNames);

    #endregion

    #region Get

    public static DeepDungeonSet? Of(uint territory_id) => ByTerritory.Value.TryGetValue(territory_id, out var set) ? set : null;

    public static DeepDungeonSet? WithFloor(uint deep_dungeon_id, int floor)
    {
        return ByTerritory.Value.Values.Where(s => s.DeepDungeonId == deep_dungeon_id && s.FirstFloor <= floor && floor <= s.LastFloor)
                                       .Select(s => (DeepDungeonSet?)s)
                                       .FirstOrDefault();
    }

    public static bool IsSet(uint territory_id) => ByTerritory.Value.ContainsKey(territory_id);

    public static bool IsFinalSet(uint territory_id)
    {
        var set = Of(territory_id);
        return set != null && !ByTerritory.Value.Values.Any(s => s.DeepDungeonId == set.Value.DeepDungeonId && s.LastFloor > set.Value.LastFloor);
    }

    public static uint DutyTerritory(uint territory_id)
    {
        var set = Of(territory_id);
        return set == null ? territory_id : ByTerritory.Value.Where(s => s.Value.DeepDungeonId == set.Value.DeepDungeonId)
                                                             .MinBy(s => s.Value.Index)
                                                             .Key;
    }

    public static string? RunName(uint territory_id)
    {
        var set = Of(territory_id);
        return set == null ? null : Name(set.Value.DeepDungeonId);
    }

    public static string Name(uint deep_dungeon_id)
    {
        return Names.Value.TryGetValue(deep_dungeon_id, out var deepDungeonName) ? deepDungeonName : string.Format(Language.UnknownDeepDungeon, deep_dungeon_id);
    }

    public static int FloorNumber(string floor) => int.Parse(floor, NumberStyles.AllowThousands, CultureInfo.InvariantCulture);

    [GeneratedRegex(@"\((?<word>\w+) (?<first>\d[\d,]*)-(?<last>\d[\d,]*)\)")]
    private static partial Regex FloorPattern();

    private static Dictionary<uint, string> BuildNames()
    {
        return Plugin.DataManager.GetExcelSheet<DeepDungeon>().Select(d => (d.RowId, Name: d.Name.ExtractText()))
                                                              .Where(d => d.Name.Length > 0)
                                                              .ToDictionary(d => d.RowId, d => DefaultTagCatalog.CapitalizeFirst(d.Name));
    }

    private static Dictionary<uint, DeepDungeonSet> BuildSets()
    {
        return Plugin.DataManager.GetExcelSheet<ContentFinderCondition>().Where(d => d.ContentType.RowId == DeepDungeonContentType)
                                                                         .Select(d => (TerritoryId: d.TerritoryType.RowId, Set: ToSet(d.Name.ExtractText())))
                                                                         .Where(d => d.Set != null)
                                                                         .DistinctBy(d => d.TerritoryId)
                                                                         .GroupBy(d => d.Set!.Value.DeepDungeonId)
                                                                         .SelectMany(g => g.OrderBy(d => d.Set!.Value.FirstFloor)
                                                                                           .Select((d, i) => (d.TerritoryId, Set: d.Set!.Value with { Index = i })))
                                                                         .ToDictionary(d => d.TerritoryId, d => d.Set);
    }

    private static DeepDungeonSet? ToSet(string duty_name)
    {
        var floors = FloorPattern().Match(duty_name);
        var deepDungeonId = Names.Value.FirstOrDefault(n => duty_name.StartsWith(n.Value, StringComparison.OrdinalIgnoreCase)).Key;
        if (!floors.Success || deepDungeonId == 0)
        {
            return null;
        }

        return new DeepDungeonSet(deepDungeonId, 0, FloorNumber(floors.Groups["first"].Value), FloorNumber(floors.Groups["last"].Value), floors.Groups["word"].Value);
    }

    #endregion
}

public readonly record struct DeepDungeonSet(uint DeepDungeonId, int Index, int FirstFloor, int LastFloor, string FloorWord)
{
    #region Fields

    private const uint PalaceOfTheDead = 1;
    private const int PalaceOfTheDeadRecoverableFloors = 100;
    private const int RecoverableFloors = 30;

    #endregion

    #region Properties

    public int PreviousIndex => this.Index - 1;

    public string Floors => $"{this.FirstFloor}-{this.LastFloor}";

    public string FloorRange => $"{this.FloorWord} {this.Floors}";

    public bool IsRecoverable => this.LastFloor <= (this.DeepDungeonId == PalaceOfTheDead ? PalaceOfTheDeadRecoverableFloors : RecoverableFloors);

    #endregion
}
