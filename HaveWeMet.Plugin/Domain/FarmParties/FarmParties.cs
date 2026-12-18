using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Domain.Common;
using HaveWeMet.Extensions;
using HaveWeMet.Infrastructure;

namespace HaveWeMet.Domain;

public readonly record struct RepeatMeetings(int PlayerId, uint TerritoryId, int Count);

public static class FarmParties
{
    #region Fields

    private const long CacheMs = 10000;
    private const long LongestClearMs = 60 * 60 * 1000;
    private const int FewestRuns = 2;
    private const char PlayerSeparator = ',';
    private static readonly ExpiringValue<FarmIndex> Index = new(ReadIndex, CacheMs);

    #endregion

    #region Properties

    public static IReadOnlyList<RepeatMeetings> AllRepeats => Index.Get().Repeats;

    #endregion

    #region Methods

    public static FarmParty? Find(int encounterId) => Index.Get().ByRun.GetValueOrDefault(encounterId);

    public static int MeetingId(int encounterId) => Find(encounterId)?.Id ?? encounterId;

    public static int RepeatsWith(int playerId) => Index.Get().RepeatsByPlayer.GetValueOrDefault(playerId);

    private static FarmIndex ReadIndex()
    {
        var farmsByRun = ReadFarms();
        var repeats = RepositoryContext.PlayerEncounterRepository.GetPlayersInRuns(farmsByRun.Keys.ToList())
            .GroupBy(entry => (entry.PlayerId, Farm: farmsByRun[entry.EncounterId]))
            .Select(runs => new RepeatMeetings(runs.Key.PlayerId, runs.Key.Farm.TerritoryId, runs.Count() - 1))
            .Where(repeat => repeat.Count > 0)
            .ToList();
        var repeatsByPlayer = repeats.GroupBy(repeat => repeat.PlayerId).ToDictionary(group => group.Key, group => group.Sum(repeat => repeat.Count));
        return new FarmIndex(farmsByRun, repeats, repeatsByPlayer);
    }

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
            {
                streaks[^1].Add(duty);
            }
            else
            {
                streaks.Add([duty]);
            }

            previousKey = key;
        }

        return streaks.Where(streak => streak.Count >= FewestRuns)
            .Select(streak => new FarmParty(streak.Select(ToRun).ToList(), streak[0].from_party_finder != 0))
            .ToList();
    }

    private static GroupKey? KeyOf(FarmRunRow duty)
    {
        if (duty.ended == 0 || IsNeverGrouped((uint)duty.territory_type_id))
        {
            return null;
        }

        return duty.from_party_finder != 0 ? PartyFinderKey(duty) : SamePartyKey(duty);
    }

    private static GroupKey? PartyFinderKey(FarmRunRow duty)
    {
        var isFarmClear = duty.cleared != 0 && duty.leader_id != 0 && duty.ended - duty.created < LongestClearMs;
        return isFarmClear ? new GroupKey(duty.territory_type_id, duty.leader_id, string.Empty) : null;
    }

    private static GroupKey SamePartyKey(FarmRunRow duty)
    {
        var party = string.Join(PlayerSeparator, duty.party.Split(PlayerSeparator).Order());
        return new GroupKey(duty.territory_type_id, 0, party);
    }

    private static bool IsNeverGrouped(uint territoryId) =>
        PvpModes.Of(territoryId) != null || DeepDungeonSets.IsSet(territoryId) || DutyCategories.IsFieldOp(territoryId);

    private static FarmRun ToRun(FarmRunRow duty) => new(duty.id, (uint)duty.territory_type_id, duty.created, duty.ended, duty.cleared != 0);

    #endregion

    #region Nested Classes

    private sealed record FarmIndex(Dictionary<int, FarmParty> ByRun, List<RepeatMeetings> Repeats, Dictionary<int, int> RepeatsByPlayer);

    private readonly record struct GroupKey(long TerritoryId, long LeaderId, string Party);

    #endregion
}
