using System.Globalization;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public static class PvpTeams
{
    #region Fields

    public const int ProgressScale = 10;
    public const int Falcons = 1;
    private const uint FirstGrandCompanyIcon = 60567;
    private const int FirstTeam = 1;
    private const int SecondTeam = 2;
    private const string ProgressFormat = "0.0'%'";

    #endregion

    #region Answers

    public static string Name(PvpMode mode, int team)
    {
        var teamName = (mode, team) switch
        {
            (PvpMode.Frontline, _) => GrandCompanyName(team),
            (PvpMode.CrystallineConflict, FirstTeam) => Language.Astra,
            (PvpMode.CrystallineConflict, SecondTeam) => Language.Umbra,
            (PvpMode.RivalWings, FirstTeam) => Language.Falcons,
            (PvpMode.RivalWings, SecondTeam) => Language.Ravens,
            _ => string.Empty,
        };
        return string.IsNullOrEmpty(teamName) ? string.Format(Language.NumberedTeam, team) : teamName;
    }

    public static uint? Icon(PvpMode mode, int team)
    {
        return mode == PvpMode.Frontline ? FirstGrandCompanyIcon + (uint)(team - FirstTeam) : null;
    }

    public static string ScoreText(PvpMode mode, int score)
    {
        return mode == PvpMode.CrystallineConflict
            ? ((decimal)score / ProgressScale).ToString(ProgressFormat, CultureInfo.CurrentCulture)
            : score.ToString(CultureInfo.CurrentCulture);
    }

    private static string? GrandCompanyName(int grand_company_id)
    {
        return Plugin.DataManager.GetExcelSheet<GrandCompany>().GetRowOrDefault((uint)grand_company_id)?.Name.ExtractText();
    }

    #endregion
}
