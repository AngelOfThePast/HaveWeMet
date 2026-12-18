using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace HaveWeMet;

public readonly record struct RouteLeg(uint TerritoryId, Vector2 From, Vector2 To, uint? LeavesFor = null, Vector2? Via = null)
{
    #region Properties

    public List<Vector2> Points => this.Via is { } via ? [this.From, via, this.To] : [this.From, this.To];

    #endregion
}

public static class HuntRoute
{
    #region Methods

    public static List<RouteLeg> Legs(IEnumerable<HuntTrainMark> marks, IEnumerable<HuntTeleport> arrivals)
    {
        var stops = Stops(marks, arrivals);
        return stops.Zip(stops.Skip(1)).Select(pair => LegBetween(pair.First, pair.Second)).OfType<RouteLeg>().ToList();
    }

    public static Dictionary<HuntTrainMark, HuntTeleport> TeleportsFrom(IReadOnlyList<HuntTrainMark> marks, IReadOnlyList<HuntTeleport> arrivals)
    {
        var teleports = new Dictionary<HuntTrainMark, HuntTeleport>();
        foreach (var (mark, index) in marks.Select((mark, index) => (mark, index)))
        {
            var nextMarkAt = index + 1 < marks.Count ? marks[index + 1].Started : long.MaxValue;
            var next = arrivals.Where(arrival => arrival.Landed >= mark.Started && arrival.Landed < nextMarkAt).OrderBy(arrival => arrival.Landed).Take(1).ToList();
            if (next is [{ ByGate: false } teleport])
            {
                teleports[mark] = teleport;
            }
        }

        return teleports;
    }

    public static List<uint> Zones(IReadOnlyList<HuntTrainMark> marks, IEnumerable<HuntTeleport> arrivals, IReadOnlyList<RouteLeg> legs)
    {
        var shown = marks.Select(mark => mark.TerritoryId).Concat(legs.Select(leg => leg.TerritoryId)).ToHashSet();
        return Stops(marks, arrivals).Select(stop => stop.TerritoryId).Distinct().Where(shown.Contains).ToList();
    }

    private static List<Stop> Stops(IEnumerable<HuntTrainMark> marks, IEnumerable<HuntTeleport> arrivals)
    {
        return marks.Select(mark => new Stop(mark.TerritoryId, new Vector2(mark.X, mark.Z), mark.Started, StopKind.Mark))
            .Concat(arrivals.Select(arrival => new Stop(arrival.TerritoryId, new Vector2(arrival.X, arrival.Z), arrival.Landed, arrival.ByGate ? StopKind.Gate : StopKind.Teleport, EntranceOf(arrival))))
            .OrderBy(stop => stop.At)
            .ToList();
    }

    private static Vector2? EntranceOf(HuntTeleport arrival)
    {
        return arrival is { ByGate: true, FromX: { } x, FromZ: { } z } ? new Vector2(x, z) : null;
    }

    private static Vector2? WayOut(Stop from)
    {
        return from.Kind == StopKind.Teleport ? Aetherytes.WayOut(from.TerritoryId, from.Position) : null;
    }

    private static RouteLeg? LegBetween(Stop from, Stop to)
    {
        if (to.Kind == StopKind.Teleport)
        {
            return null;
        }

        if (from.TerritoryId == to.TerritoryId)
        {
            return new RouteLeg(from.TerritoryId, from.Position, to.Entrance ?? to.Position, to.Entrance == null ? null : to.TerritoryId, WayOut(from));
        }

        return to.Kind == StopKind.Gate && Aetherytes.GateTo(from.TerritoryId, to.TerritoryId, from.Position) is { } gate
            ? new RouteLeg(from.TerritoryId, from.Position, to.Entrance ?? gate, to.TerritoryId, WayOut(from))
            : null;
    }

    #endregion

    #region Nested Classes

    private enum StopKind
    {
        Mark,
        Teleport,
        Gate,
    }

    private readonly record struct Stop(uint TerritoryId, Vector2 Position, long At, StopKind Kind, Vector2? Entrance = null);

    #endregion
}
