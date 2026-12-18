using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public sealed record SaveSlot(int Index, int LastSet, HashSet<uint> JobIds)
{
    #region Methods

    public override string ToString()
    {
        return $"slot {this.Index}: set {this.LastSet} with jobs {string.Join("/", this.JobIds)}";
    }

    #endregion
}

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
    private static readonly Dictionary<uint, uint> DeepDungeonByEntrance = new()
    {
        [SouthShroud] = PalaceOfTheDead,
        [RubySea] = HeavenOnHigh,
        [MorDhona] = EurekaOrthos,
        [IlMheg] = PilgrimsTraverse,
    };
    private static readonly Lazy<Dictionary<string, uint>> JobIdsByName = new(BuildJobNames);
    private static readonly Lazy<string> EntranceText = new(() => Plugin.DataManager.GetExcelSheet<Addon>().GetRow(EntranceAddonId).Text.ExtractText());

    #endregion

    #region Methods

    [GeneratedRegex(@"^Save Slot \d+$")]
    private static partial Regex SlotNamePattern();

    [GeneratedRegex(@"(?<floor>\d+)$")]
    private static partial Regex FloorPattern();

    public static uint? DeepDungeonAt(uint territory_id)
    {
        return DeepDungeonByEntrance.TryGetValue(territory_id, out var deepDungeonId) ? deepDungeonId : null;
    }

    public static List<SaveSlot>? Parse(IReadOnlyList<AddonValue> values)
    {
        var slotStarts = Enumerable.Range(0, values.Count).Where(index => SlotNamePattern().IsMatch(values[index].Text)).ToList();
        if (slotStarts.Count == 0)
        {
            return null;
        }

        var slots = new List<SaveSlot>();
        for (var order = 0; order < slotStarts.Count; order++)
        {
            var end = order + 1 < slotStarts.Count ? slotStarts[order + 1] : values.Count;
            var block = values.Skip(slotStarts[order]).Take(end - slotStarts[order]).ToList();
            if (block.Count <= FloorOffset)
            {
                return null;
            }

            var floorText = block[FloorOffset].Text.Trim();
            if (floorText == EntranceText.Value)
            {
                continue;
            }

            if (FloorPattern().Match(floorText) is not { Success: true } floor)
            {
                return null;
            }

            slots.Add(ToSlot(order, block, int.Parse(floor.Groups["floor"].Value)));
        }

        return slots;
    }

    private static SaveSlot ToSlot(int index, List<AddonValue> block, int next_floor)
    {
        var isCleared = block[ClearedFlagOffset].Number == ClearedFlag;
        var lastSet = ((next_floor - 1) / FloorsPerSet) - (isCleared ? 0 : 1);
        return new SaveSlot(index, lastSet, JobsIn(block));
    }

    private static HashSet<uint> JobsIn(IEnumerable<AddonValue> block)
    {
        return block.SelectMany(value => value.Text.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            .Select(text => JobIdsByName.Value.TryGetValue(text, out var jobId) ? jobId : 0)
            .Where(jobId => jobId != 0)
            .ToHashSet();
    }

    private static Dictionary<string, uint> BuildJobNames()
    {
        return Plugin.DataManager.GetExcelSheet<ClassJob>()
            .Select(job => (job.RowId, Name: job.Name.ExtractText()))
            .Where(job => job.RowId != 0 && job.Name.Length > 0)
            .GroupBy(job => job.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Max(job => job.RowId), StringComparer.OrdinalIgnoreCase);
    }

    #endregion
}
