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

public sealed record MapDot(int PlayerId, Player? Player, string Name, float X, float Z, long Seen, uint? MapId);

public sealed record MapPin(float X, float Z, string Label, uint IconId, string? Marker = null, PinNote? Note = null);

public sealed record PinNote(uint IconId, string Text, string Tooltip);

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
    private static readonly Vector4 LegNumberColor = new(1f, 1f, 1f, 1f);
    private const float RouteOutlineWidth = 1.5f;
    private const float RouteArrowLength = 13f;
    private const float RouteArrowWidth = 13f;
    private static readonly Vector4 RouteColor = new(0.85f, 0.2f, 0.25f, 1f);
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

    #endregion

    #region Methods

    public static bool CanDraw(uint territory_id)
    {
        return MapOf(territory_id) != null;
    }

    public void Reset()
    {
        this.ResetView();
        this.SelectedMapId = null;
    }

    public void FocusOn(uint territory_id, IReadOnlyList<Vector2> spots)
    {
        var shares = spots.Select(s => MapShareOf(territory_id, s.X, s.Y))
                          .OfType<Vector2>()
                          .ToList();
        if (shares.Count == 0)
        {
            return;
        }

        var min = shares.Aggregate(Vector2.Min);
        var max = shares.Aggregate(Vector2.Max);
        var span = Math.Max(Math.Max(max.X - min.X, max.Y - min.Y), 1f / MaxZoom);
        this.Focus = (min + max) / 2f;
        this.Zoom = Math.Clamp(FocusShare / span, 1f, MaxZoom);
    }

    private void ResetView()
    {
        this.Zoom = 1f;
        this.Focus = MapCenter;
    }

    public static Vector2? MapShareOf(uint territory_id, float x, float z)
    {
        if (MapOf(territory_id) is not { } map ||
            !IsOnMap(map, x, z))
        {
            return null;
        }

        return Pixel(map, x, z) / TexturePixels;
    }

    public void Draw(string id, uint territory_id, IReadOnlyList<MapDot> dots, Action<int> open_player, IReadOnlyList<MapPin>? pins = null, Action<Vector2, float>? draw_stamps = null, IReadOnlyList<RouteLeg>? route = null)
    {
        if (MapOf(territory_id) is not { } defaultMap)
        {
            return;
        }

        var map = this.SelectedMap(territory_id, defaultMap, dots);
        var mapDots = dots.Where(d => MapIdOf(d, territory_id, defaultMap) == map.RowId)
                          .ToList();
        var holder = HolderSize();
        if (holder.X <= 0 ||
            holder.Y <= 0)
        {
            return;
        }

        using var child = ImRaii.Child(id, holder, false, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
        if (!child.Success)
        {
            return;
        }

        var holderMin = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton($"{id}_Surface", holder);
        var isHovered = ImGui.IsItemHovered();
        this.Pan(holder);
        this.ZoomAtMouse(holder, holderMin, isHovered);

        var mapSize = this.MapSize(holder);
        var mapMin = this.MapMin(holder, holderMin, mapSize);
        var texture = Plugin.TextureProvider.GetFromGame(TexturePath(map)).GetWrapOrEmpty();
        var drawList = ImGui.GetWindowDrawList();
        drawList.AddImage(texture.Handle, mapMin, mapMin + new Vector2(mapSize, mapSize));
        if (map.RowId == defaultMap.RowId)
        {
            draw_stamps?.Invoke(mapMin, mapSize);
        }

        Vector2 PlaceOf(Vector2 spot) { return mapMin + (Pixel(map, spot.X, spot.Y) * (mapSize / TexturePixels)); }

        var positions = mapDots.Select(d => (Dot: d, Position: mapMin + Pixel(map, d.X, d.Z) * (mapSize / TexturePixels)))
                               .ToList();
        DrawDots(drawList, positions.Select(e => e.Position));
        var pinPositions = (pins ?? []).Where(p => IsOnMap(map, p.X, p.Z))
                                       .Select(p => (Pin: p, Position: mapMin + Pixel(map, p.X, p.Z) * (mapSize / TexturePixels)))
                                       .ToList();
        if (map.RowId == defaultMap.RowId)
        {
            DrawRoute(drawList, (route ?? []).Select(l => l.Points.Select(PlaceOf)
                                                                  .ToList())
                                             .ToList());
        }

        DrawPins(pinPositions);
        var notes = pinPositions.Where(e => e.Pin.Note != null)
                                .Select(e => (Note: e.Pin.Note!, Bounds: DrawNote(drawList, e.Pin.Note!, e.Position, NoteGoesLeft(Pixel(map, e.Pin.X, e.Pin.Z) / TexturePixels))))
                                .ToList();
        if (!isHovered)
        {
            return;
        }

        var mouse = ImGui.GetMousePos();
        var pinRadius = PinSize * ImGuiHelpers.GlobalScale / 2;
        var hoveredNote = notes.FirstOrDefault(e => ImGui.IsMouseHoveringRect(e.Bounds.Min, e.Bounds.Max))
                               .Note;
        if (hoveredNote != null)
        {
            ImGui.SetTooltip(hoveredNote.Tooltip);
            return;
        }

        var hoveredPins = pinPositions.Where(e => Vector2.Distance(e.Position, mouse) <= pinRadius)
                                      .Select(e => e.Pin.Label)
                                      .Distinct()
                                      .ToList();
        if (hoveredPins.Count > 0)
        {
            ImGui.SetTooltip(string.Join('\n', hoveredPins));
            return;
        }

        var hovered = positions.Where(e => Vector2.Distance(e.Position, mouse) <= HoverRadius * ImGuiHelpers.GlobalScale)
                               .Select(e => e.Dot)
                               .ToList();
        if (hovered.Count == 0)
        {
            return;
        }

        DrawTooltip(hovered);
        if (this.WasClicked())
        {
            open_player(hovered[0].PlayerId);
        }
    }

    public static bool HasMapChoice(uint territory_id)
    {
        return MapsOf(territory_id).Count > 1;
    }

    public void DrawMapPicker(uint territory_id, IReadOnlyList<MapDot> dots)
    {
        if (MapOf(territory_id) is not { } defaultMap)
        {
            return;
        }

        var maps = MapsOf(territory_id);
        var current = this.SelectedMap(territory_id, defaultMap, dots);
        var selected = Math.Max(0, maps.FindIndex(map => map.RowId == current.RowId));
        if (!Helper.Combo(MapPickerKey, ref selected, maps.Select(MapName), (int)MapPickerWidth, false, false))
        {
            return;
        }

        this.SelectedMapId = maps[selected].RowId;
        this.ResetView();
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
        if (dot.MapId is { } savedMapId)
        {
            return savedMapId;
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

    private static bool IsOnMap(Map map, float x, float z)
    {
        var pixel = Pixel(map, x, z);
        return pixel.X is >= 0 and <= TexturePixels &&
               pixel.Y is >= 0 and <= TexturePixels;
    }

    private static List<Map> MapsOf(uint territory_id)
    {
        if (MapsByTerritory.TryGetValue(territory_id, out var maps))
        {
            return maps;
        }

        maps = Plugin.DataManager.GetExcelSheet<Map>().Where(m => m.TerritoryType.RowId == territory_id)
                                                      .OrderBy(m => m.RowId)
                                                      .ToList();
        MapsByTerritory[territory_id] = maps;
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

    private static float FitSize(Vector2 holder)
    {
        return Math.Min(holder.X, holder.Y);
    }

    private float MapSize(Vector2 holder)
    {
        return FitSize(holder) * this.Zoom;
    }

    private Vector2 MapMin(Vector2 holder, Vector2 holder_min, float map_size)
    {
        var center = holder / 2;
        var offset = center - this.Focus * map_size;
        offset = new Vector2(Clamp(offset.X, holder.X, map_size), Clamp(offset.Y, holder.Y, map_size));
        this.Focus = (center - offset) / map_size;
        return holder_min + offset;
    }

    private static float Clamp(float offset, float holder_length, float map_size)
    {
        return map_size <= holder_length ? (holder_length - map_size) / 2 : Math.Clamp(offset, holder_length - map_size, 0f);
    }

    private void Pan(Vector2 holder)
    {
        if (ImGui.IsItemActivated())
        {
            this.PressedAt = ImGui.GetMousePos();
        }

        if (!ImGui.IsItemActive())
        {
            return;
        }

        var delta = ImGui.GetIO().MouseDelta;
        if (delta != Vector2.Zero)
        {
            this.Focus -= delta / this.MapSize(holder);
        }
    }

    private void ZoomAtMouse(Vector2 holder, Vector2 holder_min, bool is_hovered)
    {
        var wheel = ImGui.GetIO().MouseWheel;
        if (!is_hovered ||
            wheel == 0)
        {
            return;
        }

        var oldSize = this.MapSize(holder);
        var oldMin = this.MapMin(holder, holder_min, oldSize);
        var mouse = ImGui.GetMousePos();
        var pointOnMap = (mouse - oldMin) / oldSize;

        this.Zoom = Math.Clamp(this.Zoom * MathF.Pow(ZoomStep, wheel), 1f, MaxZoom);
        var newSize = this.MapSize(holder);
        var newMin = mouse - pointOnMap * newSize;
        this.Focus = (holder_min + holder / 2 - newMin) / newSize;
    }

    private bool WasClicked()
    {
        return ImGui.IsItemDeactivated() &&
               Vector2.Distance(this.PressedAt, ImGui.GetMousePos()) <= ClickSlop * ImGuiHelpers.GlobalScale;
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
        foreach (var (leg, index) in legs.Select((l, i) => (l, i)))
        {
            if (TrimForPins(leg) is not { } path)
            {
                continue;
            }

            DrawPath(draw_list, path, RouteOutlineWidth, DotOutline);
            DrawPath(draw_list, path, 0f, RouteColor);
            if (legs.Count > 1)
            {
                DrawLegNumber(draw_list, path, index + 1);
            }
        }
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

    private static void DrawPath(ImDrawListPtr draw_list, List<Vector2> path, float outline, Vector4 color)
    {
        var width = (RouteWidth + (outline * 2f)) * ImGuiHelpers.GlobalScale;
        var packed = ImGui.GetColorU32(color);
        for (var i = 0; i < path.Count - 2; i++)
        {
            draw_list.AddLine(path[i], path[i + 1], packed, width);
            draw_list.AddCircleFilled(path[i + 1], width / 2f, packed);
        }

        DrawArrow(draw_list, path[^2], path[^1], Vector2.Normalize(path[^1] - path[^2]), outline, color);
    }

    private static void DrawLegNumber(ImDrawListPtr draw_list, List<Vector2> path, int number)
    {
        var text = number.ToString(CultureInfo.CurrentCulture);
        var textSize = ImGui.CalcTextSize(text);
        var radius = (Math.Max(textSize.X, textSize.Y) / 2f) + (LegNumberPadding * ImGuiHelpers.GlobalScale);
        var center = LegNumberCenter(path, radius);
        draw_list.AddCircleFilled(center, radius + (RouteOutlineWidth * ImGuiHelpers.GlobalScale), ImGui.GetColorU32(DotOutline));
        draw_list.AddCircleFilled(center, radius, ImGui.GetColorU32(RouteColor));
        draw_list.AddText(center - (textSize / 2f), ImGui.GetColorU32(LegNumberColor), text);
    }

    private static Vector2 LegNumberCenter(List<Vector2> path, float radius)
    {
        var bends = path.Count > 2;
        if (bends)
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
            if (length > 0f &&
                remaining <= length)
            {
                return (Vector2.Lerp(from, to, remaining / length), (to - from) / length);
            }

            remaining -= length;
        }

        return (path[^1], Vector2.UnitX);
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

    private static void DrawPins(IEnumerable<(MapPin Pin, Vector2 Position)> pins)
    {
        var size = PinSize * ImGuiHelpers.GlobalScale;
        foreach (var (pin, position) in pins)
        {
            Helper.DrawGameIcon(pin.IconId, position - new Vector2(size, size) / 2, size);
            if (pin.Marker != null)
            {
                DrawPinMarker(pin.Marker, position - new Vector2(0f, size / 2));
            }
        }
    }

    public static IEnumerable<Vector2> NoteSpots(Vector2 pin_share)
    {
        return Enumerable.Range(1, NoteSamples)
                         .Select(s => pin_share + new Vector2(NoteReachShare * s / NoteSamples * (NoteGoesLeft(pin_share) ? -1f : 1f), 0f));
    }

    private static bool NoteGoesLeft(Vector2 pin_share)
    {
        return pin_share.X > NoteFlipShare;
    }

    private static (Vector2 Min, Vector2 Max) DrawNote(ImDrawListPtr draw_list, PinNote note, Vector2 pin, bool goes_left)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var iconSize = NoteIconSize * scale;
        var gap = NoteGap * scale;
        var textSize = ImGui.CalcTextSize(note.Text);
        var size = new Vector2(iconSize + gap + textSize.X, Math.Max(iconSize, textSize.Y));
        var pinEdge = (PinSize * scale / 2f) + gap;
        var min = new Vector2(goes_left ? pin.X - pinEdge - size.X : pin.X + pinEdge, pin.Y - (size.Y / 2f));
        Helper.DrawGameIcon(note.IconId, min + new Vector2(0f, (size.Y - iconSize) / 2f), iconSize);
        DrawOutlinedText(draw_list, note.Text, min + new Vector2(iconSize + gap, (size.Y - textSize.Y) / 2f));
        return (min, min + size);
    }

    private static void DrawPinMarker(string marker, Vector2 bottom_center)
    {
        using var handle = Plugin.Fonts.Heading.Push();
        var textSize = ImGui.CalcTextSize(marker);
        DrawOutlinedText(ImGui.GetWindowDrawList(), marker, bottom_center - new Vector2(textSize.X / 2, textSize.Y));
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
            if (dot.Player is { } player)
            {
                if (ListIconStrip.Draw(player.ListIcons, player.PlayerListNameColor, lineHeight, lineHeight))
                {
                    ImGui.SameLine();
                }

                Helper.TextColored(player.PlayerListNameColor, player.Name);
            }
            else
            {
                ImGui.TextUnformatted(dot.Name);
            }

            ImGui.SameLine();
            ImGui.TextDisabled(TimeOf(dot.Seen));
        }
    }

    private static string TimeOf(long unix_milliseconds)
    {
        return DateTimeOffset.FromUnixTimeMilliseconds(unix_milliseconds).ToLocalTime().ToString("t", CultureInfo.CurrentCulture);
    }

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

    private static Map? MapOf(uint territory_id)
    {
        return Plugin.DataManager.GetExcelSheet<TerritoryType>().GetRowOrDefault(territory_id)?.Map.ValueNullable;
    }

    #endregion
}
