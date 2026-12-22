using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Glasswork.Backend;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public static class TreasureTiles
{
    #region Fields

    private const uint VaultOneiron = 1279;
    private const string VaultTilesPath = "bg/ex5/01_xkt_x6/cnt/x6c1/texture/x6c1_p0_mrk01_d.tex";
    private const string LevelFolder = "/level/";
    private const float TileGap = 4f;
    private const float PageTileScale = 3f;
    private const int PageTilesPerRow = 6;
    private const float RimTrim = 0.05f;
    private const float CrossInset = 0.18f;
    private const float CrossWidth = 3f;
    private const float CrossOutlineWidth = 6f;
    private static readonly Vector4 CrossColor = new(1f, 1f, 1f, 1f);
    private static readonly Vector4 CrossOutline = new(0f, 0f, 0f, 0.85f);
    private static readonly TreasureSummonKind[] VaultTilesTopDown = [TreasureSummonKind.Failed, TreasureSummonKind.Abomination, TreasureSummonKind.Elder, TreasureSummonKind.Greater, TreasureSummonKind.Lesser];
    private static readonly Dictionary<TreasureSummonKind, int> TileNumbers = new()
    {
        [TreasureSummonKind.Lesser] = 1,
        [TreasureSummonKind.Greater] = 2,
        [TreasureSummonKind.Elder] = 3,
        [TreasureSummonKind.Failed] = 4,
        [TreasureSummonKind.Abomination] = 5,
        [TreasureSummonKind.Shifted] = 6,
    };

    #endregion

    #region Methods

    public static RightPiece? Piece(uint territory_id, List<TreasureSummon> summons)
    {
        var rooms = summons.Where(HasTile)
                           .ToList();
        if (rooms.Count == 0)
        {
            return null;
        }

        var tileSize = DefaultTagLabel.RowHeight * PageTileScale;
        var tilesWidth = TilesWidth(Math.Min(rooms.Count, PageTilesPerRow), tileSize);
        float titleWidth;
        using (Plugin.Fonts.InvocationsTitle.Push())
        {
            titleWidth = ImGui.CalcTextSize(Language.TreasureInvocations).X;
        }

        var reach = Math.Max(tilesWidth, titleWidth) / 2f;
        return new RightPiece(reach, reach, 1f, center =>
        {
            ImGui.SetCursorPosX(center - (titleWidth / 2f));
            using (Plugin.Fonts.InvocationsTitle.Push())
            using (ImRaii.PushColor(ImGuiCol.Text, Plugin.Glass.Look.Accent.ToAbgr()))
            {
                ImGui.TextUnformatted(Language.TreasureInvocations);
            }

            foreach (var line in rooms.Chunk(PageTilesPerRow))
            {
                ImGui.SetCursorPosX(center - (tilesWidth / 2f));
                DrawTiles(territory_id, line, tileSize);
            }
        }, PushesRowsBelow: true);
    }

    public static float RoomsWidth(List<TreasureSummon> summons, int? chamber_reached)
    {
        var count = summons.Count(HasTile);
        if (count == 0)
        {
            return DefaultTagLabel.TextWidth(ChamberText(chamber_reached));
        }

        return TilesWidth(count, DefaultTagLabel.RowHeight);
    }

    public static void DrawRooms(uint territory_id, List<TreasureSummon> summons, int? chamber_reached)
    {
        var rooms = summons.Where(HasTile)
                           .ToList();
        if (rooms.Count == 0)
        {
            DefaultTagLabel.Text(ChamberText(chamber_reached));
            return;
        }

        DrawTiles(territory_id, rooms, DefaultTagLabel.RowHeight);
    }

    private static float TilesWidth(int count, float tile_size)
    {
        return (count * tile_size) + ((count - 1) * TileGap * ImGuiHelpers.GlobalScale);
    }

    private static void DrawTiles(uint territory_id, IReadOnlyList<TreasureSummon> rooms, float tile_size)
    {
        var top = ImGui.GetCursorPosY();
        for (var index = 0; index < rooms.Count; index++)
        {
            if (index > 0)
            {
                ImGui.SameLine(0f, TileGap * ImGuiHelpers.GlobalScale);
                ImGui.SetCursorPosY(top);
            }

            DrawTile(territory_id, rooms[index], tile_size);
        }
    }

    private static string NameOf(TreasureSummon summon)
    {
        var summonName = Plugin.DataManager.GetExcelSheet<BNpcName>().GetRowOrDefault(summon.NameId)?.Singular.ExtractText() ?? string.Empty;
        return summonName.Length == 0 ? Language.Unknown : DefaultTagCatalog.CapitalizeFirst(summonName);
    }

    private static bool HasTile(TreasureSummon summon)
    {
        return TileNumbers.ContainsKey(summon.Kind);
    }

    private static string ChamberText(int? chamber_reached)
    {
        return chamber_reached?.ToString(CultureInfo.CurrentCulture) ?? string.Empty;
    }

    private static void DrawTile(uint territory_id, TreasureSummon summon, float tile_width)
    {
        var tileSize = new Vector2(tile_width, tile_width);
        var min = ImGui.GetCursorScreenPos();
        var path = territory_id == VaultOneiron ? VaultTilesPath : CirclePath(territory_id, TileNumbers[summon.Kind]);
        var texture = Plugin.TextureProvider.GetFromGame(path).GetWrapOrEmpty();
        var top = new Vector2(RimTrim, RimTrim);
        var bottom = Vector2.One - top;
        if (territory_id == VaultOneiron)
        {
            var share = 1f / VaultTilesTopDown.Length;
            var index = Math.Max(Array.IndexOf(VaultTilesTopDown, summon.Kind), 0);
            top = new Vector2(0f, index * share);
            bottom = new Vector2(1f, (index + 1) * share);
        }

        ImGui.GetWindowDrawList().AddImageRounded(texture.Handle, min, min + tileSize, top, bottom, uint.MaxValue, tileSize.X / 2f);
        if (summon.IsDrivenOff)
        {
            DrawCross(min, tileSize.X, CrossOutline, CrossOutlineWidth);
            DrawCross(min, tileSize.X, CrossColor, CrossWidth);
        }

        ImGui.Dummy(tileSize);
        if (ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(min, min + tileSize))
        {
            var format = summon.IsDrivenOff ? Language.TreasureTileDrivenOffHover : Language.TreasureTileHover;
            ImGui.SetTooltip(string.Format(format, TypeOf(summon.Kind), NameOf(summon)));
        }
    }

    private static void DrawCross(Vector2 min, float cross_size, Vector4 color, float line_width)
    {
        var near = cross_size * CrossInset;
        var far = cross_size - near;
        var drawList = ImGui.GetWindowDrawList();
        var packed = ImGui.GetColorU32(color);
        var thickness = line_width * ImGuiHelpers.GlobalScale;
        drawList.AddLine(min + new Vector2(near, near), min + new Vector2(far, far), packed, thickness);
        drawList.AddLine(min + new Vector2(far, near), min + new Vector2(near, far), packed, thickness);
    }

    private static string CirclePath(uint territory_id, int tile_number)
    {
        var level = Plugin.DataManager.GetExcelSheet<TerritoryType>().GetRowOrDefault(territory_id)?.Bg.ExtractText() ?? string.Empty;
        var parts = level.Split(LevelFolder);
        return $"bg/{parts[0]}/texture/{parts[^1]}_a1_mrk{tile_number}1_d.tex";
    }

    private static string TypeOf(TreasureSummonKind kind)
    {
        return kind switch
        {
            TreasureSummonKind.Failed => Language.TreasureSummonFailed,
            TreasureSummonKind.Lesser => Language.TreasureSummonLesser,
            TreasureSummonKind.Greater => Language.TreasureSummonGreater,
            TreasureSummonKind.Elder => Language.TreasureSummonElder,
            TreasureSummonKind.Abomination => Language.TreasureSummonAbomination,
            TreasureSummonKind.Shifted => Language.TreasureSummonShifted,
            _ => string.Empty,
        };
    }

    #endregion
}
