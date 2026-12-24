using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

// A run group is one meeting per class someone played in it, and one for its duty type. These are the runs beyond that, to take off the saved counts.
public sealed class RunGroupTallyRepeats
{
    #region Properties

    private static Dictionary<uint, int> None { get; } = [];

    private Dictionary<int, RepeatCounts> ByPlayer { get; }

    private Dictionary<ulong, RepeatCounts> ByCharacter { get; }

    #endregion

    #region Constructors

    private RunGroupTallyRepeats(Dictionary<int, RepeatCounts> by_player, Dictionary<ulong, RepeatCounts> by_character)
    {
        this.ByPlayer = by_player;
        this.ByCharacter = by_character;
    }

    #endregion

    #region Loading

    public static RunGroupTallyRepeats Read(List<DutyRunDTO> duties, List<(int EncounterId, int PlayerId, uint JobId)> players_in_runs, Dictionary<int, RunGroup> groups_by_run)
    {
        var playerRuns = players_in_runs.Select(p => new JoinedRun<int>(p.PlayerId, groups_by_run[p.EncounterId], [p.JobId]));
        var yourRuns = duties.Where(d => d.your_content_id != null && groups_by_run.ContainsKey(d.id))
                             .Select(d => new JoinedRun<ulong>((ulong)d.your_content_id!.Value, groups_by_run[d.id], IdListFormat.Parse(d.your_jobs)));
        return new RunGroupTallyRepeats(CountByOwner(playerRuns), CountByOwner(yourRuns));
    }

    private static Dictionary<T, RepeatCounts> CountByOwner<T>(IEnumerable<JoinedRun<T>> joined_runs) where T : notnull
    {
        return joined_runs.GroupBy(r => r.Owner)
                          .ToDictionary(g => g.Key, g => CountRepeats(g.GroupBy(r => r.Group.Id)
                                                                      .Select(m => m.ToList())
                                                                      .ToList()));
    }

    private static RepeatCounts CountRepeats<T>(List<List<JoinedRun<T>>> meetings)
    {
        var classes = meetings.SelectMany(m => m.SelectMany(r => r.JobIds)
                                                .GroupBy(JobRoleLookup.ResolveJob));
        var dutyTypes = meetings.Select(m => (DutyTypeId: DefaultTagCatalog.DutyTypeId(m[0].Group.TerritoryId), Repeats: m.Count - 1))
                                .Where(m => m.DutyTypeId != null);
        return new RepeatCounts(
            classes.GroupBy(c => c.Key, c => c.Count() - 1)
                   .ToDictionary(g => g.Key, g => g.Sum()),
            dutyTypes.GroupBy(d => d.DutyTypeId!.Value, d => d.Repeats)
                     .ToDictionary(g => g.Key, g => g.Sum()));
    }

    #endregion

    #region Answers

    public IReadOnlyDictionary<uint, int> ClassesOf(Player player) => this.Of(player)?.Classes ?? None;

    public IReadOnlyDictionary<uint, int> DutyTypesOf(Player player) => this.Of(player)?.DutyTypes ?? None;

    private RepeatCounts? Of(Player player) => this.ByPlayer.GetValueOrDefault(player.Id) ?? this.ByCharacter.GetValueOrDefault(player.ContentId);

    #endregion

    #region Nested Classes

    private sealed record JoinedRun<T>(T Owner, RunGroup Group, List<uint> JobIds);

    private sealed record RepeatCounts(Dictionary<uint, int> Classes, Dictionary<uint, int> DutyTypes);

    #endregion
}
