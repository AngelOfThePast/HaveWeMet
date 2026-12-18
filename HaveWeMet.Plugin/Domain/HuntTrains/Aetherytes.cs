using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Lumina.Excel.Sheets;
using Action = Lumina.Excel.Sheets.Action;

namespace HaveWeMet.Domain;

public static class Aetherytes
{
    #region Fields

    public const uint IconId = 60453;
    public const uint GateIconId = 60441;
    private const uint GatekeeperIconId = 60467;
    private const string GatekeeperName = "a gate";
    private const byte MapLinkMarkerType = 1;
    private const byte AetheryteMarkerType = 3;
    private const float MapCenter = 1024f;
    private const float SizeFactorScale = 100f;
    private const float GateReach = 60f;
    private const uint TeleportActionId = 5;
    private const uint Tertium = 173;
    private static readonly Dictionary<uint, Vector2> WaysOut = new() { [Tertium] = new Vector2(504f, -430f) };

    #endregion

    #region Properties

    public static uint TeleportIconId { get; } = Plugin.DataManager.GetExcelSheet<Action>().GetRowOrDefault(TeleportActionId)?.Icon ?? IconId;

    #endregion

    #region Methods

    public static string NearestName(uint territoryId, float x, float z) =>
        Nearest(territoryId, IsAetheryte, x, z) is { } marker ? AetheryteName(marker.Marker.DataKey.RowId) : ZoneVisitNames.Name(territoryId, null);

    public static string NearestGateName(uint territoryId, float x, float z) =>
        Nearest(territoryId, IsGate, x, z) is { } marker && !IsGatekeeper(marker.Marker) ? MapName(marker.Marker.DataKey.RowId) : GatekeeperName;

    public static Vector2? WayOut(uint territoryId, Vector2 landing) =>
        Nearest(territoryId, IsAetheryte, landing.X, landing.Y) is { } marker && WaysOut.TryGetValue(marker.Marker.DataKey.RowId, out var wayOut) ? wayOut : null;

    public static bool IsAtGate(uint territoryId, float x, float z) =>
        Nearest(territoryId, IsGate, x, z) is { } marker && marker.Distance <= GateReach;

    private static bool IsAetheryte(MapMarker marker) => marker.DataType == AetheryteMarkerType;

    private static bool IsGate(MapMarker marker) => marker.DataType == MapLinkMarkerType || IsGatekeeper(marker);

    private static bool IsGatekeeper(MapMarker marker) => marker.DataType == 0 && marker.Icon == GatekeeperIconId;

    public static Vector2? GateTo(uint territoryId, uint nextTerritoryId, Vector2 from)
    {
        var nextMapId = Plugin.DataManager.GetExcelSheet<TerritoryType>().GetRowOrDefault(nextTerritoryId)?.Map.RowId;
        return Nearest(territoryId, marker => marker.DataType == MapLinkMarkerType && marker.DataKey.RowId == nextMapId, from.X, from.Y)?.Spot;
    }

    private static (MapMarker Marker, Vector2 Spot, float Distance)? Nearest(uint territoryId, Func<MapMarker, bool> isWanted, float x, float z)
    {
        if (Plugin.DataManager.GetExcelSheet<TerritoryType>().GetRowOrDefault(territoryId)?.Map.ValueNullable is not { } map ||
            Plugin.DataManager.GetSubrowExcelSheet<MapMarker>().GetRowOrDefault(map.MapMarkerRange) is not { } markers)
        {
            return null;
        }

        var from = new Vector2(x, z);
        return markers
            .Where(isWanted)
            .Select(marker => (Marker: marker, Spot: SpotOf(marker, map)))
            .Select(entry => ((MapMarker Marker, Vector2 Spot, float Distance)?)(entry.Marker, entry.Spot, Vector2.Distance(from, entry.Spot)))
            .OrderBy(entry => entry!.Value.Distance)
            .FirstOrDefault();
    }

    private static Vector2 SpotOf(MapMarker marker, Map map)
    {
        var scale = map.SizeFactor / SizeFactorScale;
        return new Vector2(((marker.X - MapCenter) / scale) - map.OffsetX, ((marker.Y - MapCenter) / scale) - map.OffsetY);
    }

    private static string AetheryteName(uint aetheryteId) =>
        Plugin.DataManager.GetExcelSheet<Aetheryte>().GetRowOrDefault(aetheryteId)?.PlaceName.ValueNullable?.Name.ExtractText() ?? string.Empty;

    private static string MapName(uint mapId) =>
        Plugin.DataManager.GetExcelSheet<Map>().GetRowOrDefault(mapId)?.PlaceName.ValueNullable?.Name.ExtractText() ?? string.Empty;

    #endregion
}
