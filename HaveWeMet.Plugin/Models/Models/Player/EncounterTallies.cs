using System;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public readonly record struct SeenTally(int Count, long LastSeen);

public class EncounterTallies
{
    #region Properties

    public Dictionary<uint, SeenTally> Jobs { get; } = [];

    public Dictionary<uint, SeenTally> DutyTypes { get; } = [];

    public Dictionary<uint, SeenTally> FieldOpJobs { get; } = [];

    public Dictionary<uint, SeenTally> PasserbyJobs { get; } = [];

    public Dictionary<uint, SeenTally> JobsForIcons
    {
        get
        {
            if (this.Jobs.Values.Any(t => t.Count > 0))
            {
                return this.Jobs;
            }

            if (this.FieldOpJobs.Values.Any(t => t.Count > 0))
            {
                return this.FieldOpJobs;
            }

            return this.PasserbyJobs;
        }
    }

    #endregion

    #region Methods

    public static void Add(Dictionary<uint, SeenTally> tallies, uint key, int count, long last_seen)
    {
        var existing = tallies.GetValueOrDefault(key);
        tallies[key] = new SeenTally(existing.Count + count, Math.Max(existing.LastSeen, last_seen));
    }

    public static IEnumerable<uint> ByMostSeen(Dictionary<uint, SeenTally> tallies)
    {
        return tallies
        .OrderByDescending(entry => entry.Value.Count)
        .ThenByDescending(entry => entry.Value.LastSeen)
        .Select(entry => entry.Key);
    }

    public static IEnumerable<uint> ByMostRecent(Dictionary<uint, SeenTally> tallies)
    {
        return tallies
        .OrderByDescending(entry => entry.Value.LastSeen)
        .Select(entry => entry.Key);
    }

    #endregion
}
