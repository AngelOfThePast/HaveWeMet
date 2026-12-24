using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace HaveWeMet;

public static class RegionEmblems
{
    #region Fields

    public const string TexturePath = "ui/uld/Teleport_hr1.tex";
    public const ushort Size = 32;
    private const ushort AreaIconSize = 20;

    #endregion

    #region Properties

    private static RegionEmblem LaNoscea { get; } = new(1, 41, new Vector4(0.71f, 0.26f, 0.25f, 1f));
    private static RegionEmblem BlackShroud { get; } = new(35, 41, new Vector4(0.92f, 0.69f, 0.15f, 1f));
    private static RegionEmblem Thanalan { get; } = new(69, 41, new Vector4(0.45f, 0.36f, 0.18f, 1f));
    private static RegionEmblem Coerthas { get; } = new(171, 41, new Vector4(0.43f, 0.47f, 0.64f, 1f));
    private static RegionEmblem Aetheryte { get; } = new(103, 41, new Vector4(0.3f, 0.72f, 0.8f, 1f));
    private static RegionEmblem Tural { get; } = new(239, 41, new Vector4(0.70f, 0.41f, 0.31f, 1f));
    private static RegionEmblem GyrAbania { get; } = new(1, 75, new Vector4(0.53f, 0.24f, 0.54f, 1f));
    private static RegionEmblem Hingashi { get; } = new(35, 75, new Vector4(0.45f, 0.45f, 0.48f, 1f));
    private static RegionEmblem Norvrandt { get; } = new(69, 75, new Vector4(0.38f, 0.38f, 0.64f, 1f));
    private static RegionEmblem Thavnair { get; } = new(103, 75, new Vector4(0.82f, 0.32f, 0.45f, 1f));
    private static RegionEmblem Garlemald { get; } = new(137, 75, new Vector4(0.62f, 0.62f, 0.66f, 1f));
    private static RegionEmblem Sharlayan { get; } = new(171, 75, new Vector4(0.35f, 0.62f, 0.45f, 1f));
    private static RegionEmblem SolutionNine { get; } = new(239, 75, new Vector4(0.77f, 0.6f, 0.35f, 1f));
    private static RegionEmblem Crystarium { get; } = new(192, 20, new Vector4(0.3f, 0.75f, 0.9f, 1f), AreaIconSize);
    private static RegionEmblem Eulmore { get; } = new(212, 0, new Vector4(0.85f, 0.25f, 0.6f, 1f), AreaIconSize);

    private static Dictionary<uint, RegionEmblem> ByArea { get; } = new()
    {
        [819] = Crystarium,
        [820] = Eulmore,
        [956] = Sharlayan,
        [958] = Garlemald,
        [962] = Sharlayan,
        [1186] = SolutionNine,
        [1191] = SolutionNine,
    };

    private static Dictionary<uint, RegionEmblem> ByRegion { get; } = new()
    {
        [22] = LaNoscea,
        [23] = BlackShroud,
        [24] = Thanalan,
        [25] = Coerthas,
        [26] = Aetheryte,
        [497] = Coerthas,
        [498] = Coerthas,
        [2400] = GyrAbania,
        [2401] = Hingashi,
        [2402] = Hingashi,
        [2950] = Norvrandt,
        [3702] = Sharlayan,
        [3703] = Thavnair,
        [3704] = Aetheryte,
        [3705] = Aetheryte,
        [4500] = Tural,
        [4501] = Tural,
        [4502] = Aetheryte,
    };

    private static Lazy<HashSet<uint>> RegionsWithAetherytes { get; } = new(LoadRegionsWithAetherytes);

    #endregion

    #region Answers

    public static RegionEmblem? Of(uint region_id)
    {
        if (ByRegion.TryGetValue(region_id, out var emblem))
        {
            return emblem;
        }

        return RegionsWithAetherytes.Value.Contains(region_id) ? Aetheryte : null;
    }

    public static RegionEmblem? OfArea(uint territory_id) => ByArea.TryGetValue(territory_id, out var emblem) ? emblem : null;

    private static HashSet<uint> LoadRegionsWithAetherytes()
    {
        return Plugin.DataManager.GetExcelSheet<Lumina.Excel.Sheets.Aetheryte>().Where(a => a.IsAetheryte)
                                                                                .Select(a => a.Territory.ValueNullable?.PlaceNameRegion.RowId ?? 0)
                                                                                .Where(r => r != 0)
                                                                                .ToHashSet();
    }

    #endregion
}

public readonly record struct RegionEmblem(ushort U, ushort V, Vector4 Color, ushort Size = RegionEmblems.Size);
