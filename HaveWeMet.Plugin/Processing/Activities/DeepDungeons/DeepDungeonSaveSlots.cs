using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public static partial class DeepDungeonSaveSlots
{
    #region Fields

    private const int FloorsPerSet = 10;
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

    [GeneratedRegex(@"(?<floor>\d+)$")]
    private static partial Regex FloorPattern();

    public static uint? DeepDungeonAt(uint territory_id) => DeepDungeonByEntrance.TryGetValue(territory_id, out var deepDungeonId) ? deepDungeonId : null;

    public static List<SaveSlot>? Parse(IReadOnlyList<AddonValue> values)
    {
        var slotStarts = Enumerable.Range(0, values.Count)
                                   .Where(i => SlotNamePattern().IsMatch(values[i].Text))
                                   .ToList();
        var slotEnds = slotStarts.Skip(1)
                                 .Append(values.Count);
        var blocks = slotStarts.Zip(slotEnds, (s, e) => values.Take(s..e).ToList())
                               .ToList();
        if (blocks.Count == 0 || !blocks.All(IsReadable))
        {
            return null;
        }

        return blocks.Select((b, i) => (Block: b, Index: i))
                     .Where(s => !IsEmpty(s.Block))
                     .Select(s => ToSlot(s.Block, s.Index))
                     .ToList();
    }

    private static bool IsReadable(List<AddonValue> block)
    {
        return block.Count > FloorOffset && (IsEmpty(block) || FloorPattern().IsMatch(FloorText(block)));
    }

    private static bool IsEmpty(List<AddonValue> block) => FloorText(block) == EntranceText.Value;

    private static string FloorText(List<AddonValue> block) => block[FloorOffset].Text.Trim();

    private static SaveSlot ToSlot(List<AddonValue> block, int index)
    {
        var nextFloor = int.Parse(FloorPattern().Match(FloorText(block)).Groups["floor"].Value);
        var isSetCleared = block[ClearedFlagOffset].Number == ClearedFlag;
        var lastSet = ((nextFloor - 1) / FloorsPerSet) - (isSetCleared ? 0 : 1);
        return new SaveSlot(index, lastSet, JobsIn(block));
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
