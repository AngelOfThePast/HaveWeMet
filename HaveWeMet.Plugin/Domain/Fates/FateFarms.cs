using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public sealed record FateTally(uint FateId, uint TerritoryId, float X, float Z, int Beaten, int Failed)
{
    #region Properties

    public int Attempts => this.Beaten + this.Failed;

    #endregion
}

public static class FateFarms
{
    #region Fields

    private const string ZoneSeparator = ", ";
    private static volatile ILookup<int, FateMark>? MarksByFarm;

    #endregion

    #region Properties

    public static int Version { get; private set; }

    #endregion

    #region Methods

    public static void Changed()
    {
        MarksByFarm = null;
        Version++;
    }

    public static List<FateTally> Tallies(int encounter_id)
    {
        return MarksOf(encounter_id)
        .GroupBy(m => (m.FateId, m.TerritoryId))
        .Select(g => new FateTally(g.Key.FateId, g.Key.TerritoryId, g.Last()
                                                                     .X, g.Last()
                                                                          .Z, g.Count(m => m.IsBeaten), g.Count(m => !m.IsBeaten)))
        .ToList();
    }

    public static string ZoneNames(int encounter_id)
    {
        return string.Join(ZoneSeparator, ZonesOf(encounter_id).Select(t => ZoneVisitNames.Name(t, null)));
    }

    public static string Summary(int encounter_id)
    {
        var beaten = Beaten(encounter_id);
        var zones = ZonesOf(encounter_id);
        var place = zones.Count == 1 ? ZoneVisitNames.Name(zones[0], null) : $"{zones.Count} zones";
        var failed = MarksOf(encounter_id).Count() - beaten;
        var parts = new List<string>();
        if (beaten > 0)
        {
            parts.Add($"{beaten} beaten");
        }

        if (failed > 0)
        {
            parts.Add($"{failed} failed");
        }

        parts.Add(place);
        return string.Join(", ", parts);
    }

    public static int Beaten(int encounter_id)
    {
        return MarksOf(encounter_id).Count(m => m.IsBeaten);
    }

    public static int BeatenWith(int encounter_id, int player_id)
    {
        return MarksOf(encounter_id).Count(m => m.IsBeaten &&
                                                m.PlayerIds.Contains((uint)player_id));
    }

    private static List<uint> ZonesOf(int encounter_id)
    {
        return MarksOf(encounter_id).Select(m => m.TerritoryId)
                                    .Distinct()
                                    .ToList();
    }

    private static IEnumerable<FateMark> MarksOf(int encounter_id)
    {
        return (MarksByFarm ??= RepositoryContext.FateRepository.GetAllMarks())[encounter_id];
    }

    #endregion
}
