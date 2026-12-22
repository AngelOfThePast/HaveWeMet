using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public readonly record struct RepeatMeetings(int PlayerId, uint TerritoryId, int Count, bool IsAcrossDuties = false);

public static class FarmParties
{
    #region Fields

    private const long CacheMs = 10000;
    private const long LongestClearMs = 60 * 60 * 1000;
    private const int FewestRuns = 2;
    private const long AnyTreasureDungeon = 0;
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
            .SelectMany(r => RepeatsIn(r.Key.PlayerId, r.Key.Farm, r.Select(e => e.EncounterId)
                                                                    .ToHashSet()))
            .Where(r => r.Count > 0)
            .ToList();
        var repeatsByPlayer = repeats.GroupBy(r => r.PlayerId)
                                     .ToDictionary(g => g.Key, g => g.Sum(r => r.Count));
        return new FarmIndex(farmsByRun, repeats, repeatsByPlayer);
    }

    private static List<RepeatMeetings> RepeatsIn(int player_id, FarmParty farm, HashSet<int> joined_ids)
    {
        var runsByDuty = farm.Runs.Where(r => joined_ids.Contains(r.EncounterId))
                                  .GroupBy(r => r.TerritoryId)
                                  .ToList();
        var repeats = runsByDuty.Select(g => new RepeatMeetings(player_id, g.Key, g.Count() - 1))
                                .ToList();
        repeats.Add(new RepeatMeetings(player_id, farm.TerritoryId, runsByDuty.Count - 1, IsAcrossDuties: true));
        return repeats;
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
        var isFarmRun = (duty.cleared != 0 ||
                         IsTreasureDungeon(duty)) &&
                        duty.leader_id != 0 &&
                        duty.ended - duty.created < LongestClearMs;
        return isFarmRun ? new GroupKey(DutyKeyOf(duty), duty.leader_id, string.Empty) : null;
    }

    private static GroupKey SamePartyKey(FarmRunRow duty)
    {
        var party = string.Join(PlayerSeparator, duty.party.Split(PlayerSeparator).Order());
        return new GroupKey(DutyKeyOf(duty), 0, party);
    }

    private static long DutyKeyOf(FarmRunRow duty)
    {
        return IsTreasureDungeon(duty) ? AnyTreasureDungeon : duty.territory_type_id;
    }

    private static bool IsTreasureDungeon(FarmRunRow duty)
    {
        return DutyCategories.Of((uint)duty.territory_type_id) == DutyCategory.TreasureDungeon;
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

    private readonly record struct GroupKey(long DutyKey, long LeaderId, string Party);

    #endregion
}
