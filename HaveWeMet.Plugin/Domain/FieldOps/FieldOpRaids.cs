using System.Collections.Generic;
using System.Linq;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public static class FieldOpRaids
{
    #region Fields

    public const byte RaidEventType = 4;
    public const uint BaldesionArsenalId = 0;
    public const uint CastrumLacusLitoreId = 16;
    private const uint DalriadaId = 32;
    private const uint ForkedTowerBloodId = 48;
    private const uint ForkedTowerMagicId = 64;
    private const uint ForkedTowerMagicExtremeId = 65;
    private const uint MagitaurNameId = 13947;
    private const uint IndexNameId = 14717;
    private const uint DiabloArmamentNameId = 10007;
    private const uint DawonNameId = 9452;
    private const uint ProtoOzmaNameId = 7981;
    private const string BaldesionArsenalName = "The Baldesion Arsenal";
    private static List<FieldOpRaid>? LoadedRaids;

    #endregion

    #region Properties

    public static IReadOnlyList<FieldOpRaid> All => LoadedRaids ??= LoadRaids();

    #endregion

    #region Methods

    public static bool IsForkedTower(uint raid_id)
    {
        return raid_id is ForkedTowerBloodId or ForkedTowerMagicId or ForkedTowerMagicExtremeId;
    }

    public static bool IsBaldesionArsenal(EncounterEvent encounter_event)
    {
        return encounter_event is { Type: EncounterEventType.FieldOpRaid, GameId: BaldesionArsenalId };
    }

    public static bool IsBozjaRaid(uint raid_id)
    {
        return raid_id is CastrumLacusLitoreId or DalriadaId;
    }

    public static bool HasClearSignal(uint raid_id)
    {
        return FinalBossNameId(raid_id) != null;
    }

    public static uint? FinalBossNameId(uint raid_id)
    {
        return raid_id switch
        {
            ForkedTowerBloodId => MagitaurNameId,
            ForkedTowerMagicId or ForkedTowerMagicExtremeId => IndexNameId,
            DalriadaId => DiabloArmamentNameId,
            CastrumLacusLitoreId => DawonNameId,
            BaldesionArsenalId => ProtoOzmaNameId,
            _ => null,
        };
    }

    public static string Name(uint raid_id)
    {
        return All.FirstOrDefault(r => r.Id == raid_id)
                  .Name ?? raid_id.ToString();
    }

    private static List<FieldOpRaid> LoadRaids()
    {
        return Plugin.DataManager.GetExcelSheet<DynamicEvent>()
            .Where(d => d.EventType.RowId == RaidEventType)
            .Select(d => new FieldOpRaid(d.RowId, d.Name.ExtractText()))
            .Prepend(new FieldOpRaid(BaldesionArsenalId, BaldesionArsenalName))
            .ToList();
    }

    #endregion

    #region Nested Classes

    public readonly record struct FieldOpRaid(uint Id, string Name);

    #endregion
}
