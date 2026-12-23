using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public sealed class ZoneVisitMap
{
    #region Fields

    private const float TexturePixels = 2048f;
    private const float HalfTexturePixels = 1024f;
    private const float SizeFactorScale = 100f;
    private const float DotRadius = 4f;
    private const float HoverRadius = 7f;
    private const float MinHolderHeight = 200f;
    private const float MaxZoom = 40f;
    private const float ZoomStep = 1.25f;
    private const float FocusShare = 0.4f;
    private const float ClickSlop = 4f;
    private const float PinSize = 28f;
    private const float PinNumberOutline = 2f;
    private const float RouteWidth = 3f;
    private const float LegNumberPadding = 2f;
    private const float NoteIconSize = 22f;
    private const float NoteGap = 4f;
    private const float NoteFlipShare = 0.8f;
    private const float NoteReachShare = 0.14f;
    private const int NoteSamples = 4;
    private const float RouteOutlineWidth = 1.5f;
    private const float RouteArrowLength = 13f;
    private const float RouteArrowWidth = 13f;
    public const float MapPickerWidth = 220f;
    private const string MapPickerKey = "ZoneVisitMapPicker";

    #endregion

    #region Properties

    private static Vector4 LegNumberColor { get; } = new(1f, 1f, 1f, 1f);
    private static Vector4 RouteColor { get; } = new(0.85f, 0.2f, 0.25f, 1f);
    private static Vector4 PinNumberColor { get; } = new(1f, 0.95f, 0.8f, 1f);
    private static Vector2[] OutlineDirections { get; } = [new(-1, -1), new(1, -1), new(-1, 1), new(1, 1), new(-1, 0), new(1, 0), new(0, -1), new(0, 1)];
    private static Vector2 MapCenter { get; } = new(0.5f, 0.5f);
    private static Vector4 DotColor { get; } = new(1f, 0.82f, 0.3f, 1f);
    private static Vector4 DotOutline { get; } = new(0f, 0f, 0f, 0.8f);
    private static Dictionary<uint, List<Map>> MapsByTerritory { get; } = [];
    private float Zoom { get; set; } = 1f;
    private uint? SelectedMapId { get; set; }
    private Vector2 Focus { get; set; } = MapCenter;
    private Vector2 PressedAt { get; set; }

    #endregion

    #region Drawing

    public int? Draw(string control_id, uint territory_id, IReadOnlyList<MapDot> dots, IReadOnlyList<MapPin>? pins = null, IReadOnlyList<RouteLeg>? route = null, IReadOnlyList<HuntBills.MapBill>? bills = null)
    {
        var defaultMap = MapOf(territory_id);
        var mapArea = new Vector2(ScrollCanvas.VisibleWidth() - ImGui.GetCursorPosX(), Math.Max(ImGui.GetContentRegionAvail().Y, MinHolderHeight * ImGuiHelpers.GlobalScale));
        if (defaultMap == null || mapArea.X <= 0 || mapArea.Y <= 0)
        {
            return null;
        }

        using var child = ImRaii.Child(control_id, mapArea, false, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
        if (!child.Success)
        {
            return null;
        }

        var mapAreaMin = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton($"{control_id}_Surface", mapArea);
        var isHovered = ImGui.IsItemHovered();
        this.DragWithMouse(mapArea);
        this.ZoomAtMouse(mapArea, mapAreaMin, isHovered);

        var shownMap = this.SelectedMap(territory_id, defaultMap.Value, dots);
        var isDefaultMap = shownMap.RowId == defaultMap.Value.RowId;
        var mapSize = this.MapSize(mapArea);
        var mapMin = this.MapMin(mapArea, mapAreaMin, mapSize);
        var mapName = shownMap.Id.ExtractText();
        var texture = Plugin.TextureProvider.GetFromGame($"ui/map/{mapName}/{mapName.Replace("/", string.Empty)}_m.tex").GetWrapOrEmpty();
        var drawList = ImGui.GetWindowDrawList();
        drawList.AddImage(texture.Handle, mapMin, mapMin + new Vector2(mapSize, mapSize));
        if (isDefaultMap)
        {
            HuntBills.DrawOnMap(bills ?? [], mapMin, mapSize);
        }

        var placedDots = dots.Where(d => MapIdOf(d, territory_id, defaultMap.Value) == shownMap.RowId)
                             .Select(d => (Dot: d, Position: PlaceOf(shownMap, d.X, d.Z, mapMin, mapSize)))
                             .ToList();
        DrawDots(drawList, placedDots.Select(d => d.Position));
        if (isDefaultMap)
        {
            DrawRoute(drawList, (route ?? []).Select(l => l.Points.Select(p => PlaceOf(shownMap, p.X, p.Y, mapMin, mapSize)).ToList())
                                             .ToList());
        }

        var placedPins = (pins ?? []).Where(p => IsOnMap(shownMap, p.X, p.Z))
                                     .Select(p => (Pin: p, Position: PlaceOf(shownMap, p.X, p.Z, mapMin, mapSize)))
                                     .ToList();
        foreach (var (pin, position) in placedPins)
        {
            DrawPin(pin, position);
        }

        var placedNotes = placedPins.Where(p => p.Pin.Note != null)
                                    .Select(p => (Note: p.Pin.Note!, Bounds: DrawNote(drawList, p.Pin.Note!, p.Position, NoteGoesLeft(Pixel(shownMap, p.Pin.X, p.Pin.Z) / TexturePixels))))
                                    .ToList();
        if (!isHovered)
        {
            return null;
        }

        var mouse = ImGui.GetMousePos();
        var hoveredNote = placedNotes.FirstOrDefault(n => ImGui.IsMouseHoveringRect(n.Bounds.Min, n.Bounds.Max)).Note;
        var hoveredPinLabels = placedPins.Where(p => Vector2.Distance(p.Position, mouse) <= PinSize * ImGuiHelpers.GlobalScale / 2)
                                         .Select(p => p.Pin.Label)
                                         .Distinct()
                                         .ToList();
        var hoveredDots = placedDots.Where(d => Vector2.Distance(d.Position, mouse) <= HoverRadius * ImGuiHelpers.GlobalScale)
                                    .Select(d => d.Dot)
                                    .ToList();
        if (hoveredNote != null)
        {
            ImGui.SetTooltip(hoveredNote.Tooltip);
        }
        else if (hoveredPinLabels.Count > 0)
        {
            ImGui.SetTooltip(string.Join('\n', hoveredPinLabels));
        }
        else if (hoveredDots.Count > 0)
        {
            DrawTooltip(hoveredDots);
            if (ImGui.IsItemDeactivated() && Vector2.Distance(this.PressedAt, mouse) <= ClickSlop * ImGuiHelpers.GlobalScale)
            {
                return hoveredDots[0].PlayerId;
            }
        }

        return null;
    }

    private static void DrawDots(ImDrawListPtr draw_list, IEnumerable<Vector2> positions)
    {
        var radius = DotRadius * ImGuiHelpers.GlobalScale;
        foreach (var position in positions)
        {
            draw_list.AddCircleFilled(position, radius + 1f, ImGui.GetColorU32(DotOutline));
            draw_list.AddCircleFilled(position, radius, ImGui.GetColorU32(DotColor));
        }
    }

    private static void DrawRoute(ImDrawListPtr draw_list, List<List<Vector2>> legs)
    {
        for (var index = 0; index < legs.Count; index++)
        {
            var path = TrimForPins(legs[index]);
            if (path != null)
            {
                DrawPath(draw_list, path, RouteOutlineWidth, DotOutline);
                DrawPath(draw_list, path, 0f, RouteColor);
                if (legs.Count > 1)
                {
                    DrawLegNumber(draw_list, path, index + 1);
                }
            }
        }
    }

    private static void DrawPath(ImDrawListPtr draw_list, List<Vector2> path, float outline, Vector4 color)
    {
        var lineWidth = (RouteWidth + (outline * 2f)) * ImGuiHelpers.GlobalScale;
        var packed = ImGui.GetColorU32(color);
        for (var i = 0; i < path.Count - 2; i++)
        {
            draw_list.AddLine(path[i], path[i + 1], packed, lineWidth);
            draw_list.AddCircleFilled(path[i + 1], lineWidth / 2f, packed);
        }

        DrawArrow(draw_list, path[^2], path[^1], Vector2.Normalize(path[^1] - path[^2]), outline, color);
    }

    private static void DrawArrow(ImDrawListPtr draw_list, Vector2 start, Vector2 tip, Vector2 direction, float outline, Vector4 color)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var side = new Vector2(-direction.Y, direction.X);
        var headLength = Math.Min(RouteArrowLength * scale, Vector2.Distance(start, tip));
        var headBase = tip - (direction * headLength);
        var halfHead = (RouteArrowWidth / 2f * scale) + (outline * scale);
        var packed = ImGui.GetColorU32(color);
        draw_list.AddLine(start, headBase, packed, (RouteWidth + (outline * 2f)) * scale);
        draw_list.AddTriangleFilled(tip + (direction * outline * scale), headBase - (direction * outline * scale) + (side * halfHead), headBase - (direction * outline * scale) - (side * halfHead), packed);
    }

    private static void DrawLegNumber(ImDrawListPtr draw_list, List<Vector2> path, int leg_number)
    {
        var numberText = leg_number.ToString(CultureInfo.CurrentCulture);
        var textSize = ImGui.CalcTextSize(numberText);
        var radius = (Math.Max(textSize.X, textSize.Y) / 2f) + (LegNumberPadding * ImGuiHelpers.GlobalScale);
        var center = LegNumberCenter(path, radius);
        draw_list.AddCircleFilled(center, radius + (RouteOutlineWidth * ImGuiHelpers.GlobalScale), ImGui.GetColorU32(DotOutline));
        draw_list.AddCircleFilled(center, radius, ImGui.GetColorU32(RouteColor));
        draw_list.AddText(center - (textSize / 2f), ImGui.GetColorU32(LegNumberColor), numberText);
    }

    private static void DrawPin(MapPin pin, Vector2 position)
    {
        var pinSize = PinSize * ImGuiHelpers.GlobalScale;
        GameIcon.Draw(pin.IconId, position - (new Vector2(pinSize, pinSize) / 2), pinSize);
        if (pin.Marker != null)
        {
            DrawPinMarker(pin.Marker, position - new Vector2(0f, pinSize / 2));
        }
    }

    private static void DrawPinMarker(string marker, Vector2 bottom_center)
    {
        using var handle = Plugin.Fonts.Heading.Push();
        var textSize = ImGui.CalcTextSize(marker);
        DrawOutlinedText(ImGui.GetWindowDrawList(), marker, bottom_center - new Vector2(textSize.X / 2, textSize.Y));
    }

    private static (Vector2 Min, Vector2 Max) DrawNote(ImDrawListPtr draw_list, PinNote note, Vector2 pin, bool goes_left)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var iconSize = NoteIconSize * scale;
        var gap = NoteGap * scale;
        var textSize = ImGui.CalcTextSize(note.Text);
        var noteSize = new Vector2(iconSize + gap + textSize.X, Math.Max(iconSize, textSize.Y));
        var pinEdge = (PinSize * scale / 2f) + gap;
        var min = new Vector2(goes_left ? pin.X - pinEdge - noteSize.X : pin.X + pinEdge, pin.Y - (noteSize.Y / 2f));
        GameIcon.Draw(note.IconId, min + new Vector2(0f, (noteSize.Y - iconSize) / 2f), iconSize);
        DrawOutlinedText(draw_list, note.Text, min + new Vector2(iconSize + gap, (noteSize.Y - textSize.Y) / 2f));
        return (min, min + noteSize);
    }

    private static void DrawOutlinedText(ImDrawListPtr draw_list, string text, Vector2 position)
    {
        var font = ImGui.GetFont();
        var fontSize = ImGui.GetFontSize();
        var outline = ImGui.GetColorU32(DotOutline);
        foreach (var direction in OutlineDirections)
        {
            draw_list.AddText(font, fontSize, position + (direction * PinNumberOutline * ImGuiHelpers.GlobalScale), outline, text);
        }

        draw_list.AddText(font, fontSize, position, ImGui.GetColorU32(PinNumberColor), text);
    }

    private static void DrawTooltip(IReadOnlyList<MapDot> dots)
    {
        using var tooltip = ImRaii.Tooltip();
        var lineHeight = ImGui.GetTextLineHeight();
        foreach (var dot in dots)
        {
            var hoveredPlayer = dot.Player;
            if (hoveredPlayer != null)
            {
                if (ListIconStrip.Draw(hoveredPlayer.ListIcons, hoveredPlayer.PlayerListNameColor, lineHeight, lineHeight))
                {
                    ImGui.SameLine();
                }

                PanelText.Colored(hoveredPlayer.PlayerListNameColor, hoveredPlayer.Name);
            }
            else
            {
                ImGui.TextUnformatted(dot.Name);
            }

            ImGui.SameLine();
            ImGui.TextDisabled(DateTimeOffset.FromUnixTimeMilliseconds(dot.Seen).ToLocalTime().ToString("t", CultureInfo.CurrentCulture));
        }
    }

    public void DrawMapPicker(uint territory_id, IReadOnlyList<MapDot> dots)
    {
        var defaultMap = MapOf(territory_id);
        if (defaultMap == null)
        {
            return;
        }

        var maps = MapsOf(territory_id);
        var shownMap = this.SelectedMap(territory_id, defaultMap.Value, dots);
        var selected = Math.Max(0, maps.FindIndex(m => m.RowId == shownMap.RowId));
        if (Dropdown.Draw(MapPickerKey, ref selected, maps.Select(MapName), (int)MapPickerWidth))
        {
            this.SelectedMapId = maps[selected].RowId;
            this.ResetView();
        }
    }

    #endregion

    #region Layout

    private float MapSize(Vector2 map_area)
    {
        return Math.Min(map_area.X, map_area.Y) * this.Zoom;
    }

    private Vector2 MapMin(Vector2 map_area, Vector2 map_area_min, float map_size)
    {
        var center = map_area / 2;
        var offset = center - (this.Focus * map_size);
        offset = new Vector2(Clamp(offset.X, map_area.X, map_size), Clamp(offset.Y, map_area.Y, map_size));
        this.Focus = (center - offset) / map_size;
        return map_area_min + offset;
    }

    private static float Clamp(float offset, float holder_length, float map_size)
    {
        return map_size <= holder_length ? (holder_length - map_size) / 2 : Math.Clamp(offset, holder_length - map_size, 0f);
    }

    private static Vector2 Pixel(Map map, float x, float z)
    {
        var scale = map.SizeFactor / SizeFactorScale;
        return new Vector2(((x + map.OffsetX) * scale) + HalfTexturePixels, ((z + map.OffsetY) * scale) + HalfTexturePixels);
    }

    private static Vector2 PlaceOf(Map shown_map, float x, float z, Vector2 map_min, float map_size)
    {
        return map_min + (Pixel(shown_map, x, z) * (map_size / TexturePixels));
    }

    public static Vector2? MapShareOf(uint territory_id, float x, float z)
    {
        var territoryMap = MapOf(territory_id);
        return territoryMap != null && IsOnMap(territoryMap.Value, x, z) ? Pixel(territoryMap.Value, x, z) / TexturePixels : null;
    }

    private static bool IsOnMap(Map map, float x, float z)
    {
        var pixel = Pixel(map, x, z);
        return pixel.X >= 0 && pixel.X <= TexturePixels && pixel.Y >= 0 && pixel.Y <= TexturePixels;
    }

    private static List<Vector2>? TrimForPins(List<Vector2> leg)
    {
        var clearance = PinSize * ImGuiHelpers.GlobalScale / 2f;
        if (Vector2.Distance(leg[0], leg[^1]) <= clearance * 2f)
        {
            return null;
        }

        var path = leg.ToList();
        path[0] = Toward(leg[0], leg[1], clearance);
        path[^1] = Toward(leg[^1], leg[^2], clearance);
        return path;
    }

    private static Vector2 Toward(Vector2 from, Vector2 to, float distance)
    {
        var length = Vector2.Distance(from, to);
        return length <= distance ? Vector2.Lerp(from, to, 0.5f) : from + ((to - from) / length * distance);
    }

    private static Vector2 LegNumberCenter(List<Vector2> path, float radius)
    {
        if (path.Count > 2)
        {
            return path[1];
        }

        var length = path.Zip(path.Skip(1))
                         .Sum(l => Vector2.Distance(l.First, l.Second));
        var (middle, direction) = Midway(path, length / 2f);
        var arrowHead = RouteArrowLength * ImGuiHelpers.GlobalScale;
        if (length >= (radius * 2f) + (arrowHead * 2f))
        {
            return middle;
        }

        var side = new Vector2(-direction.Y, direction.X);
        var upward = side.Y > 0f ? -side : side;
        return middle + (upward * (radius + (RouteArrowWidth * ImGuiHelpers.GlobalScale)));
    }

    private static (Vector2 Spot, Vector2 Direction) Midway(List<Vector2> path, float remaining)
    {
        foreach (var (from, to) in path.Zip(path.Skip(1)))
        {
            var length = Vector2.Distance(from, to);
            if (length > 0f && remaining <= length)
            {
                return (Vector2.Lerp(from, to, remaining / length), (to - from) / length);
            }

            remaining -= length;
        }

        return (path[^1], Vector2.UnitX);
    }

    public static IEnumerable<Vector2> NoteSpots(Vector2 pin_share)
    {
        return Enumerable.Range(1, NoteSamples)
                         .Select(s => pin_share + new Vector2(NoteReachShare * s / NoteSamples * (NoteGoesLeft(pin_share) ? -1f : 1f), 0f));
    }

    private static bool NoteGoesLeft(Vector2 pin_share) => pin_share.X > NoteFlipShare;

    #endregion

    #region Actions

    public void Reset()
    {
        this.ResetView();
        this.SelectedMapId = null;
    }

    private void ResetView()
    {
        this.Zoom = 1f;
        this.Focus = MapCenter;
    }

    public void FocusOn(uint territory_id, IReadOnlyList<Vector2> spots)
    {
        var shares = spots.Select(s => MapShareOf(territory_id, s.X, s.Y))
                          .OfType<Vector2>()
                          .ToList();
        if (shares.Count > 0)
        {
            var min = shares.Aggregate(Vector2.Min);
            var max = shares.Aggregate(Vector2.Max);
            var span = Math.Max(Math.Max(max.X - min.X, max.Y - min.Y), 1f / MaxZoom);
            this.Focus = (min + max) / 2f;
            this.Zoom = Math.Clamp(FocusShare / span, 1f, MaxZoom);
        }
    }

    private void DragWithMouse(Vector2 map_area)
    {
        if (ImGui.IsItemActivated())
        {
            this.PressedAt = ImGui.GetMousePos();
        }

        if (ImGui.IsItemActive())
        {
            this.Focus -= ImGui.GetIO().MouseDelta / this.MapSize(map_area);
        }
    }

    private void ZoomAtMouse(Vector2 map_area, Vector2 map_area_min, bool is_hovered)
    {
        var wheel = ImGui.GetIO().MouseWheel;
        if (!is_hovered || wheel == 0)
        {
            return;
        }

        var oldSize = this.MapSize(map_area);
        var oldMin = this.MapMin(map_area, map_area_min, oldSize);
        var mouse = ImGui.GetMousePos();
        var pointOnMap = (mouse - oldMin) / oldSize;

        this.Zoom = Math.Clamp(this.Zoom * MathF.Pow(ZoomStep, wheel), 1f, MaxZoom);
        var newSize = this.MapSize(map_area);
        var newMin = mouse - (pointOnMap * newSize);
        this.Focus = (map_area_min + (map_area / 2) - newMin) / newSize;
    }

    #endregion

    #region Loading

    public static bool CanDraw(uint territory_id) => MapOf(territory_id) != null;

    public static bool HasMapChoice(uint territory_id) => MapsOf(territory_id).Count > 1;

    private static Map? MapOf(uint territory_id) => Plugin.DataManager.GetExcelSheet<TerritoryType>().GetRowOrDefault(territory_id)?.Map.ValueNullable;

    private static List<Map> MapsOf(uint territory_id)
    {
        if (!MapsByTerritory.TryGetValue(territory_id, out var maps))
        {
            maps = Plugin.DataManager.GetExcelSheet<Map>()
                                     .Where(m => m.TerritoryType.RowId == territory_id)
                                     .OrderBy(m => m.RowId)
                                     .ToList();
            MapsByTerritory[territory_id] = maps;
        }

        return maps;
    }

    private static string MapName(Map map)
    {
        var subArea = map.PlaceNameSub.ValueNullable?.Name.ExtractText();
        return string.IsNullOrWhiteSpace(subArea) ? map.PlaceName.ValueNullable?.Name.ExtractText() ?? map.RowId.ToString(CultureInfo.CurrentCulture) : subArea;
    }

    private Map SelectedMap(uint territory_id, Map default_map, IReadOnlyList<MapDot> dots)
    {
        this.SelectedMapId ??= dots.GroupBy(d => MapIdOf(d, territory_id, default_map))
                                   .OrderByDescending(g => g.Count())
                                   .Select(g => (uint?)g.Key)
                                   .FirstOrDefault() ?? default_map.RowId;
        return MapsOf(territory_id).FirstOrDefault(m => m.RowId == this.SelectedMapId, default_map);
    }

    private static uint MapIdOf(MapDot dot, uint territory_id, Map default_map)
    {
        if (dot.MapId != null)
        {
            return dot.MapId.Value;
        }

        if (IsOnMap(default_map, dot.X, dot.Z))
        {
            return default_map.RowId;
        }

        return MapsOf(territory_id).Where(m => IsOnMap(m, dot.X, dot.Z))
                                   .Select(m => m.RowId)
                                   .DefaultIfEmpty(default_map.RowId)
                                   .First();
    }

    #endregion
}

public sealed record MapDot(int PlayerId, Player? Player, string Name, float X, float Z, long Seen, uint? MapId);

public sealed record MapPin(float X, float Z, string Label, uint IconId, string? Marker = null, PinNote? Note = null);

public sealed record PinNote(uint IconId, string Text, string Tooltip);
