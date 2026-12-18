using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Game.ClientState.Conditions;
using FFXIVClientStructs.FFXIV.Client.Game;
using HaveWeMet.Data;
using Lumina.Excel.Sheets;

namespace HaveWeMet.Domain;

public readonly record struct VisitPlace(uint TerritoryId, int? Ward, uint WorldId);

public sealed record VisitFrame(uint TerritoryId, VisitPlace Place, Vector3 YourPosition)
{
    #region Properties

    public bool IsInside => TerritoryId != Place.TerritoryId;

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

    public static VisitFrame? Read(Vector3 yourPosition, VisitPlace? lastPlace)
    {
        var territoryId = (uint)Plugin.ClientStateHandler.TerritoryType;
        var worldId = Plugin.PlayerState.CurrentWorld.RowId;
        if (worldId == 0 || IsBetweenAreas() || Sheets.Locations.GetValueOrDefault(territoryId)?.LocationType != LocationType.Overworld)
        {
            return null;
        }

        var use = IntendedUse(territoryId);
        var ward = IsHousingUse(use) ? CurrentWard() : null;
        if (IsHousingUse(use) && ward == null)
        {
            return null;
        }

        return OutdoorTerritory(territoryId, use, worldId, lastPlace) is { } outdoorId
            ? new VisitFrame(territoryId, new VisitPlace(outdoorId, ward, worldId), yourPosition)
            : null;
    }

    public static bool IsHousing(uint territoryId) => IsHousingUse(IntendedUse(territoryId));

    public static bool IsCity(uint territoryId) => IntendedUse(territoryId) is TownUse or FirmamentUse;

    private static uint? OutdoorTerritory(uint territoryId, uint use, uint worldId, VisitPlace? lastPlace) => use switch
    {
        HousingInteriorUse => HouseOutdoorTerritory() ?? OutdoorInZone(territoryId, HousingWardUse),
        InnUse when lastPlace is { } last && last.WorldId == worldId && SharesZone(last.TerritoryId, territoryId) && IntendedUse(last.TerritoryId) == TownUse => last.TerritoryId,
        InnUse => OutdoorInZone(territoryId, TownUse),
        _ => territoryId,
    };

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

    private static uint? OutdoorInZone(uint territoryId, uint outdoorUse)
    {
        var zoneId = Territory(territoryId)?.PlaceNameZone.RowId ?? 0;
        var key = zoneId * 100 + outdoorUse;
        if (OutdoorByZone.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var outdoor = Plugin.DataManager.GetExcelSheet<TerritoryType>()
            .Where(row => row.PlaceNameZone.RowId == zoneId && row.TerritoryIntendedUse.RowId == outdoorUse && row.PlaceName.RowId != 0)
            .Select(row => (uint?)row.RowId)
            .FirstOrDefault();
        OutdoorByZone[key] = outdoor;
        return outdoor;
    }

    private static bool SharesZone(uint first, uint second) =>
        Territory(first)?.PlaceNameZone.RowId is { } zone && zone != 0 && zone == Territory(second)?.PlaceNameZone.RowId;

    private static uint IntendedUse(uint territoryId) => Territory(territoryId)?.TerritoryIntendedUse.RowId ?? uint.MaxValue;

    private static TerritoryType? Territory(uint territoryId) => Plugin.DataManager.GetExcelSheet<TerritoryType>().GetRowOrDefault(territoryId);

    private static bool IsHousingUse(uint use) => use is HousingWardUse or HousingInteriorUse;

    private static bool IsBetweenAreas() =>
        Plugin.ConditionHandler[ConditionFlag.BetweenAreas] || Plugin.ConditionHandler[ConditionFlag.BetweenAreas51];

    #endregion
}
