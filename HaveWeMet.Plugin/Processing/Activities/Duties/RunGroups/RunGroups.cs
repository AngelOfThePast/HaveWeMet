using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public static class RunGroups
{
    #region Fields

    private const long CacheMs = 10000;
    private const long LongestClearMs = 60 * 60 * 1000;
    private const int FewestRuns = 2;
    private const long AnyTreasureDungeon = 0;
    private const char PlayerSeparator = ',';

    #endregion

    #region Properties

    private static ExpiringValue<RunGroupIndex> Index { get; } = new(ReadIndex, CacheMs);

    public static IReadOnlyList<RepeatMeetings> AllRepeats => Index.Get().Repeats;

    #endregion

    #region Get

    public static RunGroup? Find(int encounter_id) => Index.Get().ByRun.GetValueOrDefault(encounter_id);

    public static int MeetingId(int encounter_id) => Find(encounter_id)?.Id ?? encounter_id;

    public static int RepeatsWith(int player_id) => Index.Get().RepeatsByPlayer.GetValueOrDefault(player_id);

    public static IReadOnlyDictionary<uint, int> ClassRepeats(Player player) => Index.Get().TallyRepeats.ClassesOf(player);

    public static IReadOnlyDictionary<uint, int> DutyTypeRepeats(Player player) => Index.Get().TallyRepeats.DutyTypesOf(player);

    public static void Forget() => Index.Invalidate();

    public static void Changed(int ended_run_id)
    {
        Index.Invalidate();
        if (Find(ended_run_id) == null)
        {
            return;
        }

        var playersInRun = RepositoryContext.PlayerEncounterRepository.GetPlayersInRuns([ended_run_id]).Select(p => ServiceContext.PlayerDataService.GetPlayer(p.PlayerId))
                                                                                                       .OfType<Player>()
                                                                                                       .Distinct();
        foreach (var playerInRun in playersInRun)
        {
            ServiceContext.PlayerCacheService.PopulateDerivedFields(playerInRun);
        }
    }

    private static RunGroupIndex ReadIndex()
    {
        var duties = RepositoryContext.EncounterRepository.GetDutyRuns().Where(r => LocationTypeExtensions.IsDutyTerritory((uint)r.territory_type_id))
                                                                        .ToList();
        var groupsByRun = duties.GroupBy(r => r.your_content_id)
                                .SelectMany(GroupsIn)
                                .SelectMany(g => g.Runs.Select(r => (r.EncounterId, GroupedRuns: g)))
                                .ToDictionary(e => e.EncounterId, e => e.GroupedRuns);
        var playersInRuns = RepositoryContext.PlayerEncounterRepository.GetPlayersInRuns(groupsByRun.Keys.ToList());
        var repeats = playersInRuns.GroupBy(e => (e.PlayerId, GroupedRuns: groupsByRun[e.EncounterId]), e => e.EncounterId)
                                   .SelectMany(g => RepeatsIn(g.Key.PlayerId, g.Key.GroupedRuns, g.ToHashSet()))
                                   .Where(r => r.Count > 0)
                                   .ToList();
        var repeatsByPlayer = repeats.GroupBy(r => r.PlayerId)
                                     .ToDictionary(g => g.Key, g => g.Sum(r => r.Count));
        return new RunGroupIndex(groupsByRun, repeats, repeatsByPlayer, RunGroupTallyRepeats.Read(duties, playersInRuns, groupsByRun));
    }

    private static List<RepeatMeetings> RepeatsIn(int player_id, RunGroup run_group, HashSet<int> joined_ids)
    {
        var runsByDuty = run_group.Runs.Where(r => joined_ids.Contains(r.EncounterId))
                                       .GroupBy(r => r.TerritoryId)
                                       .ToList();
        var repeats = runsByDuty.Select(g => new RepeatMeetings(player_id, g.Key, g.Count() - 1))
                                .ToList();
        repeats.Add(new RepeatMeetings(player_id, run_group.TerritoryId, runsByDuty.Count - 1, IsAcrossDuties: true));
        return repeats;
    }

    private static List<RunGroup> GroupsIn(IEnumerable<DutyRunDTO> duties)
    {
        var streaks = new List<List<DutyRunDTO>>();
        RunGroupKey? previousKey = null;
        foreach (var duty in duties.OrderBy(d => d.created))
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

        return streaks.Where(s => s.Count >= FewestRuns)
                      .Select(s => new RunGroup(s.Select(ToRun).ToList(), s[0].from_party_finder != 0))
                      .ToList();
    }

    private static RunGroupKey? KeyOf(DutyRunDTO duty)
    {
        if (duty.ended == 0 || IsNeverGrouped((uint)duty.territory_type_id))
        {
            return null;
        }

        return duty.from_party_finder != 0 ? PartyFinderKey(duty) : SamePartyKey(duty);
    }

    private static RunGroupKey? PartyFinderKey(DutyRunDTO duty)
    {
        var isFarmRun = (duty.cleared != 0 || IsTreasureDungeon(duty)) && duty.leader_id != 0 && duty.ended - duty.created < LongestClearMs;
        return isFarmRun ? new RunGroupKey(DutyKeyOf(duty), duty.leader_id, string.Empty) : null;
    }

    private static RunGroupKey SamePartyKey(DutyRunDTO duty)
    {
        var party = string.Join(PlayerSeparator, duty.party.Split(PlayerSeparator).Order());
        return new RunGroupKey(DutyKeyOf(duty), 0, party);
    }

    private static long DutyKeyOf(DutyRunDTO duty) => IsTreasureDungeon(duty) ? AnyTreasureDungeon : duty.territory_type_id;

    private static bool IsTreasureDungeon(DutyRunDTO duty) => DutyCategories.Of((uint)duty.territory_type_id) == DutyCategory.TreasureDungeon;

    private static bool IsNeverGrouped(uint territory_id)
    {
        return DutyCategories.Of(territory_id) == DutyCategory.PvP || DeepDungeonSets.IsSet(territory_id) || DutyCategories.IsFieldOp(territory_id);
    }

    private static GroupedRun ToRun(DutyRunDTO duty) => new(duty.id, (uint)duty.territory_type_id, duty.created, duty.ended, duty.cleared != 0);

    #endregion

    #region Nested Classes

    private sealed record RunGroupIndex(Dictionary<int, RunGroup> ByRun, List<RepeatMeetings> Repeats, Dictionary<int, int> RepeatsByPlayer, RunGroupTallyRepeats TallyRepeats);

    private readonly record struct RunGroupKey(long DutyKey, long LeaderId, string Party);

    #endregion
}

public readonly record struct RepeatMeetings(int PlayerId, uint TerritoryId, int Count, bool IsAcrossDuties = false);
