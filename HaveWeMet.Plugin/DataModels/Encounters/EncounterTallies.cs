using System;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public class EncounterTallies
{
    #region Properties

    public Dictionary<uint, SeenTally> Jobs { get; } = [];

    public Dictionary<uint, SeenTally> DutyTypes { get; } = [];

    public Dictionary<uint, SeenTally> FieldOpJobs { get; } = [];

    public Dictionary<uint, SeenTally> PasserbyJobs { get; } = [];

    public Dictionary<uint, SeenTally> JobsForIcons => new[] { this.Jobs, this.FieldOpJobs }.FirstOrDefault(HasAny) ?? this.PasserbyJobs;

    #endregion

    #region Add

    public static void Add(Dictionary<uint, SeenTally> tallies, uint key, int count, long last_seen)
    {
        var existing = tallies.GetValueOrDefault(key);
        tallies[key] = new SeenTally(existing.Count + count, Math.Max(existing.LastSeen, last_seen));
    }

    #endregion

    #region Answers

    private static bool HasAny(Dictionary<uint, SeenTally> tallies)
    {
        return tallies.Values.Any(t => t.Count > 0);
    }

    public static IEnumerable<uint> ByMostSeen(Dictionary<uint, SeenTally> tallies, IReadOnlyDictionary<uint, int> repeats)
    {
        return tallies.OrderByDescending(t => t.Value.Count - repeats.GetValueOrDefault(t.Key))
                      .ThenByDescending(t => t.Value.LastSeen)
                      .Select(t => t.Key);
    }

    public static IEnumerable<uint> ByMostRecent(Dictionary<uint, SeenTally> tallies)
    {
        return tallies.OrderByDescending(t => t.Value.LastSeen)
                      .Select(t => t.Key);
    }

    #endregion

}

public readonly record struct SeenTally(int Count, long LastSeen);
