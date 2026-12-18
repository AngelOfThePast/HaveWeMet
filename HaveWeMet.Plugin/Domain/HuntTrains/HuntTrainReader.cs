using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.Types;
using HaveWeMet.Data;
using HaveWeMet.Extensions;
using HaveWeMet.Models;
using Lumina.Excel.Sheets;

namespace HaveWeMet.Domain;

public readonly record struct VisibleMark(ulong ObjectId, HuntMarkInfo Info, uint Hp, uint MaxHp, Vector3 Position)
{
    #region Properties

    public bool IsEngaged => Hp < MaxHp;

    public bool IsDead => Hp == 0;

    #endregion
}

public sealed record HuntFrame(uint TerritoryId, uint WorldId, bool IsOverworld, bool IsDuty, bool IsCity, uint YourJobId, List<VisibleMark> Marks, TeleportLanding? Landing);

public static class HuntTrainReader
{
    #region Fields

    private const uint TownIntendedUse = 0;
    private static uint LastTerritoryId;
    private static bool IsCityTerritory;

    #endregion

    #region Methods

    public static HuntFrame? Read(uint yourJobId)
    {
        if (ServiceContext.ConfigService.GetConfig().TrackHunts == HuntTracking.None)
        {
            return null;
        }

        var territoryId = (uint)Plugin.ClientStateHandler.TerritoryType;
        var location = Sheets.Locations.GetValueOrDefault(territoryId);
        var isOverworld = location?.LocationType == LocationType.Overworld;
        return new HuntFrame(
            territoryId,
            Plugin.PlayerState.CurrentWorld.RowId,
            isOverworld,
            location?.LocationType.IsDuty() ?? false,
            IsCity(territoryId),
            yourJobId,
            isOverworld ? ReadMarks() : [],
            TeleportWatcher.Read());
    }

    private static List<VisibleMark> ReadMarks() =>
        Plugin.ObjectCollection.OfType<IBattleNpc>()
            .Select(npc => HuntMarks.Of(npc.BaseId) is { } info ? new VisibleMark(npc.GameObjectId, info, npc.CurrentHp, npc.MaxHp, npc.Position) : (VisibleMark?)null)
            .OfType<VisibleMark>()
            .ToList();

    private static bool IsCity(uint territoryId)
    {
        if (territoryId == LastTerritoryId)
        {
            return IsCityTerritory;
        }

        LastTerritoryId = territoryId;
        IsCityTerritory = Plugin.DataManager.GetExcelSheet<TerritoryType>().GetRowOrDefault(territoryId)?.TerritoryIntendedUse.RowId == TownIntendedUse;
        return IsCityTerritory;
    }

    #endregion
}
