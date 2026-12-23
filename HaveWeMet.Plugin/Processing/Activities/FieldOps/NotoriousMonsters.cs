using System.Collections.Generic;
using System.Linq;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public static class NotoriousMonsters
{
    #region Fields

    private const string NameSeparator = " & ";

    #endregion

    #region Properties

    private static Dictionary<uint, uint[]> NameIdsByFate { get; } = new()
    {
        [1328] = [7166], [1329] = [7143], [1331] = [7150], [1332] = [7169], [1333] = [7170],
        [1334] = [7171], [1335] = [7167], [1336] = [7168], [1337] = [7172], [1338] = [7147],
        [1339] = [7149], [1340] = [7177], [1341] = [7152], [1342] = [7148], [1343] = [7173],
        [1344] = [7157], [1345] = [7158], [1346] = [7165], [1347] = [7160], [1348] = [7151],
        [1351] = [7526], [1352] = [7512], [1353] = [7520], [1354] = [7516], [1355] = [7497],
        [1356] = [7522], [1357] = [7503], [1358] = [7514, 7515], [1359] = [7524], [1360] = [7508],
        [1361] = [7499], [1362] = [7523], [1363] = [7495], [1364] = [7529], [1365] = [7505],
        [1366] = [7518], [1369] = [7535], [1388] = [7759], [1389] = [7753], [1390] = [7740],
        [1391] = [7736], [1392] = [7742], [1393] = [7746], [1394] = [7754], [1395] = [7726],
        [1396] = [7727], [1397] = [7760], [1398] = [7748], [1399] = [7756], [1400] = [7750],
        [1401] = [7729], [1402] = [7763], [1403] = [7739], [1404] = [7731], [1412] = [8063],
        [1413] = [8069], [1414] = [8070], [1415] = [8073], [1416] = [8072], [1417] = [7967],
        [1418] = [7966], [1419] = [8068], [1420] = [7965], [1421] = [7955], [1422] = [8066],
        [1423] = [8061], [1424] = [8060],
    };

    #endregion

    #region Answers

    public static uint[]? NameIds(uint fate_id) => NameIdsByFate.GetValueOrDefault(fate_id);

    public static string? Name(uint fate_id)
    {
        return NameIdsByFate.TryGetValue(fate_id, out var nameIds) ? string.Join(NameSeparator, nameIds.Select(MonsterName)) : FateName(fate_id);
    }

    public static string? FateName(uint fate_id) => Plugin.DataManager.GetExcelSheet<Fate>().GetRowOrDefault(fate_id)?.Name.ExtractText().Trim();

    public static string FateDescription(uint fate_id)
    {
        return Plugin.DataManager.GetExcelSheet<Fate>().GetRowOrDefault(fate_id)?.Description.ExtractText().Trim() ?? string.Empty;
    }

    private static string MonsterName(uint name_id)
    {
        return DefaultTagCatalog.CapitalizeFirst(Plugin.DataManager.GetExcelSheet<BNpcName>().GetRow(name_id).Singular.ExtractText());
    }

    #endregion
}
