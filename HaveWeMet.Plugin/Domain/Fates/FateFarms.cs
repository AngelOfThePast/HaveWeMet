using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public sealed record FateTally(uint FateId, uint TerritoryId, float X, float Z, int Beaten);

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

    public static List<FateTally> Tallies(int encounterId) => MarksOf(encounterId)
        .Where(mark => mark.IsBeaten)
        .GroupBy(mark => (mark.FateId, mark.TerritoryId))
        .Select(group => new FateTally(group.Key.FateId, group.Key.TerritoryId, group.Last().X, group.Last().Z, group.Count()))
        .ToList();

    public static string ZoneNames(int encounterId) =>
        string.Join(ZoneSeparator, ZonesOf(encounterId).Select(territoryId => ZoneVisitNames.Name(territoryId, null)));

    public static string Summary(int encounterId)
    {
        var beaten = Beaten(encounterId);
        var zones = ZonesOf(encounterId);
        var place = zones.Count == 1 ? ZoneVisitNames.Name(zones[0], null) : $"{zones.Count} zones";
        return $"{beaten} beaten, {place}";
    }

    public static int Beaten(int encounterId) => MarksOf(encounterId).Count(mark => mark.IsBeaten);

    public static int BeatenWith(int encounterId, int playerId) =>
        MarksOf(encounterId).Count(mark => mark.IsBeaten && mark.PlayerIds.Contains((uint)playerId));

    private static List<uint> ZonesOf(int encounterId) => MarksOf(encounterId).Select(mark => mark.TerritoryId).Distinct().ToList();

    private static IEnumerable<FateMark> MarksOf(int encounterId) =>
        (MarksByFarm ??= RepositoryContext.FateRepository.GetAllMarks())[encounterId];

    #endregion
}
