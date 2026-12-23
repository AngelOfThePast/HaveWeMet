using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public static class FateFarms
{
    #region Fields

    private const string Separator = ", ";
    private static volatile ILookup<int, FateMark>? MarksByFarm;

    #endregion

    #region Properties

    public static int Version { get; private set; }

    #endregion

    #region Update

    public static void Changed()
    {
        MarksByFarm = null;
        Version++;
    }

    #endregion

    #region Answers

    public static List<FateTally> Tallies(int encounter_id)
    {
        return MarksOf(encounter_id).GroupBy(m => (m.FateId, m.TerritoryId), (k, m) => ToTally(k.FateId, k.TerritoryId, m.ToList()))
                                    .ToList();
    }

    private static FateTally ToTally(uint fate_id, uint territory_id, List<FateMark> marks)
    {
        var beaten = marks.Count(m => m.IsBeaten);
        return new FateTally(fate_id, territory_id, marks[^1].X, marks[^1].Z, beaten, marks.Count - beaten);
    }

    public static string ZoneNames(int encounter_id)
    {
        return string.Join(Separator, ZonesOf(encounter_id).Select(t => ZoneVisitNames.Name(t, null)));
    }

    public static string Summary(int encounter_id)
    {
        var beaten = Beaten(encounter_id);
        var failed = MarksOf(encounter_id).Count() - beaten;
        var zones = ZonesOf(encounter_id);
        var parts = new List<string>();
        if (beaten > 0)
        {
            parts.Add(string.Format(Language.FatesBeatenCount, beaten));
        }

        if (failed > 0)
        {
            parts.Add(string.Format(Language.FatesFailedCount, failed));
        }

        parts.Add(zones.Count == 1 ? ZoneVisitNames.Name(zones[0], null) : string.Format(Language.FateZonesCount, zones.Count));
        return string.Join(Separator, parts);
    }

    public static int Beaten(int encounter_id)
    {
        return MarksOf(encounter_id).Count(m => m.IsBeaten);
    }

    public static int BeatenWith(int encounter_id, int player_id)
    {
        return MarksOf(encounter_id).Count(m => m.IsBeaten && m.PlayerIds.Contains((uint)player_id));
    }

    private static List<uint> ZonesOf(int encounter_id)
    {
        return MarksOf(encounter_id).Select(m => m.TerritoryId)
                                    .Distinct()
                                    .ToList();
    }

    private static IEnumerable<FateMark> MarksOf(int encounter_id) => (MarksByFarm ??= RepositoryContext.FateRepository.GetAllMarks())[encounter_id];

    #endregion
}

public sealed record FateTally(uint FateId, uint TerritoryId, float X, float Z, int Beaten, int Failed)
{
    #region Properties

    public int Attempts => this.Beaten + this.Failed;

    #endregion
}
