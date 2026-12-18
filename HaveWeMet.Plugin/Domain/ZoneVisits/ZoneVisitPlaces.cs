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
            IsBetweenAreas() ||
            Sheets.Locations.GetValueOrDefault(territoryId)?.LocationType != LocationType.Overworld)
        {
            return null;
        }

        var use = IntendedUse(territoryId);
        var ward = IsHousingUse(use) ? CurrentWard() : null;
        if (IsHousingUse(use) &&
            ward == null)
        {
            return null;
        }

        return OutdoorTerritory(territoryId, use, worldId, last_place) is { } outdoorId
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

    private static uint? OutdoorTerritory(uint territory_id, uint use, uint world_id, VisitPlace? last_place)
    {
        return use switch
        {
            HousingInteriorUse => HouseOutdoorTerritory() ?? OutdoorInZone(territory_id, HousingWardUse),
            InnUse when last_place is { } last &&
                        last.WorldId == world_id &&
                        SharesZone(last.TerritoryId, territory_id) &&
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
        var zoneId = Territory(territory_id)?.PlaceNameZone.RowId ?? 0;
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

    private static bool SharesZone(uint first, uint second)
    {
        return Territory(first)?.PlaceNameZone.RowId is { } zone &&
               zone != 0 &&
               zone == Territory(second)?.PlaceNameZone.RowId;
    }

    private static uint IntendedUse(uint territory_id)
    {
        return Territory(territory_id)?.TerritoryIntendedUse.RowId ?? uint.MaxValue;
    }

    private static TerritoryType? Territory(uint territory_id)
    {
        return Plugin.DataManager.GetExcelSheet<TerritoryType>().GetRowOrDefault(territory_id);
    }

    private static bool IsHousingUse(uint use)
    {
        return use is HousingWardUse or HousingInteriorUse;
    }

    private static bool IsBetweenAreas()
    {
        return Plugin.ConditionHandler[ConditionFlag.BetweenAreas] ||
               Plugin.ConditionHandler[ConditionFlag.BetweenAreas51];
    }

    #endregion
}
