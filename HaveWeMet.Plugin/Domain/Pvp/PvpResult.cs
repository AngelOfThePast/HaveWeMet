using System.Collections.Generic;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public sealed record PvpResult(PvpMode Mode, int YourTeam, int WinningTeam, Dictionary<int, int> TeamScores, List<PvpResultRow> Rows);

public sealed record PvpResultRow(string Name, uint WorldId, uint JobId, int Team, int Kills, int Deaths, int Assists, int DamageDealt, int DamageTaken, int HpRestored, int Objective);

public readonly record struct PvpScore(int Kills, int Deaths, int Assists)
{
    public override string ToString() => $"{Kills} / {Deaths} / {Assists}";

    public static PvpScore operator +(PvpScore left, PvpScore right) =>
        new(left.Kills + right.Kills, left.Deaths + right.Deaths, left.Assists + right.Assists);
}
public readonly record struct PvpStatistics(int DamageDealt, int DamageTaken, int HpRestored, int? Objective);
