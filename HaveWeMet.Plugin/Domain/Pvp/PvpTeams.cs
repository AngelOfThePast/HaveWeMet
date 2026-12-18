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
    private const string ProgressFormat = "0.0'%'";
    private const int CrystallineConflictTeams = 2;
    private const int RivalWingsTeams = 2;
    private static readonly string[] CrystallineConflictNames = ["Astra", "Umbra"];
    private static readonly string[] RivalWingsNames = ["Falcons", "Ravens"];

    #endregion

    #region Methods

    public static string Name(PvpMode mode, int team)
    {
        return mode switch
        {
            PvpMode.Frontline => GrandCompanyName(team),
            PvpMode.CrystallineConflict when team is >= FirstTeam and <= CrystallineConflictTeams => CrystallineConflictNames[team - FirstTeam],
            PvpMode.RivalWings when team is >= FirstTeam and <= RivalWingsTeams => RivalWingsNames[team - FirstTeam],
            _ => $"Team {team}",
        };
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

    private static string GrandCompanyName(int grand_company_id)
    {
        return Plugin.DataManager.GetExcelSheet<GrandCompany>().GetRowOrDefault((uint)grand_company_id)?.Name.ExtractText() is { Length: > 0 } name ? name : $"Team {grand_company_id}";
    }

    #endregion
}
