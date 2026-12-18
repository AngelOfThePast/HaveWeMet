using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Client.Game.Event;
using FFXIVClientStructs.FFXIV.Client.Game.InstanceContent;

namespace HaveWeMet;

public sealed record DeepDungeonFrame(DeepDungeonSet Set, ulong YourContentId, string Party, string Poms, bool IsPartyLoaded, FieldOpFrame FloorSet, int Floor);

public static unsafe class DeepDungeonReader
{
    #region Fields

    private const char EntrySeparator = ',';
    private const char ValueSeparator = ':';
    private const byte NotLoadedFloor = 0;
    private const uint NoEntity = 0;
    private const uint InvalidEntity = 0xE0000000;

    #endregion

    #region Methods

    public static DeepDungeonFrame? Read(ulong your_content_id, uint your_job_id)
    {
        var territoryId = (uint)Plugin.ClientStateHandler.TerritoryType;
        if (your_content_id == 0 ||
            DeepDungeonSets.Of(territoryId) is not { } set)
        {
            return null;
        }

        var framework = EventFramework.Instance();
        var director = framework == null ? null : framework->GetInstanceContentDeepDungeon();
        if (director == null ||
            director->Floor == NotLoadedFloor)
        {
            return null;
        }

        var lineup = ReadLineup(your_content_id, your_job_id);
        var partySize = CountPartySlots(director->Party);
        var isPartyLoaded = lineup.Count == partySize &&
                            lineup.All(m => m.Value != 0);
        return new DeepDungeonFrame(set, your_content_id, Join(lineup), ReadPoms(director->Items), isPartyLoaded, FloorSetFrame(territoryId, lineup), director->Floor);
    }

    private static FieldOpFrame FloorSetFrame(uint territory_id, Dictionary<ulong, uint> lineup)
    {
        return new(new FieldOpEvent(EncounterEventType.DeepDungeonSet, territory_id, Vector3.Zero, float.MaxValue), lineup.Keys.ToHashSet());
    }

    private static Dictionary<ulong, uint> ReadLineup(ulong your_content_id, uint your_job_id)
    {
        var lineup = Plugin.PartyList
            .Where(m => m.ContentId != 0)
            .ToDictionary(m => (ulong)m.ContentId, m => m.ClassJob.RowId);
        lineup[your_content_id] = your_job_id;
        return lineup;
    }

    private static int CountPartySlots(Span<InstanceContentDeepDungeon.DeepDungeonPartyInfo> party)
    {
        var count = 0;
        foreach (var member in party)
        {
            if (member.EntityId is not (NoEntity or InvalidEntity))
            {
                count++;
            }
        }

        return count;
    }

    private static string ReadPoms(Span<InstanceContentDeepDungeon.DeepDungeonItemInfo> items)
    {
        var poms = new List<(byte, byte)>();
        foreach (var item in items)
        {
            poms.Add((item.ItemId, item.Count));
        }

        return DeepDungeonPoms.Format(poms);
    }

    public static HashSet<uint> PartyJobs(string party)
    {
        return party.Split(EntrySeparator, StringSplitOptions.RemoveEmptyEntries)
            .Select(m => uint.TryParse(m.Split(ValueSeparator).Last(), out var jobId) ? jobId : 0)
            .Where(j => j != 0)
            .ToHashSet();
    }

    private static string Join(Dictionary<ulong, uint> lineup)
    {
        return string.Join(EntrySeparator, lineup.OrderBy(m => m.Key)
                                                 .Select(m => $"{m.Key}{ValueSeparator}{m.Value}"));
    }

    #endregion
}
