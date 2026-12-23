using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace HaveWeMet;

public static class HuntRoute
{
    #region Answers

    public static List<RouteLeg> Legs(IEnumerable<HuntTrainMark> marks, IEnumerable<HuntTeleport> arrivals)
    {
        var stops = Stops(marks, arrivals);
        return stops.Zip(stops.Skip(1))
                    .Select(p => LegBetween(p.First, p.Second))
                    .OfType<RouteLeg>()
                    .ToList();
    }

    public static Dictionary<HuntTrainMark, HuntTeleport> TeleportsFrom(IReadOnlyList<HuntTrainMark> marks, IReadOnlyList<HuntTeleport> arrivals)
    {
        var teleports = new Dictionary<HuntTrainMark, HuntTeleport>();
        foreach (var (mark, index) in marks.Select((m, i) => (m, i)))
        {
            var nextMarkAt = index + 1 < marks.Count ? marks[index + 1].Started : long.MaxValue;
            var nextArrivals = arrivals.Where(a => a.Landed >= mark.Started && a.Landed < nextMarkAt)
                                       .OrderBy(a => a.Landed)
                                       .ToList();
            if (nextArrivals.Count > 0 && !nextArrivals[0].ByGate)
            {
                teleports[mark] = nextArrivals[0];
            }
        }

        return teleports;
    }

    public static List<uint> Zones(IReadOnlyList<HuntTrainMark> marks, IEnumerable<HuntTeleport> arrivals, IReadOnlyList<RouteLeg> legs)
    {
        var shown = marks.Select(m => m.TerritoryId)
                         .Concat(legs.Select(l => l.TerritoryId))
                         .ToHashSet();
        return Stops(marks, arrivals).Select(s => s.TerritoryId)
                                     .Distinct()
                                     .Where(shown.Contains)
                                     .ToList();
    }

    private static List<Stop> Stops(IEnumerable<HuntTrainMark> marks, IEnumerable<HuntTeleport> arrivals)
    {
        return marks.Select(m => new Stop(m.TerritoryId, new Vector2(m.X, m.Z), m.Started, StopKind.Mark))
                    .Concat(arrivals.Select(a => new Stop(a.TerritoryId, new Vector2(a.X, a.Z), a.Landed, a.ByGate ? StopKind.Gate : StopKind.Teleport, EntranceOf(a))))
                    .OrderBy(s => s.At)
                    .ToList();
    }

    private static Vector2? EntranceOf(HuntTeleport arrival)
    {
        var hasEntrance = arrival.ByGate && arrival.FromX != null && arrival.FromZ != null;
        return hasEntrance ? new Vector2(arrival.FromX!.Value, arrival.FromZ!.Value) : null;
    }

    private static RouteLeg? LegBetween(Stop from, Stop to)
    {
        if (to.Kind == StopKind.Teleport)
        {
            return null;
        }

        var wayOut = from.Kind == StopKind.Teleport ? Aetherytes.WayOut(from.TerritoryId, from.Position) : null;
        if (from.TerritoryId == to.TerritoryId)
        {
            return new RouteLeg(from.TerritoryId, from.Position, to.Entrance ?? to.Position, to.Entrance == null ? null : to.TerritoryId, wayOut);
        }

        var gate = to.Kind == StopKind.Gate ? Aetherytes.GateTo(from.TerritoryId, to.TerritoryId, from.Position) : null;
        return gate == null ? null : new RouteLeg(from.TerritoryId, from.Position, to.Entrance ?? gate.Value, to.TerritoryId, wayOut);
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

public readonly record struct RouteLeg(uint TerritoryId, Vector2 From, Vector2 To, uint? LeavesFor = null, Vector2? Via = null)
{
    #region Properties

    public List<Vector2> Points => this.Via == null ? [this.From, this.To] : [this.From, this.Via.Value, this.To];

    #endregion
}
