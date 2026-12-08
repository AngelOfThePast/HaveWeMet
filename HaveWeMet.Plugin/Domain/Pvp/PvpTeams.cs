using Lumina.Excel.Sheets;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public static class PvpTeams
{
    private const uint FirstGrandCompanyIcon = 60567;
    private const int FirstGrandCompany = 1;

    public static string Name(PvpMode mode, int team) => mode switch
    {
        PvpMode.Frontline => GrandCompanyName(team),
        _ => $"Team {team}",
    };

    public static uint? Icon(PvpMode mode, int team) =>
        mode == PvpMode.Frontline ? FirstGrandCompanyIcon + (uint)(team - FirstGrandCompany) : null;

    private static string GrandCompanyName(int grandCompanyId) =>
        Plugin.DataManager.GetExcelSheet<GrandCompany>().GetRowOrDefault((uint)grandCompanyId)?.Name.ExtractText() is { Length: > 0 } name ? name : $"Team {grandCompanyId}";
}
