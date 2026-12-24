using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public static partial class DeepDungeonSaveSlots
{
    #region Fields

    private const uint ClearedFlag = 1;
    private const int ClearedFlagOffset = 1;
    private const int FloorOffset = 2;
    private const uint EntranceAddonId = 10404;
    private const uint PalaceOfTheDead = 1;
    private const uint HeavenOnHigh = 2;
    private const uint EurekaOrthos = 3;
    private const uint PilgrimsTraverse = 4;
    private const uint SouthShroud = 153;
    private const uint MorDhona = 156;
    private const uint RubySea = 613;
    private const uint IlMheg = 816;

    #endregion

    #region Properties

    private static Dictionary<uint, uint> DeepDungeonByEntrance { get; } = new()
    {
        [SouthShroud] = PalaceOfTheDead,
        [RubySea] = HeavenOnHigh,
        [MorDhona] = EurekaOrthos,
        [IlMheg] = PilgrimsTraverse,
    };

    private static Lazy<Dictionary<string, uint>> JobIdsByName { get; } = new(BuildJobNames);
    private static Lazy<string> EntranceText { get; } = new(() => Plugin.DataManager.GetExcelSheet<Addon>().GetRow(EntranceAddonId).Text.ExtractText());

    #endregion

    #region Get

    [GeneratedRegex(@"^Save Slot \d+$")]
    private static partial Regex SlotNamePattern();

    [GeneratedRegex(@"(?<floor>\d[\d,]*)$")]
    private static partial Regex FloorPattern();

    public static uint? DeepDungeonAt(uint territory_id) => DeepDungeonByEntrance.TryGetValue(territory_id, out var deepDungeonId) ? deepDungeonId : null;

    public static List<SaveSlot>? Parse(IReadOnlyList<AddonValue> values, uint deep_dungeon_id)
    {
        var slotStarts = Enumerable.Range(0, values.Count)
                                   .Where(i => SlotNamePattern().IsMatch(values[i].Text))
                                   .ToList();
        var slotEnds = slotStarts.Skip(1)
                                 .Append(values.Count);
        var blocks = slotStarts.Zip(slotEnds, (s, e) => values.Take(s..e).ToList())
                               .ToList();
        if (blocks.Count == 0 || !blocks.All(b => IsReadable(b, deep_dungeon_id)))
        {
            return null;
        }

        return blocks.Select((b, i) => (Block: b, Index: i))
                     .Where(s => !IsEmpty(s.Block))
                     .Select(s => ToSlot(s.Block, s.Index, deep_dungeon_id))
                     .ToList();
    }

    private static bool IsReadable(List<AddonValue> block, uint deep_dungeon_id)
    {
        return block.Count > FloorOffset && (IsEmpty(block) || NextSet(block, deep_dungeon_id) != null);
    }

    private static DeepDungeonSet? NextSet(List<AddonValue> block, uint deep_dungeon_id)
    {
        var floor = FloorPattern().Match(FloorText(block));
        return floor.Success ? DeepDungeonSets.WithFloor(deep_dungeon_id, DeepDungeonSets.FloorNumber(floor.Groups["floor"].Value)) : null;
    }

    private static bool IsEmpty(List<AddonValue> block) => FloorText(block) == EntranceText.Value;

    private static string FloorText(List<AddonValue> block) => block[FloorOffset].Text.Trim();

    private static SaveSlot ToSlot(List<AddonValue> block, int index, uint deep_dungeon_id)
    {
        var nextSet = NextSet(block, deep_dungeon_id)!.Value;
        var isSetCleared = block[ClearedFlagOffset].Number == ClearedFlag;
        return new SaveSlot(index, isSetCleared ? nextSet.Index : nextSet.PreviousIndex, JobsIn(block));
    }

    private static HashSet<uint> JobsIn(IEnumerable<AddonValue> block)
    {
        return block.SelectMany(v => v.Text.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                    .Select(t => JobIdsByName.Value.TryGetValue(t, out var jobId) ? jobId : 0)
                    .Where(j => j != 0)
                    .ToHashSet();
    }

    private static Dictionary<string, uint> BuildJobNames()
    {
        return Plugin.DataManager.GetExcelSheet<ClassJob>().Select(j => (j.RowId, Name: j.Name.ExtractText()))
                                                           .Where(j => j.RowId != 0 && j.Name.Length > 0)
                                                           .GroupBy(j => j.Name, StringComparer.OrdinalIgnoreCase)
                                                           .ToDictionary(g => g.Key, g => g.Max(j => j.RowId), StringComparer.OrdinalIgnoreCase);
    }

    #endregion
}

public sealed record SaveSlot(int Index, int LastSet, HashSet<uint> JobIds)
{
    #region Answers

    public override string ToString()
    {
        return $"slot {this.Index}: set {this.LastSet} with jobs {string.Join("/", this.JobIds)}";
    }

    #endregion
}
