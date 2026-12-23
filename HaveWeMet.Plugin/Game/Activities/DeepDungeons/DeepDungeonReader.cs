using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Client.Game.Event;
using FFXIVClientStructs.FFXIV.Client.Game.InstanceContent;

namespace HaveWeMet;

public static unsafe class DeepDungeonReader
{
    #region Fields

    private const char EntrySeparator = ',';
    private const char ValueSeparator = ':';
    private const byte NotLoadedFloor = 0;
    private const uint NoEntity = 0;
    private const uint InvalidEntity = 0xE0000000;

    #endregion

    #region Answers

    public static DeepDungeonFrame? Read(ulong your_content_id, uint your_job_id)
    {
        var territoryId = (uint)Plugin.ClientStateHandler.TerritoryType;
        var currentSet = DeepDungeonSets.Of(territoryId);
        var framework = EventFramework.Instance();
        var director = framework == null ? null : framework->GetInstanceContentDeepDungeon();
        if (your_content_id == 0 || currentSet == null || director == null || director->Floor == NotLoadedFloor)
        {
            return null;
        }

        var lineup = ReadLineup(your_content_id, your_job_id);
        var isPartyLoaded = lineup.Count == CountMembers(director->Party) && lineup.All(m => m.Value != 0);
        return new DeepDungeonFrame(currentSet.Value, your_content_id, Join(lineup), ReadPoms(director->Items), isPartyLoaded, FloorSetFrame(territoryId, lineup), director->Floor);
    }

    private static int CountMembers(ReadOnlySpan<InstanceContentDeepDungeon.DeepDungeonPartyInfo> party)
    {
        var count = 0;
        foreach (var member in party)
        {
            count += member.EntityId == NoEntity || member.EntityId == InvalidEntity ? 0 : 1;
        }

        return count;
    }

    private static FieldOpFrame FloorSetFrame(uint territory_id, Dictionary<ulong, uint> lineup)
    {
        return new(new FieldOpEvent(EncounterEventType.DeepDungeonSet, territory_id, Vector3.Zero, float.MaxValue), lineup.Keys.ToHashSet());
    }

    private static Dictionary<ulong, uint> ReadLineup(ulong your_content_id, uint your_job_id)
    {
        var lineup = Plugin.PartyList.Where(m => m.ContentId != 0)
                                     .ToDictionary(m => (ulong)m.ContentId, m => m.ClassJob.RowId);
        lineup[your_content_id] = your_job_id;
        return lineup;
    }

    private static string ReadPoms(Span<InstanceContentDeepDungeon.DeepDungeonItemInfo> items)
    {
        var poms = new List<(byte, byte)>();
        foreach (var pomander in items)
        {
            poms.Add((pomander.ItemId, pomander.Count));
        }

        return DeepDungeonPoms.Format(poms);
    }

    private static string Join(Dictionary<ulong, uint> lineup)
    {
        return string.Join(EntrySeparator, lineup.OrderBy(m => m.Key)
                                                 .Select(m => $"{m.Key}{ValueSeparator}{m.Value}"));
    }

    public static HashSet<uint> PartyJobs(string party)
    {
        return party.Split(EntrySeparator, StringSplitOptions.RemoveEmptyEntries).Select(m => uint.TryParse(m.Split(ValueSeparator).Last(), out var jobId) ? jobId : 0)
                                                                                 .Where(j => j != 0)
                                                                                 .ToHashSet();
    }

    #endregion
}

public sealed record DeepDungeonFrame(DeepDungeonSet Set, ulong YourContentId, string Party, string Poms, bool IsPartyLoaded, FieldOpFrame FloorSet, int Floor);
