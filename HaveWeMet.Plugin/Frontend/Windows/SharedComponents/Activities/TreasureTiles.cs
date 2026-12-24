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

public static class TreasureTiles
{
    #region Fields

    private const uint VaultOneiron = 1279;
    private const uint GymnasionAgonon = 1123;
    private const string VaultTilesPath = "bg/ex5/01_xkt_x6/cnt/x6c1/texture/x6c1_p0_mrk01_d.tex";
    private const string LevelFolder = "/level/";
    private const float TileGap = 4f;
    private const float PageTileScale = 3f;
    private const int MaxTilesPerLine = 6;
    private const float RimTrim = 0.05f;
    private const float CrossInset = 0.18f;
    private const float CrossWidth = 3f;
    private const float CrossOutlineWidth = 6f;

    #endregion

    #region Properties

    private static Vector4 CrossColor { get; } = new(1f, 1f, 1f, 1f);
    private static Vector4 CrossOutline { get; } = new(0f, 0f, 0f, 0.85f);
    private static TreasureSummonKind[] VaultTilesTopDown { get; } = [TreasureSummonKind.Failed, TreasureSummonKind.Abomination, TreasureSummonKind.Elder, TreasureSummonKind.Greater, TreasureSummonKind.Lesser];

    private static Dictionary<TreasureSummonKind, int> TileNumbers { get; } = new()
    {
        [TreasureSummonKind.Lesser] = 1,
        [TreasureSummonKind.Greater] = 2,
        [TreasureSummonKind.Elder] = 3,
        [TreasureSummonKind.Failed] = 4,
        [TreasureSummonKind.Abomination] = 5,
        [TreasureSummonKind.Shifted] = 6,
    };

    private static Dictionary<uint, uint> TileTerritories { get; } = [];

    #endregion

    #region Drawing

    public static RightPiece? Piece(uint territory_id, List<TreasureSummon> summons)
    {
        var rooms = summons.Where(HasTile)
                           .ToList();
        if (rooms.Count == 0)
        {
            return null;
        }

        var tileSize = RowText.Height * PageTileScale;
        var lines = SplitIntoLines(rooms);
        float titleWidth;
        using (Plugin.Fonts.InvocationsTitle.Push())
        {
            titleWidth = ImGui.CalcTextSize(Language.TreasureInvocations).X;
        }

        var tilesWidth = lines.Max(l => TilesWidth(l.Count, tileSize));
        var reach = Math.Max(tilesWidth, titleWidth) / 2f;
        return new RightPiece(reach, reach, 1f, c => DrawInvocations(territory_id, lines, c, titleWidth, tileSize), PushesRowsBelow: true);
    }

    private static void DrawInvocations(uint territory_id, List<List<TreasureSummon>> lines, float center, float title_width, float tile_size)
    {
        ImGui.SetCursorPosX(center - (title_width / 2f));
        using (Plugin.Fonts.InvocationsTitle.Push())
        using (ImRaii.PushColor(ImGuiCol.Text, Plugin.Glass.Look.Accent.ToAbgr()))
        {
            ImGui.TextUnformatted(Language.TreasureInvocations);
        }

        foreach (var line in lines)
        {
            ImGui.SetCursorPosX(center - (TilesWidth(line.Count, tile_size) / 2f));
            DrawTiles(territory_id, line, tile_size);
        }
    }

    public static void DrawRooms(uint territory_id, List<TreasureSummon> summons, int? chamber_reached)
    {
        var rooms = summons.Where(HasTile)
                           .ToList();
        if (rooms.Count == 0)
        {
            RowText.Draw(ChamberText(chamber_reached));
        }
        else
        {
            DrawTiles(territory_id, rooms, RowText.Height);
        }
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

    private static void DrawTile(uint territory_id, TreasureSummon summon, float tile_width)
    {
        var tileSize = new Vector2(tile_width, tile_width);
        var min = ImGui.GetCursorScreenPos();
        var path = territory_id == VaultOneiron ? VaultTilesPath : CirclePath(TileTerritory(territory_id), TileNumbers[summon.Kind]);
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

    // A dungeon without floor tiles of its own borrows the Gymnasion Agonon's.
    private static uint TileTerritory(uint territory_id)
    {
        if (!TileTerritories.TryGetValue(territory_id, out var tileTerritoryId))
        {
            tileTerritoryId = Plugin.DataManager.FileExists(CirclePath(territory_id, 1)) ? territory_id : GymnasionAgonon;
            TileTerritories[territory_id] = tileTerritoryId;
        }

        return tileTerritoryId;
    }

    private static string CirclePath(uint territory_id, int tile_number)
    {
        var level = Plugin.DataManager.GetExcelSheet<TerritoryType>().GetRowOrDefault(territory_id)?.Bg.ExtractText() ?? string.Empty;
        var parts = level.Split(LevelFolder);
        return $"bg/{parts[0]}/texture/{parts[^1]}_a1_mrk{tile_number}1_d.tex";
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

    private static string NameOf(TreasureSummon summon)
    {
        var summonName = Plugin.DataManager.GetExcelSheet<BNpcName>().GetRowOrDefault(summon.NameId)?.Singular.ExtractText() ?? string.Empty;
        return summonName.Length == 0 ? Language.Unknown : DefaultTagCatalog.CapitalizeFirst(summonName);
    }

    #endregion

    #region Layout

    public static float RoomsWidth(List<TreasureSummon> summons, int? chamber_reached)
    {
        var count = summons.Count(HasTile);
        return count == 0 ? RowText.Width(ChamberText(chamber_reached)) : TilesWidth(count, RowText.Height);
    }

    private static List<List<TreasureSummon>> SplitIntoLines(List<TreasureSummon> rooms)
    {
        if (rooms.Count <= MaxTilesPerLine)
        {
            return [rooms];
        }

        var firstLineCount = (rooms.Count + 1) / 2;
        if (rooms[firstLineCount - 1].IsDrivenOff)
        {
            firstLineCount--;
        }

        return [rooms[..firstLineCount], rooms[firstLineCount..]];
    }

    private static float TilesWidth(int count, float tile_size)
    {
        return (count * tile_size) + ((count - 1) * TileGap * ImGuiHelpers.GlobalScale);
    }

    #endregion

    #region Helpers

    private static bool HasTile(TreasureSummon summon) => TileNumbers.ContainsKey(summon.Kind);

    private static string ChamberText(int? chamber_reached) => chamber_reached?.ToString(CultureInfo.CurrentCulture) ?? string.Empty;

    #endregion
}
