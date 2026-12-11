using System.Collections.Generic;
using System.Numerics;

namespace HaveWeMet.Domain;

public readonly record struct RegionEmblem(ushort U, ushort V, Vector4 Color, ushort Size = RegionEmblems.Size);

public static class RegionEmblems
{
    public const string TexturePath = "ui/uld/Teleport_hr1.tex";
    public const ushort Size = 32;

    private static readonly RegionEmblem LaNoscea = new(1, 41, new Vector4(0.71f, 0.26f, 0.25f, 1f));
    private static readonly RegionEmblem BlackShroud = new(35, 41, new Vector4(0.92f, 0.69f, 0.15f, 1f));
    private static readonly RegionEmblem Thanalan = new(69, 41, new Vector4(0.45f, 0.36f, 0.18f, 1f));
    private static readonly RegionEmblem Coerthas = new(171, 41, new Vector4(0.43f, 0.47f, 0.64f, 1f));
    private static readonly RegionEmblem YokTural = new(239, 41, new Vector4(0.70f, 0.41f, 0.31f, 1f));
    private static readonly RegionEmblem GyrAbania = new(1, 75, new Vector4(0.53f, 0.24f, 0.54f, 1f));
    private static readonly RegionEmblem FarEast = new(35, 75, new Vector4(0.45f, 0.45f, 0.48f, 1f));
    private static readonly RegionEmblem Norvrandt = new(69, 75, new Vector4(0.38f, 0.38f, 0.64f, 1f));
    private static readonly RegionEmblem Ilsabard = new(103, 75, new Vector4(0.25f, 0.6f, 0.6f, 1f));
    private static readonly RegionEmblem SeaOfStars = new(137, 75, new Vector4(0.55f, 0.57f, 0.62f, 1f));
    private static readonly RegionEmblem NorthernEmpty = new(171, 75, new Vector4(0.35f, 0.62f, 0.45f, 1f));
    private static readonly RegionEmblem XakTural = new(239, 75, new Vector4(0.77f, 0.6f, 0.35f, 1f));
    private const ushort RowIconSize = 20;
    private static readonly RegionEmblem Sharlayan = new(171, 75, new Vector4(0.35f, 0.62f, 0.45f, 1f));
    private static readonly RegionEmblem Garlemald = new(239, 41, new Vector4(0.70f, 0.41f, 0.31f, 1f));
    private static readonly RegionEmblem Crystarium = new(192, 20, new Vector4(0.3f, 0.75f, 0.9f, 1f), RowIconSize);
    private static readonly RegionEmblem Eulmore = new(212, 0, new Vector4(0.85f, 0.25f, 0.6f, 1f), RowIconSize);
    private static readonly RegionEmblem SolutionNine = new(137, 75, new Vector4(0.55f, 0.57f, 0.62f, 1f));

    private static readonly Dictionary<uint, RegionEmblem> ByArea = new()
    {
        [819] = Crystarium,
        [820] = Eulmore,
        [956] = Sharlayan,
        [958] = Garlemald,
        [962] = Sharlayan,
        [1186] = SolutionNine,
        [1191] = SolutionNine,
    };

    private static readonly Dictionary<uint, RegionEmblem> ByRegion = new()
    {
        [22] = LaNoscea,
        [23] = BlackShroud,
        [24] = Thanalan,
        [25] = Coerthas,
        [26] = Coerthas,
        [497] = Coerthas,
        [498] = Coerthas,
        [2400] = GyrAbania,
        [2401] = FarEast,
        [2402] = FarEast,
        [2950] = Norvrandt,
        [3702] = NorthernEmpty,
        [3703] = Ilsabard,
        [3704] = SeaOfStars,
        [3705] = SeaOfStars,
        [4500] = YokTural,
        [4501] = XakTural,
        [4502] = XakTural,
    };

    public static RegionEmblem? Of(uint regionId) => ByRegion.TryGetValue(regionId, out var emblem) ? emblem : null;

    public static RegionEmblem? OfArea(uint territoryId) => ByArea.TryGetValue(territoryId, out var emblem) ? emblem : null;
}
