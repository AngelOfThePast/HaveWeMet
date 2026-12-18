using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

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

    public static FarmParty? Find(int encounter_id)
    {
        return Index.Get().ByRun.GetValueOrDefault(encounter_id);
    }

    public static int MeetingId(int encounter_id)
    {
        return Find(encounter_id)?.Id ?? encounter_id;
    }

    public static int RepeatsWith(int player_id)
    {
        return Index.Get().RepeatsByPlayer.GetValueOrDefault(player_id);
    }

    private static FarmIndex ReadIndex()
    {
        var farmsByRun = ReadFarms();
        var repeats = RepositoryContext.PlayerEncounterRepository.GetPlayersInRuns(farmsByRun.Keys.ToList())
            .GroupBy(e => (e.PlayerId, Farm: farmsByRun[e.EncounterId]))
            .Select(r => new RepeatMeetings(r.Key.PlayerId, r.Key.Farm.TerritoryId, r.Count() - 1))
            .Where(r => r.Count > 0)
            .ToList();
        var repeatsByPlayer = repeats.GroupBy(r => r.PlayerId)
                                     .ToDictionary(g => g.Key, g => g.Sum(r => r.Count));
        return new FarmIndex(farmsByRun, repeats, repeatsByPlayer);
    }

    private static Dictionary<int, FarmParty> ReadFarms()
    {
        return RepositoryContext.EncounterRepository.GetFarmRunRows()
            .Where(r => LocationTypeExtension.IsDutyTerritory((uint)r.territory_type_id))
            .GroupBy(r => r.your_content_id)
            .SelectMany(FarmsIn)
            .SelectMany(f => f.Runs.Select(r => (r.EncounterId, Farm: f)))
            .ToDictionary(e => e.EncounterId, e => e.Farm);
    }

    private static List<FarmParty> FarmsIn(IEnumerable<FarmRunRow> duties)
    {
        var streaks = new List<List<FarmRunRow>>();
        GroupKey? previousKey = null;
        foreach (var duty in duties.OrderBy(d => d.created))
        {
            var key = KeyOf(duty);
            if (key != null &&
                key == previousKey)
            {
                streaks[^1].Add(duty);
            }
            else
            {
                streaks.Add([duty]);
            }

            previousKey = key;
        }

        return streaks.Where(s => s.Count >= FewestRuns)
                      .Select(s => new FarmParty(s.Select(ToRun)
                                                  .ToList(), s[0].from_party_finder != 0))
                      .ToList();
    }

    private static GroupKey? KeyOf(FarmRunRow duty)
    {
        if (duty.ended == 0 ||
            IsNeverGrouped((uint)duty.territory_type_id))
        {
            return null;
        }

        return duty.from_party_finder != 0 ? PartyFinderKey(duty) : SamePartyKey(duty);
    }

    private static GroupKey? PartyFinderKey(FarmRunRow duty)
    {
        var isFarmClear = duty.cleared != 0 &&
                          duty.leader_id != 0 &&
                          duty.ended - duty.created < LongestClearMs;
        return isFarmClear ? new GroupKey(duty.territory_type_id, duty.leader_id, string.Empty) : null;
    }

    private static GroupKey SamePartyKey(FarmRunRow duty)
    {
        var party = string.Join(PlayerSeparator, duty.party.Split(PlayerSeparator).Order());
        return new GroupKey(duty.territory_type_id, 0, party);
    }

    private static bool IsNeverGrouped(uint territory_id)
    {
        return PvpModes.Of(territory_id) != null ||
               DeepDungeonSets.IsSet(territory_id) ||
               DutyCategories.IsFieldOp(territory_id);
    }

    private static FarmRun ToRun(FarmRunRow duty)
    {
        return new(duty.id, (uint)duty.territory_type_id, duty.created, duty.ended, duty.cleared != 0);
    }

    #endregion

    #region Nested Classes

    private sealed record FarmIndex(Dictionary<int, FarmParty> ByRun, List<RepeatMeetings> Repeats, Dictionary<int, int> RepeatsByPlayer);

    private readonly record struct GroupKey(long TerritoryId, long LeaderId, string Party);

    #endregion
}
