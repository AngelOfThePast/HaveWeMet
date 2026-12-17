using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Domain.Common;
using HaveWeMet.Extensions;
using HaveWeMet.Infrastructure;

namespace HaveWeMet.Domain;

public static class FarmParties
{
    private const long CacheMs = 10000;
    private const long LongestClearMs = 60 * 60 * 1000;
    private const int FewestRuns = 2;
    private const char PlayerSeparator = ',';

    private static readonly ExpiringValue<Dictionary<int, FarmParty>> FarmsByRun = new(ReadFarms, CacheMs);

    private readonly record struct GroupKey(long TerritoryId, long LeaderId, string Party);

    public static FarmParty? Find(int encounterId) => FarmsByRun.Get().GetValueOrDefault(encounterId);

    private static Dictionary<int, FarmParty> ReadFarms() =>
        RepositoryContext.EncounterRepository.GetFarmRunRows()
            .Where(row => LocationTypeExtension.IsDutyTerritory((uint)row.territory_type_id))
            .GroupBy(row => row.your_content_id)
            .SelectMany(FarmsIn)
            .SelectMany(farm => farm.Runs.Select(run => (run.EncounterId, Farm: farm)))
            .ToDictionary(entry => entry.EncounterId, entry => entry.Farm);

    private static List<FarmParty> FarmsIn(IEnumerable<FarmRunRow> duties)
    {
        var streaks = new List<List<FarmRunRow>>();
        GroupKey? previousKey = null;
        foreach (var duty in duties.OrderBy(duty => duty.created))
        {
            var key = KeyOf(duty);
            if (key != null && key == previousKey)
                streaks[^1].Add(duty);
            else
                streaks.Add([duty]);

            previousKey = key;
        }

        return streaks.Where(streak => streak.Count >= FewestRuns)
            .Select(streak => new FarmParty(streak.Select(ToRun).ToList(), streak[0].from_party_finder != 0))
            .ToList();
    }

    private static GroupKey? KeyOf(FarmRunRow duty)
    {
        if (duty.ended == 0)
            return null;

        return duty.from_party_finder != 0 ? PartyFinderKey(duty) : SamePartyKey(duty);
    }

    private static GroupKey? PartyFinderKey(FarmRunRow duty)
    {
        var isFarmClear = duty.cleared != 0 && duty.leader_id != 0 && duty.ended - duty.created < LongestClearMs;
        return isFarmClear ? new GroupKey(duty.territory_type_id, duty.leader_id, string.Empty) : null;
    }

    private static GroupKey? SamePartyKey(FarmRunRow duty)
    {
        if (duty.party.Length == 0 || HasOwnGrouping((uint)duty.territory_type_id))
            return null;

        var party = string.Join(PlayerSeparator, duty.party.Split(PlayerSeparator).Order());
        return new GroupKey(duty.territory_type_id, 0, party);
    }

    private static bool HasOwnGrouping(uint territoryId) =>
        PvpModes.Of(territoryId) != null || DeepDungeonSets.IsSet(territoryId) || DutyCategories.IsFieldOp(territoryId);

    private static FarmRun ToRun(FarmRunRow duty) => new(duty.id, (uint)duty.territory_type_id, duty.created, duty.ended, duty.cleared != 0);
}
