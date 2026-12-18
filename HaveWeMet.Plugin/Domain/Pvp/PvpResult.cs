using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace HaveWeMet;

public sealed record PvpResult(PvpMode Mode, int WinningTeam, Dictionary<int, int> TeamScores, List<PvpResultRow> Rows);

public sealed record PvpResultRow(string Name, uint WorldId, uint JobId, int Team, int Kills, int Deaths, int Assists, int DamageDealt, int DamageTaken, int HpRestored, int Objective, int? DamageToOther);

public readonly record struct PvpScore(int Kills, int Deaths, int Assists)
{
    #region Fields

    private const string AverageFormat = "0.0";

    #endregion

    #region Methods

    public override string ToString()
    {
        return $"{this.Kills} / {this.Deaths} / {this.Assists}";
    }

    public static string? AverageText(IReadOnlyCollection<PvpScore> scores)
    {
        if (scores.Count == 0)
        {
            return null;
        }

        var total = scores.Aggregate((left, right) => left + right);
        return $"{Average(total.Kills, scores.Count)} / {Average(total.Deaths, scores.Count)} / {Average(total.Assists, scores.Count)}";
    }

    private static string Average(int total, int count)
    {
        return ((double)total / count).ToString(AverageFormat, CultureInfo.CurrentCulture);
    }

    public static PvpScore operator +(PvpScore left, PvpScore right)
    {
        return new(left.Kills + right.Kills, left.Deaths + right.Deaths, left.Assists + right.Assists);
    }

    #endregion
}
public readonly record struct PvpStatistics(int DamageDealt, int DamageTaken, int HpRestored, int? Objective, int? DamageToOther);

public enum PvpPlacing
{
    First,
    Second,
    Third,
    Draw,
}

public readonly record struct PvpMatchResult(PvpPlacing? Placing, PvpScore? Score, bool OnYourTeam);
