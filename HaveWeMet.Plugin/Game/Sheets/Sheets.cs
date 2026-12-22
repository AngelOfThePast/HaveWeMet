using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Numerics;
using Lumina.Excel;
using Lumina.Excel.Sheets;
using Lumina.Extensions;
using Lumina.Text.ReadOnly;

namespace HaveWeMet;

public static class Sheets
{
    #region Fields

    public static readonly ReadOnlyDictionary<uint, GameWorld> WorldLookup;
    public static readonly ReadOnlyDictionary<uint, DataCenter> DataCenterLookup;
    public static readonly ReadOnlyDictionary<uint, DataCenter> PhysicalDataCenterLookup;
    public const uint PhysicalDataCenterKeyBase = 1000;
    public static readonly ReadOnlyDictionary<uint, CharacterRace> RaceLookup;
    public static readonly ReadOnlyDictionary<uint, TextColor> TextColorLookup;
    public static readonly ReadOnlyDictionary<uint, Job> JobLookup;
    public static readonly ReadOnlyDictionary<uint, Territory> TerritoryLookup;
    public static readonly ExcelSheet<Race> RaceSheet;
    public static readonly ExcelSheet<Addon> AddonSheet;
    public static readonly ExcelSheet<Tribe> TribeSheet;
    public static readonly ExcelSheet<World> WorldSheet;
    public static readonly ExcelSheet<UIColor> UiColorSheet;
    public static readonly ExcelSheet<ClassJob> ClassJobSheet;
    public static readonly ExcelSheet<TerritoryType> TerritoryTypeSheet;
    public static readonly ExcelSheet<WorldDCGroupType> WorldDcGroupTypeSheet;
    public static readonly ExcelSheet<ContentFinderCondition> ContentFinderSheet;

    #endregion

    #region Constructors

    static Sheets()
    {
        RaceSheet = Plugin.DataManager.GetExcelSheet<Race>();
        AddonSheet = Plugin.DataManager.GetExcelSheet<Addon>();
        TribeSheet = Plugin.DataManager.GetExcelSheet<Tribe>();
        WorldSheet = Plugin.DataManager.GetExcelSheet<World>();
        UiColorSheet = Plugin.DataManager.GetExcelSheet<UIColor>();
        ClassJobSheet = Plugin.DataManager.GetExcelSheet<ClassJob>();
        TerritoryTypeSheet = Plugin.DataManager.GetExcelSheet<TerritoryType>();
        WorldDcGroupTypeSheet = Plugin.DataManager.GetExcelSheet<WorldDCGroupType>();
        ContentFinderSheet = Plugin.DataManager.GetExcelSheet<ContentFinderCondition>();

        WorldLookup = new(LoadWorlds());
        DataCenterLookup = new(LoadDataCenters());
        PhysicalDataCenterLookup = new(LoadPhysicalDataCenters());
        RaceLookup = new(LoadRaces());
        TextColorLookup = new(LoadTextColors());
        TerritoryLookup = new(LoadTerritories());
        JobLookup = new(LoadJobs());
    }

    #endregion

    #region Methods

    public static bool IsValidWorld(uint world_id) => WorldLookup.ContainsKey(world_id);

    public static bool IsTestDc(uint world_id)
    {
        var world = WorldSheet.GetRowOrDefault(world_id);
        if (world == null)
        {
            return false;
        }

        var region = DataCenterOf(world.Value)?.Region.RowId ?? 0;
        return region == 7;
    }

    public static uint GetWorldIdByName(string world_name)
    {
        foreach (var world in WorldLookup)
        {
            if (world.Value.Name.Equals(world_name, StringComparison.OrdinalIgnoreCase))
            {
                return world.Key;
            }
        }

        return 0;
    }

    public static string GetDataCenterNameByWorldId(uint world_id)
    {
        if (WorldLookup.TryGetValue(world_id, out var world))
        {
            return DataCenterLookup.TryGetValue(world.DataCenterId, out var worldDataCenter) ? worldDataCenter.Name : "Etheirys";
        }

        return "Etheirys";
    }

    public static string GetWorldNameById(uint world_id) => WorldLookup.TryGetValue(world_id, out var world) ? world.Name : "Etheirys";

    private static Dictionary<uint, GameWorld> LoadWorlds()
    {
        var luminaWorlds = WorldSheet.Where(x => DataCenterOf(x) != null &&
                                                 (DataCenterOf(x)?.Region.RowId ?? 0) != 0 &&
                                                 !string.IsNullOrWhiteSpace(DataCenterOf(x)?.Name.ExtractText()) &&
                                                 !string.IsNullOrWhiteSpace(x.Name.ExtractText()) &&
                                                 !string.IsNullOrWhiteSpace(x.InternalName.ExtractText()) &&
                                                 !x.Name.ExtractText().Contains('-') &&
                                                 !x.Name.ExtractText().Contains('_'))
                                     .Where(x => DataCenterOf(x)?.Region.RowId != 5 ||
                                                 (x.RowId > 1000 &&
                                                  x.RowId != 1200 &&
                                                  x.Name.ExtractText().All(IsCJKCharacter)));

        return luminaWorlds.ToDictionary(
            l => l.RowId,
            l => new GameWorld { Id = l.RowId, Name = Sanitize(l.Name), DataCenterId = DataCenterOf(l)?.RowId ?? 0 });
    }

    private static WorldDCGroupType? DataCenterOf(World world)
    {
        if (WorldDcGroupTypeSheet.TryGetRow(world.Unknown0, out var dataCenter) && !dataCenter.Name.IsEmpty)
        {
            return dataCenter;
        }

        return world.DataCenter.ValueNullable;
    }

    private static bool IsCJKCharacter(char c)
    {
        return (c >= 0x4E00 &&
                c <= 0x9FFF);
    }

    public static TextColor FindClosestTextColor(Vector4 input_color, HashSet<uint>? used_color_ids = null)
    {
        TextColor? closestColor = null;
        var minDistance = float.MaxValue;

        foreach (var colorPair in TextColorLookup)
        {
            if (used_color_ids != null && used_color_ids.Contains(colorPair.Key))
            {
                continue;
            }

            var color = GetUiColorAsVector4(colorPair.Key);
            var distance = ColorDistance(input_color, color);
            if (distance < minDistance)
            {
                minDistance = distance;
                closestColor = colorPair.Value;
            }
        }

        return closestColor ?? TextColorLookup.First()
                                              .Value;
    }

    public static Vector4 GetUiColorAsVector4(uint color_id)
    {
        var uiColor = TextColorLookup.TryGetValue(color_id, out var color) ? color : new TextColor();
        return ToColor(uiColor.Foreground);
    }

    public static Vector4 GetLegibleFontColor(Vector4 background_color)
    {
        var luminance = 0.299f * background_color.X + 0.587f * background_color.Y + 0.114f * background_color.Z;

        if (luminance > 0.5f)
        {
            return new Vector4(0, 0, 0, 1);
        }

        return new Vector4(1, 1, 1, 1);
    }

    public static TextColor GetRandomTextColor()
    {
        var randomIndex = new Random().Next(0, TextColorLookup.Count);
        var randomColorId = TextColorLookup.Keys.ElementAt(randomIndex);
        return TextColorLookup[randomColorId];
    }

    public static uint GetPhysicalDataCenterKey(uint logical_data_center_id)
    {
        var region = WorldDcGroupTypeSheet.GetRowOrDefault(logical_data_center_id)?.Region.RowId ?? 0;
        return region == 0 ? 0 : PhysicalDataCenterKeyBase + region;
    }

    private static Dictionary<uint, DataCenter> LoadPhysicalDataCenters()
    {
        return WorldDcGroupTypeSheet.Where(d => !d.Name.IsEmpty &&
                                                d.Region.RowId != 0 &&
                                                d.Region.RowId != 7)
                                    .GroupBy(d => d.Region.RowId)
                                    .ToDictionary(
            g => PhysicalDataCenterKeyBase + g.Key,
            g => new DataCenter
            {
                Id = PhysicalDataCenterKeyBase + g.Key,
                Name = string.Join(", ", g.Select(d => Sanitize(d.Name))
                                          .OrderBy(n => n)),
            });
    }

    private static Dictionary<uint, DataCenter> LoadDataCenters()
    {
        return WorldDcGroupTypeSheet.Where(d => !d.Name.IsEmpty &&
                                                d.Region.RowId != 0 &&
                                                d.Region.RowId != 7)
                                    .ToDictionary(
            l => l.RowId,
            l => new DataCenter() { Id = l.RowId, Name = Sanitize(l.Name) });
    }

    private static Dictionary<uint, Job> LoadJobs()
    {
        return ClassJobSheet.ToDictionary(
            l => l.RowId,
            l => new Job
            {
                Id = l.RowId,
                Name = Sanitize(l.Name),
                Code = Sanitize(l.Abbreviation),
            });
    }

    private static Dictionary<uint, CharacterRace> LoadRaces()
    {
        return RaceSheet.ToDictionary(
            l => l.RowId,
            l => new CharacterRace
            {
                Id = l.RowId,
                MasculineName = Sanitize(l.Masculine),
                FeminineName = Sanitize(l.Feminine),
            });
    }

    private static Dictionary<uint, CharacterTribe> LoadTribes()
    {
        return TribeSheet.ToDictionary(
            l => l.RowId,
            l => new CharacterTribe
            {
                Id = l.RowId,
                MasculineName = Sanitize(l.Masculine),
                FeminineName = Sanitize(l.Feminine),
            });
    }

    private static Dictionary<uint, TextColor> LoadTextColors()
    {
        return UiColorSheet.ToDictionary(
            u => u.RowId,
            u => new TextColor { Id = u.RowId, Foreground = u.Dark, Glow = u.Light });
    }

    private static Dictionary<uint, Territory> LoadTerritories()
    {
        return TerritoryTypeSheet.ToDictionary(
            t => t.RowId,
            t =>
            {
                var loadedTerritory = new Territory { TerritoryId = t.RowId };
                loadedTerritory.TerritoryName = TerritoryTypeSheet.GetRowOrDefault(loadedTerritory.TerritoryId)?.PlaceName.Value.Name.ExtractText() ?? string.Empty;
                if (ContentFinderSheet.TryGetFirst(c => c.TerritoryType.RowId == loadedTerritory.TerritoryId, out var cfc) && cfc.RowId != 0)
                {
                    loadedTerritory.ContentId = cfc.RowId;
                    loadedTerritory.ContentName = Plugin.PluginInterface.Sanitizer.Sanitize(cfc.Name.ExtractText());
                    loadedTerritory.LocationType = cfc.HighEndDuty ? LocationType.HighEndContent : LocationType.Content;
                }
                else
                {
                    loadedTerritory.LocationType = LocationType.Overworld;
                }

                loadedTerritory.TerritoryName = Plugin.PluginInterface.Sanitizer.Sanitize(loadedTerritory.TerritoryName);
                return loadedTerritory;
            });
    }

    public static Vector4 ToColor(uint ui_color)
    {
        var fa = (ui_color & 255) / 255f;
        var fb = (ui_color >> 8 & 255) / 255f;
        var fg = (ui_color >> 16 & 255) / 255f;
        var fr = (ui_color >> 24 & 255) / 255f;
        return new Vector4(fr, fg, fb, fa);
    }

    private static float ColorDistance(Vector4 a, Vector4 b)
    {
        var rDiff = a.X - b.X;
        var gDiff = a.Y - b.Y;
        var bDiff = a.Z - b.Z;
        var aDiff = a.W - b.W;

        return (float)Math.Sqrt(rDiff * rDiff + gDiff * gDiff + bDiff * bDiff + aDiff * aDiff);
    }

    private static string Sanitize(ReadOnlySeString se_string) => Plugin.PluginInterface.Sanitizer.Sanitize(se_string.ExtractText());

    #endregion
}
