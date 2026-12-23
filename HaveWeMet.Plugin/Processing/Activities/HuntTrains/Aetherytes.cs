using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Lumina.Excel.Sheets;
using Action = Lumina.Excel.Sheets.Action;

namespace HaveWeMet;

public static class Aetherytes
{
    #region Fields

    public const uint IconId = 60453;
    public const uint GateIconId = 60441;
    private const uint GatekeeperIconId = 60467;
    private const byte MapLinkMarkerType = 1;
    private const byte AetheryteMarkerType = 3;
    private const float MapCenter = 1024f;
    private const float SizeFactorScale = 100f;
    private const float GateReach = 60f;
    private const uint TeleportActionId = 5;
    private const uint Tertium = 173;

    #endregion

    #region Properties

    private static Dictionary<uint, Vector2> WaysOut { get; } = new() { [Tertium] = new Vector2(504f, -430f) };

    public static uint TeleportIconId { get; } = Plugin.DataManager.GetExcelSheet<Action>().GetRowOrDefault(TeleportActionId)?.Icon ?? IconId;

    #endregion

    #region Answers

    public static string NearestName(uint territory_id, float x, float z)
    {
        var nearest = Nearest(territory_id, IsAetheryte, x, z);
        return nearest == null ? ZoneVisitNames.Name(territory_id, null) : AetheryteName(nearest.Value.Marker.DataKey.RowId);
    }

    public static string NearestGateName(uint territory_id, float x, float z)
    {
        var nearest = Nearest(territory_id, IsGate, x, z);
        return nearest == null || IsGatekeeper(nearest.Value.Marker) ? Language.UnnamedGate : MapName(nearest.Value.Marker.DataKey.RowId);
    }

    public static Vector2? WayOut(uint territory_id, Vector2 landing)
    {
        var nearest = Nearest(territory_id, IsAetheryte, landing.X, landing.Y);
        return nearest != null && WaysOut.TryGetValue(nearest.Value.Marker.DataKey.RowId, out var wayOut) ? wayOut : null;
    }

    public static bool IsAtGate(uint territory_id, float x, float z) => Nearest(territory_id, IsGate, x, z)?.Distance <= GateReach;

    private static bool IsAetheryte(MapMarker marker) => marker.DataType == AetheryteMarkerType;

    private static bool IsGate(MapMarker marker)
    {
        return marker.DataType == MapLinkMarkerType || IsGatekeeper(marker);
    }

    private static bool IsGatekeeper(MapMarker marker)
    {
        return marker.DataType == 0 && marker.Icon == GatekeeperIconId;
    }

    public static Vector2? GateTo(uint territory_id, uint next_territory_id, Vector2 from)
    {
        var nextMapId = Plugin.DataManager.GetExcelSheet<TerritoryType>().GetRowOrDefault(next_territory_id)?.Map.RowId;
        return Nearest(territory_id, m => m.DataType == MapLinkMarkerType && m.DataKey.RowId == nextMapId, from.X, from.Y)?.Spot;
    }

    private static (MapMarker Marker, Vector2 Spot, float Distance)? Nearest(uint territory_id, Func<MapMarker, bool> is_wanted, float x, float z)
    {
        var territoryMap = Plugin.DataManager.GetExcelSheet<TerritoryType>().GetRowOrDefault(territory_id)?.Map.ValueNullable;
        var markers = territoryMap == null ? null : Plugin.DataManager.GetSubrowExcelSheet<MapMarker>().GetRowOrDefault(territoryMap.Value.MapMarkerRange);
        if (territoryMap == null || markers == null)
        {
            return null;
        }

        var nearby = markers.Value.Where(is_wanted)
                                  .Select(m => (Marker: m, Spot: SpotOf(m, territoryMap.Value)))
                                  .Select(m => (m.Marker, m.Spot, Distance: Vector2.Distance(new Vector2(x, z), m.Spot)))
                                  .ToList();
        return nearby.Count == 0 ? null : nearby.MinBy(m => m.Distance);
    }

    private static Vector2 SpotOf(MapMarker marker, Map territory_map)
    {
        var scale = territory_map.SizeFactor / SizeFactorScale;
        return new Vector2(((marker.X - MapCenter) / scale) - territory_map.OffsetX, ((marker.Y - MapCenter) / scale) - territory_map.OffsetY);
    }

    private static string AetheryteName(uint aetheryte_id)
    {
        return Plugin.DataManager.GetExcelSheet<Aetheryte>().GetRowOrDefault(aetheryte_id)?.PlaceName.ValueNullable?.Name.ExtractText() ?? string.Empty;
    }

    private static string MapName(uint map_id)
    {
        return Plugin.DataManager.GetExcelSheet<Map>().GetRowOrDefault(map_id)?.PlaceName.ValueNullable?.Name.ExtractText() ?? string.Empty;
    }

    #endregion
}
