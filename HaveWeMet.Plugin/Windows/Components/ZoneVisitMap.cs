using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using HaveWeMet.Models;
using Lumina.Excel.Sheets;

namespace HaveWeMet.Windows.Components;

public sealed record MapDot(int PlayerId, Player? Player, string Name, float X, float Z, long Seen, uint? MapId);

public sealed record MapPin(float X, float Z, string Label, uint IconId, string? Number = null);

public sealed class ZoneVisitMap
{
    private const float TexturePixels = 2048f;
    private const float HalfTexturePixels = 1024f;
    private const float SizeFactorScale = 100f;
    private const float DotRadius = 4f;
    private const float HoverRadius = 7f;
    private const float MinHolderHeight = 200f;
    private const float MaxZoom = 40f;
    private const float ZoomStep = 1.25f;
    private const float ClickSlop = 4f;
    private const float PinSize = 28f;
    private const float PinNumberOutline = 2f;
    private static readonly Vector4 PinNumberColor = new(1f, 0.95f, 0.8f, 1f);
    private static readonly Vector2[] OutlineDirections = [new(-1, -1), new(1, -1), new(-1, 1), new(1, 1), new(-1, 0), new(1, 0), new(0, -1), new(0, 1)];
    private static readonly Vector2 MapCenter = new(0.5f, 0.5f);
    private static readonly Vector4 DotColor = new(1f, 0.82f, 0.3f, 1f);
    private static readonly Vector4 DotOutline = new(0f, 0f, 0f, 0.8f);

    public const float MapPickerWidth = 220f;
    private const string MapPickerKey = "ZoneVisitMapPicker";
    private static readonly Dictionary<uint, List<Map>> MapsByTerritory = [];

    private float Zoom = 1f;
    private uint? SelectedMapId;
    private Vector2 Focus = MapCenter;
    private Vector2 PressedAt;

    public static bool CanDraw(uint territoryId) => MapOf(territoryId) != null;

    public void Reset()
    {
        ResetView();
        SelectedMapId = null;
    }

    private void ResetView()
    {
        Zoom = 1f;
        Focus = MapCenter;
    }

    public static Vector2? MapShareOf(uint territoryId, float x, float z)
    {
        if (MapOf(territoryId) is not { } map || !IsOnMap(map, x, z))
            return null;

        return Pixel(map, x, z) / TexturePixels;
    }

    public void Draw(string id, uint territoryId, IReadOnlyList<MapDot> dots, Action<int> openPlayer, IReadOnlyList<MapPin>? pins = null, Action<Vector2, float>? drawStamps = null)
    {
        if (MapOf(territoryId) is not { } defaultMap)
            return;

        var map = SelectedMap(territoryId, defaultMap, dots);
        var mapDots = dots.Where(dot => MapIdOf(dot, territoryId, defaultMap) == map.RowId).ToList();
        var holder = HolderSize();
        if (holder.X <= 0 || holder.Y <= 0)
            return;

        using var child = ImRaii.Child(id, holder, false, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
        if (!child.Success)
            return;

        var holderMin = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton($"{id}_Surface", holder);
        var isHovered = ImGui.IsItemHovered();
        Pan(holder);
        ZoomAtMouse(holder, holderMin, isHovered);

        var mapSize = MapSize(holder);
        var mapMin = MapMin(holder, holderMin, mapSize);
        var texture = Plugin.TextureProvider.GetFromGame(TexturePath(map)).GetWrapOrEmpty();
        var drawList = ImGui.GetWindowDrawList();
        drawList.AddImage(texture.Handle, mapMin, mapMin + new Vector2(mapSize, mapSize));
        if (map.RowId == defaultMap.RowId)
            drawStamps?.Invoke(mapMin, mapSize);

        var positions = mapDots.Select(dot => (Dot: dot, Position: mapMin + Pixel(map, dot.X, dot.Z) * (mapSize / TexturePixels))).ToList();
        DrawDots(drawList, positions.Select(entry => entry.Position));
        var pinPositions = (pins ?? []).Where(pin => IsOnMap(map, pin.X, pin.Z)).Select(pin => (Pin: pin, Position: mapMin + Pixel(map, pin.X, pin.Z) * (mapSize / TexturePixels))).ToList();
        DrawPins(pinPositions);
        if (!isHovered)
            return;

        var mouse = ImGui.GetMousePos();
        var pinRadius = PinSize * ImGuiHelpers.GlobalScale / 2;
        var hoveredPins = pinPositions.Where(entry => Vector2.Distance(entry.Position, mouse) <= pinRadius).Select(entry => entry.Pin.Label).Distinct().ToList();
        if (hoveredPins.Count > 0)
        {
            ImGui.SetTooltip(string.Join('\n', hoveredPins));
            return;
        }

        var hovered = positions.Where(entry => Vector2.Distance(entry.Position, mouse) <= HoverRadius * ImGuiHelpers.GlobalScale).Select(entry => entry.Dot).ToList();
        if (hovered.Count == 0)
            return;

        DrawTooltip(hovered);
        if (WasClicked())
            openPlayer(hovered[0].PlayerId);
    }

    public static bool HasMapChoice(uint territoryId) => MapsOf(territoryId).Count > 1;

    public void DrawMapPicker(uint territoryId, IReadOnlyList<MapDot> dots)
    {
        if (MapOf(territoryId) is not { } defaultMap)
            return;

        var maps = MapsOf(territoryId);
        var current = SelectedMap(territoryId, defaultMap, dots);
        var selected = Math.Max(0, maps.FindIndex(map => map.RowId == current.RowId));
        if (!Helper.Combo(MapPickerKey, ref selected, maps.Select(MapName), (int)MapPickerWidth, false, false))
            return;

        SelectedMapId = maps[selected].RowId;
        ResetView();
    }

    private Map SelectedMap(uint territoryId, Map defaultMap, IReadOnlyList<MapDot> dots)
    {
        SelectedMapId ??= dots.GroupBy(dot => MapIdOf(dot, territoryId, defaultMap)).OrderByDescending(group => group.Count()).Select(group => (uint?)group.Key).FirstOrDefault() ?? defaultMap.RowId;
        return MapsOf(territoryId).FirstOrDefault(map => map.RowId == SelectedMapId, defaultMap);
    }

    private static uint MapIdOf(MapDot dot, uint territoryId, Map defaultMap)
    {
        if (dot.MapId is { } savedMapId)
            return savedMapId;
        if (IsOnMap(defaultMap, dot.X, dot.Z))
            return defaultMap.RowId;

        return MapsOf(territoryId).Where(map => IsOnMap(map, dot.X, dot.Z)).Select(map => map.RowId).DefaultIfEmpty(defaultMap.RowId).First();
    }

    private static bool IsOnMap(Map map, float x, float z)
    {
        var pixel = Pixel(map, x, z);
        return pixel.X is >= 0 and <= TexturePixels && pixel.Y is >= 0 and <= TexturePixels;
    }

    private static List<Map> MapsOf(uint territoryId)
    {
        if (MapsByTerritory.TryGetValue(territoryId, out var maps))
            return maps;

        maps = Plugin.DataManager.GetExcelSheet<Map>().Where(map => map.TerritoryType.RowId == territoryId).OrderBy(map => map.RowId).ToList();
        MapsByTerritory[territoryId] = maps;
        return maps;
    }

    private static string MapName(Map map)
    {
        var sub = map.PlaceNameSub.ValueNullable?.Name.ExtractText();
        return string.IsNullOrWhiteSpace(sub) ? map.PlaceName.ValueNullable?.Name.ExtractText() ?? map.RowId.ToString(CultureInfo.CurrentCulture) : sub;
    }

    private static Vector2 HolderSize()
    {
        var width = ScrollCanvas.VisibleWidth() - ImGui.GetCursorPosX();
        var height = Math.Max(ImGui.GetContentRegionAvail().Y, MinHolderHeight * ImGuiHelpers.GlobalScale);
        return new Vector2(width, height);
    }

    private static float FitSize(Vector2 holder) => Math.Min(holder.X, holder.Y);

    private float MapSize(Vector2 holder) => FitSize(holder) * Zoom;

    private Vector2 MapMin(Vector2 holder, Vector2 holderMin, float mapSize)
    {
        var center = holder / 2;
        var offset = center - Focus * mapSize;
        offset = new Vector2(Clamp(offset.X, holder.X, mapSize), Clamp(offset.Y, holder.Y, mapSize));
        Focus = (center - offset) / mapSize;
        return holderMin + offset;
    }

    private static float Clamp(float offset, float holderLength, float mapSize) =>
        mapSize <= holderLength ? (holderLength - mapSize) / 2 : Math.Clamp(offset, holderLength - mapSize, 0f);

    private void Pan(Vector2 holder)
    {
        if (ImGui.IsItemActivated())
            PressedAt = ImGui.GetMousePos();

        if (!ImGui.IsItemActive())
            return;

        var delta = ImGui.GetIO().MouseDelta;
        if (delta != Vector2.Zero)
            Focus -= delta / MapSize(holder);
    }

    private void ZoomAtMouse(Vector2 holder, Vector2 holderMin, bool isHovered)
    {
        var wheel = ImGui.GetIO().MouseWheel;
        if (!isHovered || wheel == 0)
            return;

        var oldSize = MapSize(holder);
        var oldMin = MapMin(holder, holderMin, oldSize);
        var mouse = ImGui.GetMousePos();
        var pointOnMap = (mouse - oldMin) / oldSize;

        Zoom = Math.Clamp(Zoom * MathF.Pow(ZoomStep, wheel), 1f, MaxZoom);
        var newSize = MapSize(holder);
        var newMin = mouse - pointOnMap * newSize;
        Focus = (holderMin + holder / 2 - newMin) / newSize;
    }

    private bool WasClicked() =>
        ImGui.IsItemDeactivated() && Vector2.Distance(PressedAt, ImGui.GetMousePos()) <= ClickSlop * ImGuiHelpers.GlobalScale;

    private static void DrawDots(ImDrawListPtr drawList, IEnumerable<Vector2> positions)
    {
        var radius = DotRadius * ImGuiHelpers.GlobalScale;
        foreach (var position in positions)
        {
            drawList.AddCircleFilled(position, radius + 1f, ImGui.GetColorU32(DotOutline));
            drawList.AddCircleFilled(position, radius, ImGui.GetColorU32(DotColor));
        }
    }

    private static void DrawPins(IEnumerable<(MapPin Pin, Vector2 Position)> pins)
    {
        var size = PinSize * ImGuiHelpers.GlobalScale;
        foreach (var (pin, position) in pins)
        {
            Helper.DrawGameIcon(pin.IconId, position - new Vector2(size, size) / 2, size);
            if (pin.Number != null)
                DrawPinNumber(pin.Number, position - new Vector2(0f, size / 2));
        }
    }

    private static void DrawPinNumber(string number, Vector2 bottomCenter)
    {
        using var handle = Plugin.Fonts.Heading.Push();
        var drawList = ImGui.GetWindowDrawList();
        var font = ImGui.GetFont();
        var fontSize = ImGui.GetFontSize();
        var textSize = ImGui.CalcTextSize(number);
        var position = bottomCenter - new Vector2(textSize.X / 2, textSize.Y);
        var outline = ImGui.GetColorU32(DotOutline);
        foreach (var direction in OutlineDirections)
            drawList.AddText(font, fontSize, position + (direction * PinNumberOutline * ImGuiHelpers.GlobalScale), outline, number);
        drawList.AddText(font, fontSize, position, ImGui.GetColorU32(PinNumberColor), number);
    }

    private static void DrawTooltip(IReadOnlyList<MapDot> dots)
    {
        using var tooltip = ImRaii.Tooltip();
        var lineHeight = ImGui.GetTextLineHeight();
        foreach (var dot in dots)
        {
            if (dot.Player is { } player)
            {
                if (ListIconStrip.Draw(player.ListIcons, player.PlayerListNameColor, lineHeight, lineHeight))
                    ImGui.SameLine();
                Helper.TextColored(player.PlayerListNameColor, player.Name);
            }
            else
                ImGui.TextUnformatted(dot.Name);

            ImGui.SameLine();
            ImGui.TextDisabled(TimeOf(dot.Seen));
        }
    }

    private static string TimeOf(long unixMilliseconds) =>
        DateTimeOffset.FromUnixTimeMilliseconds(unixMilliseconds).ToLocalTime().ToString("t", CultureInfo.CurrentCulture);

    private static Vector2 Pixel(Map map, float x, float z)
    {
        var scale = map.SizeFactor / SizeFactorScale;
        return new Vector2(((x + map.OffsetX) * scale) + HalfTexturePixels, ((z + map.OffsetY) * scale) + HalfTexturePixels);
    }

    private static string TexturePath(Map map)
    {
        var mapId = map.Id.ExtractText();
        return $"ui/map/{mapId}/{mapId.Replace("/", string.Empty)}_m.tex";
    }

    private static Map? MapOf(uint territoryId) =>
        Plugin.DataManager.GetExcelSheet<TerritoryType>().GetRowOrDefault(territoryId)?.Map.ValueNullable;
}
