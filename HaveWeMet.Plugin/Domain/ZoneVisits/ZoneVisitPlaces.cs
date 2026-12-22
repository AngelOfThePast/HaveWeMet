using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Game.ClientState.Conditions;
using FFXIVClientStructs.FFXIV.Client.Game;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public readonly record struct VisitPlace(uint TerritoryId, int? Ward, uint WorldId);

public sealed record VisitFrame(uint TerritoryId, VisitPlace Place, Vector3 YourPosition)
{
    #region Properties

    public bool IsInside => this.TerritoryId != this.Place.TerritoryId;

    #endregion
}

public static unsafe class ZoneVisitPlaces
{
    #region Fields

    private const uint TownUse = 0;
    private const uint InnUse = 2;
    private const uint HousingWardUse = 13;
    private const uint HousingInteriorUse = 14;
    private const uint FirmamentUse = 21;
    private const int FirstWardNumber = 1;
    private static readonly Dictionary<uint, uint?> OutdoorByZone = [];

    #endregion

    #region Methods

    public static VisitFrame? Read(Vector3 your_position, VisitPlace? last_place)
    {
        var territoryId = (uint)Plugin.ClientStateHandler.TerritoryType;
        var worldId = Plugin.PlayerState.CurrentWorld.RowId;
        if (worldId == 0 ||
            Plugin.ConditionHandler[ConditionFlag.BetweenAreas] ||
            Plugin.ConditionHandler[ConditionFlag.BetweenAreas51] ||
            Sheets.TerritoryLookup.GetValueOrDefault(territoryId)?.LocationType != LocationType.Overworld)
        {
            return null;
        }

        var intendedUse = IntendedUse(territoryId);
        var ward = IsHousingUse(intendedUse) ? CurrentWard() : null;
        if (IsHousingUse(intendedUse) && ward == null)
        {
            return null;
        }

        return OutdoorTerritory(territoryId, intendedUse, worldId, last_place) is { } outdoorId
            ? new VisitFrame(territoryId, new VisitPlace(outdoorId, ward, worldId), your_position)
            : null;
    }

    public static bool IsHousing(uint territory_id)
    {
        return IsHousingUse(IntendedUse(territory_id));
    }

    public static bool IsCity(uint territory_id)
    {
        return IntendedUse(territory_id) is TownUse or FirmamentUse;
    }

    private static uint? OutdoorTerritory(uint territory_id, uint intended_use, uint world_id, VisitPlace? last_place)
    {
        return intended_use switch
        {
            HousingInteriorUse => HouseOutdoorTerritory() ?? OutdoorInZone(territory_id, HousingWardUse),
            InnUse when last_place is { } last &&
                        last.WorldId == world_id &&
                        TerritoryTypeOf(last.TerritoryId)?.PlaceNameZone.RowId is { } zone &&
                        zone != 0 &&
                        zone == TerritoryTypeOf(territory_id)?.PlaceNameZone.RowId &&
                        IntendedUse(last.TerritoryId) == TownUse => last.TerritoryId,
            InnUse => OutdoorInZone(territory_id, TownUse),
            _ => territory_id,
        };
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
        var key = zoneId * 100 + outdoor_use;
        if (OutdoorByZone.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var outdoor = Plugin.DataManager.GetExcelSheet<TerritoryType>()
            .Where(r => r.PlaceNameZone.RowId == zoneId &&
                        r.TerritoryIntendedUse.RowId == outdoor_use &&
                        r.PlaceName.RowId != 0)
            .Select(r => (uint?)r.RowId)
            .FirstOrDefault();
        OutdoorByZone[key] = outdoor;
        return outdoor;
    }

    private static uint IntendedUse(uint territory_id)
    {
        return TerritoryTypeOf(territory_id)?.TerritoryIntendedUse.RowId ?? uint.MaxValue;
    }

    private static TerritoryType? TerritoryTypeOf(uint territory_id)
    {
        return Plugin.DataManager.GetExcelSheet<TerritoryType>().GetRowOrDefault(territory_id);
    }

    private static bool IsHousingUse(uint intended_use)
    {
        return intended_use is HousingWardUse or HousingInteriorUse;
    }

    #endregion
}
