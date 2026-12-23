using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Game.ClientState.Conditions;
using FFXIVClientStructs.FFXIV.Client.Game;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public static unsafe class ZoneVisitPlaces
{
    #region Fields

    private const uint TownUse = 0;
    private const uint InnUse = 2;
    private const uint HousingWardUse = 13;
    private const uint HousingInteriorUse = 14;
    private const uint FirmamentUse = 21;
    private const int FirstWardNumber = 1;

    #endregion

    #region Properties

    private static Dictionary<(uint ZoneId, uint OutdoorUse), uint?> OutdoorByZone { get; } = [];

    #endregion

    #region Get

    public static VisitFrame? Read(Vector3 your_position, VisitPlace? last_place)
    {
        var territoryId = (uint)Plugin.ClientStateHandler.TerritoryType;
        var worldId = Plugin.PlayerState.CurrentWorld.RowId;
        var isLoading = Plugin.ConditionHandler.Any(ConditionFlag.BetweenAreas, ConditionFlag.BetweenAreas51);
        var isOverworld = Sheets.TerritoryLookup.GetValueOrDefault(territoryId)?.LocationType == LocationType.Overworld;
        if (worldId == 0 || isLoading || !isOverworld)
        {
            return null;
        }

        var intendedUse = IntendedUse(territoryId);
        var ward = IsHousingUse(intendedUse) ? CurrentWard() : null;
        var outdoorId = OutdoorTerritory(territoryId, intendedUse, worldId, last_place);
        if (outdoorId == null || (IsHousingUse(intendedUse) && ward == null))
        {
            return null;
        }

        return new VisitFrame(territoryId, new VisitPlace(outdoorId.Value, ward, worldId), your_position);
    }

    public static bool IsCity(uint territory_id)
    {
        var intendedUse = IntendedUse(territory_id);
        return intendedUse == TownUse || intendedUse == FirmamentUse;
    }

    private static uint? OutdoorTerritory(uint territory_id, uint intended_use, uint world_id, VisitPlace? last_place)
    {
        return intended_use switch
        {
            HousingInteriorUse => HouseOutdoorTerritory() ?? OutdoorInZone(territory_id, HousingWardUse),
            InnUse when IsCityOfInn(last_place, territory_id, world_id) => last_place!.Value.TerritoryId,
            InnUse => OutdoorInZone(territory_id, TownUse),
            _ => territory_id,
        };
    }

    private static bool IsCityOfInn(VisitPlace? last_place, uint inn_territory_id, uint world_id)
    {
        if (last_place?.WorldId != world_id || IntendedUse(last_place.Value.TerritoryId) != TownUse)
        {
            return false;
        }

        var cityZoneId = TerritoryTypeOf(last_place.Value.TerritoryId)?.PlaceNameZone.RowId ?? 0;
        return cityZoneId != 0 && cityZoneId == TerritoryTypeOf(inn_territory_id)?.PlaceNameZone.RowId;
    }

    private static uint? HouseOutdoorTerritory()
    {
        var territoryId = HousingManager.GetOriginalHouseTerritoryTypeId();
        return territoryId == 0 ? null : territoryId;
    }

    private static int? CurrentWard()
    {
        var manager = HousingManager.Instance();
        var ward = manager == null ? -1 : manager->GetCurrentWard();
        return ward < 0 ? null : ward + FirstWardNumber;
    }

    private static uint? OutdoorInZone(uint territory_id, uint outdoor_use)
    {
        var zoneId = TerritoryTypeOf(territory_id)?.PlaceNameZone.RowId ?? 0;
        if (!OutdoorByZone.TryGetValue((zoneId, outdoor_use), out var outdoorId))
        {
            outdoorId = Plugin.DataManager.GetExcelSheet<TerritoryType>().Where(t => t.PlaceNameZone.RowId == zoneId && t.TerritoryIntendedUse.RowId == outdoor_use && t.PlaceName.RowId != 0)
                                                                         .Select(t => (uint?)t.RowId)
                                                                         .FirstOrDefault();
            OutdoorByZone[(zoneId, outdoor_use)] = outdoorId;
        }

        return outdoorId;
    }

    private static uint IntendedUse(uint territory_id) => TerritoryTypeOf(territory_id)?.TerritoryIntendedUse.RowId ?? uint.MaxValue;

    private static TerritoryType? TerritoryTypeOf(uint territory_id) => Plugin.DataManager.GetExcelSheet<TerritoryType>().GetRowOrDefault(territory_id);

    private static bool IsHousingUse(uint intended_use)
    {
        return intended_use == HousingWardUse || intended_use == HousingInteriorUse;
    }

    #endregion
}

public readonly record struct VisitPlace(uint TerritoryId, int? Ward, uint WorldId);

public sealed record VisitFrame(uint TerritoryId, VisitPlace Place, Vector3 YourPosition)
{
    #region Properties

    public bool IsInside => this.TerritoryId != this.Place.TerritoryId;

    #endregion
}
