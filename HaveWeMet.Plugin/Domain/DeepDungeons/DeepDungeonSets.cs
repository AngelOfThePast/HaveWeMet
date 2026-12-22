using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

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

public static partial class DeepDungeonSets
{
    #region Fields

    private const uint DeepDungeonContentType = 21;
    private const int FloorsPerSet = 10;
    private static readonly Dictionary<uint, string> ShortNames = new()
    {
        [1] = "PotD",
        [2] = "HoH",
        [3] = "EO",
        [4] = "PT",
    };
    private static readonly Lazy<Dictionary<uint, DeepDungeonSet>> ByTerritory = new(BuildSets);
    private static readonly Lazy<Dictionary<uint, string>> Names = new(BuildNames);

    #endregion

    #region Methods

    public static DeepDungeonSet? Of(uint territory_id)
    {
        return ByTerritory.Value.TryGetValue(territory_id, out var set) ? set : null;
    }

    public static bool IsSet(uint territory_id)
    {
        return ByTerritory.Value.ContainsKey(territory_id);
    }

    public static bool IsFinalSet(uint territory_id)
    {
        return Of(territory_id) is { } set &&
               set.LastFloor == ByTerritory.Value.Values.Where(o => o.DeepDungeonId == set.DeepDungeonId)
                                                        .Max(o => o.LastFloor);
    }

    public static uint DutyTerritory(uint territory_id)
    {
        return Of(territory_id) is { } set
            ? ByTerritory.Value.Where(e => e.Value.DeepDungeonId == set.DeepDungeonId)
                               .MinBy(e => e.Value.Index)
                               .Key
            : territory_id;
    }

    public static string? RunName(uint territory_id)
    {
        return Of(territory_id) is { } set ? Name(set.DeepDungeonId) : null;
    }

    public static string Name(uint deep_dungeon_id)
    {
        return Names.Value.TryGetValue(deep_dungeon_id, out var deepDungeonName) ? deepDungeonName : $"Deep Dungeon {deep_dungeon_id}";
    }

    public static string ShortName(uint deep_dungeon_id)
    {
        return ShortNames.TryGetValue(deep_dungeon_id, out var shortName) ? shortName : Name(deep_dungeon_id);
    }

    [GeneratedRegex(@"\((?<word>\w+) (?<first>\d+)-(?<last>\d+)\)")]
    private static partial Regex FloorPattern();

    private static Dictionary<uint, string> BuildNames()
    {
        return Plugin.DataManager.GetExcelSheet<DeepDungeon>()
            .Select(r => (r.RowId, Name: r.Name.ExtractText()))
            .Where(r => r.Name.Length > 0)
            .ToDictionary(r => r.RowId, r => Capitalize(r.Name));
    }

    private static Dictionary<uint, DeepDungeonSet> BuildSets()
    {
        var sets = new Dictionary<uint, DeepDungeonSet>();
        foreach (var condition in Plugin.DataManager.GetExcelSheet<ContentFinderCondition>().Where(r => r.ContentType.RowId == DeepDungeonContentType))
        {
            if (ToSet(condition) is { } set)
            {
                sets[condition.TerritoryType.RowId] = set;
            }
        }

        return sets;
    }

    private static DeepDungeonSet? ToSet(ContentFinderCondition condition)
    {
        var conditionName = condition.Name.ExtractText();
        var floors = FloorPattern().Match(conditionName);
        if (!floors.Success ||
            DeepDungeonIdOf(conditionName) is not { } deepDungeonId)
        {
            return null;
        }

        var firstFloor = int.Parse(floors.Groups["first"].Value);
        var lastFloor = int.Parse(floors.Groups["last"].Value);
        return new DeepDungeonSet(deepDungeonId, (firstFloor - 1) / FloorsPerSet, firstFloor, lastFloor, floors.Groups["word"].Value);
    }

    private static uint? DeepDungeonIdOf(string duty_name)
    {
        foreach (var (deepDungeonId, deepDungeonName) in Names.Value)
        {
            if (duty_name.StartsWith(deepDungeonName, StringComparison.OrdinalIgnoreCase))
            {
                return deepDungeonId;
            }
        }

        return null;
    }

    private static string Capitalize(string text)
    {
        return char.ToUpperInvariant(text[0]) + text[1..];
    }

    #endregion
}
