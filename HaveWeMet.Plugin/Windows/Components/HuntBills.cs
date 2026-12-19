using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public static class HuntBills
{
    #region Fields

    private const float BillHeight = 300f;
    private const float BillGap = 14f;
    private const float MapBillWidth = 0.22f;
    private const float MapBillMaxHeight = 0.3f;
    private const float MapBillGap = 0.012f;
    private const float MapEdgeGap = 0.02f;
    private const float MarkerClearance = 0.02f;
    private const float HighResolutionScale = 2f;
    private const float SealWidthShare = 0.3f;
    private const float SealMaxHeightShare = 0.42f;
    private const float LongNameScale = 0.85f;
    private const float MaxNameWidthShare = 0.85f;
    private const string RankSuffix = " Rank";
    private const string MinionRank = "B Rank";
    private const string WidestRank = "SS Rank";
    private static readonly Vector4 InkColor = new(0.2f, 0.12f, 0.05f, 1f);
    private static readonly Vector4 RankColor = new(0.55f, 0.07f, 0.05f, 1f);
    private static readonly Region DefaultPortraitFrame = new(0.13f, 0.128f, 0.74f, 0.55f);
    private static readonly Poster[] Posters =
    [
        new("ui/uld/Mobhunt_hr1.tex", new Region(0, 0, 308, 352), new Region(616, 0, 32, 120), 0.217f, 0.383f, 0.37f, SealRight: 0.14f, PortraitFrame: new Region(0.1f, 0.165f, 0.8f, 0.36f)),
        new("ui/uld/Mobhunt2_hr1.tex", new Region(308, 0, 308, 416), new Region(616, 0, 56, 120), 0.3f, 0.49f, 0.29f, BillTurn: Turn.Clockwise, SealTurn: Turn.CounterClockwise, NameWidth: 0.51f, FullWidthName: "The Pale Rider", SealBottom: 0.12f, PortraitFrame: new Region(0.275f, 0.27f, 0.45f, 0.46f)),
        new("ui/uld/Mobhunt3_hr1.tex", new Region(308, 0, 308, 416), new Region(616, 0, 56, 120), 0.225f, 0.38f, 0.42f, SealRight: 0.325f, SealTurn: Turn.CounterClockwise, NameWidth: 0.76f, FullWidthName: "Salt and Light", NameShift: -0.025f, SealBottom: 0.12f, SealScale: 1.5f, PortraitFrame: new Region(0.122f, 0.195f, 0.72f, 0.33f)),
        new("ui/uld/MobHunt4_hr1.tex", new Region(310, 0, 310, 310), new Region(112, 310, 72, 72), 0.275f, 0.48f, 0.375f, PortraitFrame: new Region(0.13f, 0.235f, 0.74f, 0.51f)),
        new("ui/uld/MobHunt5_hr1.tex", new Region(308, 0, 308, 392), new Region(616, 0, 34, 120), 0.24f, 0.42f, 0.37f, PortraitFrame: new Region(0.145f, 0.19f, 0.71f, 0.465f)),
        new("ui/uld/MobHunt6_hr1.tex", new Region(308, 0, 308, 392), new Region(616, 0, 72, 72), 0.2f, 0.4f, 0.42f),
    ];

    #endregion

    #region Methods

    public static (List<MapBill> Placed, List<HuntTrainMark> Unplaced) PlaceOnMap(IReadOnlyList<HuntTrainMark> marks, IReadOnlyList<Vector2> markers, IReadOnlyList<Vector2> aetherytes, IReadOnlyList<Vector2> path, Func<HuntTrainMark, Vector2?> spot_of)
    {
        var placed = new List<MapBill>();
        var unplaced = new List<HuntTrainMark>();
        var taken = new HashSet<int>();
        foreach (var mark in marks)
        {
            if (spot_of(mark) is not { } spot)
            {
                unplaced.Add(mark);
                continue;
            }

            var size = MapBillSize(PosterOf(mark.TerritoryId));
            var slots = MapSlots(size);
            var best = Enumerable.Range(0, slots.Count)
                                 .Where(i => !taken.Contains(i) &&
                            !markers.Any(m => Covers(slots[i], size, m)))
                                 .OrderBy(i => aetherytes.Any(a => Covers(slots[i], size, a)))
                                 .ThenBy(i => path.Any(p => Covers(slots[i], size, p)))
                                 .ThenBy(i => Vector2.Distance(slots[i] + (size / 2f), spot))
                                 .Select(i => (int?)i)
                                 .FirstOrDefault();
            if (best is not { } slot)
            {
                unplaced.Add(mark);
                continue;
            }

            taken.Add(slot);
            placed.Add(new MapBill(mark, slots[slot], size));
        }

        return (placed, unplaced);
    }

    public static void DrawOnMap(IReadOnlyList<MapBill> bills, Vector2 map_min, float map_size)
    {
        foreach (var bill in bills)
        {
            DrawBill(PosterOf(bill.Mark.TerritoryId), bill.Mark, map_min + (bill.Min * map_size), bill.Size * map_size);
        }
    }

    private static Vector2 MapBillSize(Poster poster)
    {
        var width = Math.Min(MapBillWidth, MapBillMaxHeight * poster.Aspect);
        return new Vector2(width, width / poster.Aspect);
    }

    private static List<Vector2> MapSlots(Vector2 size)
    {
        var left = MapEdgeGap;
        var right = 1f - MapEdgeGap - size.X;
        var top = MapEdgeGap;
        var bottom = 1f - MapEdgeGap - size.Y;
        var step = size.X + MapBillGap;
        return
        [
            new(left, top), new(left + step, top), new(right, top), new(right - step, top),
            new(left, bottom), new(left + step, bottom), new(right, bottom), new(right - step, bottom),
        ];
    }

    private static bool Covers(Vector2 min, Vector2 size, Vector2 marker)
    {
        return marker.X >= min.X - MarkerClearance &&
               marker.X <= min.X + size.X + MarkerClearance &&
               marker.Y >= min.Y - MarkerClearance &&
               marker.Y <= min.Y + size.Y + MarkerClearance;
    }

    public static void Draw(IReadOnlyList<HuntTrainMark> marks, float scale = 1f)
    {
        if (marks.Count == 0)
        {
            return;
        }

        var height = BillHeight * scale * ImGuiHelpers.GlobalScale;
        var gap = BillGap * ImGuiHelpers.GlobalScale;
        var bills = marks.Select(m => (Mark: m, Poster: PosterOf(m.TerritoryId)))
                         .ToList();
        var available = Math.Max(ImGui.GetContentRegionAvail().X, height);
        var origin = ImGui.GetCursorScreenPos();
        var top = origin.Y;
        foreach (var row in Rows(bills, height, gap, available))
        {
            var rowWidth = row.Sum(b => SizeOf(b.Poster, height).X) + (gap * (row.Count - 1));
            var rowHeight = row.Max(b => SizeOf(b.Poster, height).Y);
            var left = origin.X + ((available - rowWidth) / 2f);
            foreach (var bill in row)
            {
                var size = SizeOf(bill.Poster, height);
                DrawBill(bill.Poster, bill.Mark, new Vector2(left, top + ((rowHeight - size.Y) / 2f)), size);
                left += size.X + gap;
            }

            top += rowHeight + gap;
        }

        ImGui.Dummy(new Vector2(available, top - origin.Y - gap));
    }

    private static List<List<(HuntTrainMark Mark, Poster Poster)>> Rows(List<(HuntTrainMark Mark, Poster Poster)> bills, float height, float gap, float available)
    {
        var rows = new List<List<(HuntTrainMark Mark, Poster Poster)>>();
        var row = new List<(HuntTrainMark Mark, Poster Poster)>();
        var rowWidth = 0f;
        foreach (var bill in bills)
        {
            var width = SizeOf(bill.Poster, height).X;
            if (row.Count > 0 &&
                rowWidth + gap + width > available)
            {
                rows.Add(row);
                row = [];
                rowWidth = 0f;
            }

            rowWidth += (row.Count > 0 ? gap : 0f) + width;
            row.Add(bill);
        }

        rows.Add(row);
        return rows;
    }

    private static Vector2 SizeOf(Poster poster, float height)
    {
        var evenHeight = height * MathF.Sqrt(Posters[^1].Aspect / poster.Aspect);
        return new Vector2(evenHeight * poster.Aspect, evenHeight);
    }

    private static Poster PosterOf(uint territory_id)
    {
        var expansion = Plugin.DataManager.GetExcelSheet<TerritoryType>().GetRowOrDefault(territory_id)?.ExVersion.RowId ?? 0;
        return Posters[Math.Min((int)expansion, Posters.Length - 1)];
    }

    private static void DrawBill(Poster poster, HuntTrainMark mark, Vector2 min, Vector2 size)
    {
        DrawBill(poster, HuntMarks.Name(mark.MarkId), HuntMarks.RankOf(mark.MarkId), HuntMarks.NameId(mark.MarkId), min, size);
        if (ImGui.IsWindowHovered() &&
            ImGui.IsMouseHoveringRect(min, min + size))
        {
            ImGui.SetTooltip(HuntDescriptions.Of(mark));
        }
    }

    private static void DrawBill(Poster poster, string name, HuntRank? rank, uint name_id, Vector2 min, Vector2 size)
    {
        var texture = Plugin.TextureProvider.GetFromGame(poster.TexturePath).GetWrapOrEmpty();
        if (texture.Size.X <= 0 ||
            texture.Size.Y <= 0)
        {
            return;
        }

        var drawList = ImGui.GetWindowDrawList();
        DrawRegion(drawList, texture, poster.Bill, min, size, poster.BillTurn);
        if (!DrawPortrait(drawList, name_id, min, size, poster))
        {
            DrawName(drawList, name, min, size, poster);
        }

        DrawRank(drawList, rank, min, size, poster);
        var sealHeight = Math.Min(size.X * SealWidthShare / poster.SealAspect, size.Y * SealMaxHeightShare) * poster.SealScale;
        var sealSize = new Vector2(sealHeight * poster.SealAspect, sealHeight);
        var sealMin = min + size - sealSize - new Vector2(size.X * poster.SealRight, size.Y * poster.SealBottom);
        DrawRegion(drawList, texture, poster.Seal, sealMin, sealSize, poster.SealTurn);
    }

    private static void DrawRegion(ImDrawListPtr draw_list, Dalamud.Interface.Textures.TextureWraps.IDalamudTextureWrap texture, Region region, Vector2 min, Vector2 size, Turn turn)
    {
        var uvMin = new Vector2(region.U, region.V) * HighResolutionScale / texture.Size;
        var uvMax = (new Vector2(region.U, region.V) + new Vector2(region.W, region.H)) * HighResolutionScale / texture.Size;
        var max = min + size;
        var topRight = new Vector2(max.X, min.Y);
        var bottomLeft = new Vector2(min.X, max.Y);
        if (turn == Turn.Clockwise)
        {
            draw_list.AddImageQuad(texture.Handle, min, topRight, max, bottomLeft, new Vector2(uvMin.X, uvMax.Y), uvMin, new Vector2(uvMax.X, uvMin.Y), uvMax);
        }
        else if (turn == Turn.CounterClockwise)
        {
            draw_list.AddImageQuad(texture.Handle, min, topRight, max, bottomLeft, new Vector2(uvMax.X, uvMin.Y), uvMax, new Vector2(uvMin.X, uvMax.Y), uvMin);
        }
        else
        {
            draw_list.AddImage(texture.Handle, min, max, uvMin, uvMax);
        }
    }

    private static bool DrawPortrait(ImDrawListPtr draw_list, uint name_id, Vector2 min, Vector2 size, Poster poster)
    {
        if (HuntPortraits.Of(name_id) is not { } portrait)
        {
            return false;
        }

        var box = poster.Portrait;
        var boxMin = min + new Vector2(box.U, box.V) * size;
        var boxSize = new Vector2(box.W, box.H) * size;
        var scale = Math.Min(boxSize.X / portrait.Size.X, boxSize.Y / portrait.Size.Y);
        var portraitSize = portrait.Size * scale;
        var portraitMin = boxMin + ((boxSize - portraitSize) / 2f);
        draw_list.AddImage(portrait.Handle, portraitMin, portraitMin + portraitSize);
        return true;
    }

    private static void DrawRank(ImDrawListPtr draw_list, HuntRank? shown_rank, Vector2 min, Vector2 size, Poster poster)
    {
        if (shown_rank is not { } rank)
        {
            return;
        }

        using var handle = Plugin.Fonts.BillText.Push();
        var font = ImGui.GetFont();
        var fontSize = ImGui.GetFontSize() * size.X * poster.RankWidth / ImGui.CalcTextSize(WidestRank).X;
        var text = rank == HuntRank.Minion ? MinionRank : $"{rank}{RankSuffix}";
        var textSize = ImGui.CalcTextSize(text) * (fontSize / ImGui.GetFontSize());
        var position = new Vector2(min.X + ((size.X - textSize.X) / 2f), min.Y + (size.Y * poster.RankMiddle) - (textSize.Y / 2f));
        draw_list.AddText(font, fontSize, position, ImGui.GetColorU32(RankColor), text);
    }

    private static void DrawName(ImDrawListPtr draw_list, string name, Vector2 min, Vector2 size, Poster poster)
    {
        using var handle = Plugin.Fonts.Banner.Push();
        var font = ImGui.GetFont();
        var nameWidth = ImGui.CalcTextSize(name).X;
        var referenceWidth = ImGui.CalcTextSize(poster.FullWidthName).X;
        var scale = size.X * poster.NameWidth / referenceWidth;
        if (nameWidth > referenceWidth)
        {
            scale *= LongNameScale;
        }

        scale = Math.Min(scale, size.X * MaxNameWidthShare / nameWidth);
        var textSize = ImGui.CalcTextSize(name) * scale;
        var position = new Vector2(min.X + ((size.X - textSize.X) / 2f) + (size.X * poster.NameShift), min.Y + (size.Y * poster.NameMiddle) - (textSize.Y / 2f));
        draw_list.AddText(font, ImGui.GetFontSize() * scale, position, ImGui.GetColorU32(InkColor), name);
    }

    #endregion

    #region Nested Classes

    private readonly record struct Region(float U, float V, float W, float H);

    private enum Turn
    {
        None,
        Clockwise,
        CounterClockwise,
    }

    private readonly record struct Poster(string TexturePath, Region Bill, Region Seal, float RankMiddle, float NameMiddle, float RankWidth, float SealRight = 0.06f, Turn BillTurn = Turn.None, Turn SealTurn = Turn.None, float NameWidth = 0.8f, string FullWidthName = "Agrippa the Mighty", float SealBottom = 0.05f, float SealScale = 1f, float NameShift = 0f, Region? PortraitFrame = null)
    {
        #region Properties

        public float Aspect => this.BillTurn == Turn.None ? this.Bill.W / this.Bill.H : this.Bill.H / this.Bill.W;

        public float SealAspect => this.SealTurn == Turn.None ? this.Seal.W / this.Seal.H : this.Seal.H / this.Seal.W;

        public Region Portrait => this.PortraitFrame ?? DefaultPortraitFrame;

        #endregion
    }

    public sealed record MapBill(HuntTrainMark Mark, Vector2 Min, Vector2 Size);

    #endregion
}
