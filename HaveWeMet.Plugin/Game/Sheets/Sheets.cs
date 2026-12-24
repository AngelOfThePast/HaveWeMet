using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Numerics;
using Lumina.Excel;
using Lumina.Excel.Sheets;
using Lumina.Text.ReadOnly;

namespace HaveWeMet;

public static class Sheets
{
    #region Fields

    public const uint PhysicalDataCenterKeyBase = 1000;
    private const uint ChinaRegion = 5;
    private const uint TestRegion = 7;
    private const uint FirstChinaWorld = 1000;
    private const uint UnusedChinaWorld = 1200;
    private const char FirstChineseCharacter = '\u4E00';
    private const char LastChineseCharacter = '\u9FFF';
    private const float DarkTextLuminance = 0.5f;

    #endregion

    #region Properties

    public static ExcelSheet<Addon> AddonSheet { get; } = Plugin.DataManager.GetExcelSheet<Addon>();

    public static ExcelSheet<ClassJob> ClassJobSheet { get; } = Plugin.DataManager.GetExcelSheet<ClassJob>();

    public static ExcelSheet<ContentFinderCondition> ContentFinderSheet { get; } = Plugin.DataManager.GetExcelSheet<ContentFinderCondition>();

    public static ReadOnlyDictionary<uint, GameWorld> WorldLookup { get; }

    public static ReadOnlyDictionary<uint, DataCenter> DataCenterLookup { get; }

    public static ReadOnlyDictionary<uint, DataCenter> PhysicalDataCenterLookup { get; }

    public static ReadOnlyDictionary<uint, CharacterRace> RaceLookup { get; }

    public static ReadOnlyDictionary<uint, TextColor> TextColorLookup { get; }

    public static ReadOnlyDictionary<uint, Job> JobLookup { get; }

    public static ReadOnlyDictionary<uint, Territory> TerritoryLookup { get; }

    private static ExcelSheet<WorldDCGroupType> DataCenterSheet { get; } = Plugin.DataManager.GetExcelSheet<WorldDCGroupType>();

    #endregion

    #region Constructors

    static Sheets()
    {
        var dataCenters = DataCenterSheet.Where(d => !d.Name.IsEmpty && d.Region.RowId != 0 && d.Region.RowId != TestRegion)
                                         .ToList();
        WorldLookup = new(LoadWorlds());
        DataCenterLookup = new(LoadDataCenters(dataCenters));
        PhysicalDataCenterLookup = new(LoadPhysicalDataCenters(dataCenters));
        RaceLookup = new(LoadRaces());
        TextColorLookup = new(LoadTextColors());
        JobLookup = new(LoadJobs());
        TerritoryLookup = new(LoadTerritories());
    }

    #endregion

    #region Loading

    private static Dictionary<uint, GameWorld> LoadWorlds()
    {
        return Plugin.DataManager.GetExcelSheet<World>().Where(IsPlayerWorld)
                                                        .ToDictionary(w => w.RowId, w => new GameWorld { Id = w.RowId, Name = Sanitize(w.Name), DataCenterId = DataCenterOf(w)?.RowId ?? 0 });
    }

    private static bool IsPlayerWorld(World world)
    {
        var worldName = world.Name.ExtractText();
        var dataCenter = DataCenterOf(world);
        var regionId = dataCenter?.Region.RowId ?? 0;
        var hasNames = !string.IsNullOrWhiteSpace(worldName) && !string.IsNullOrWhiteSpace(world.InternalName.ExtractText()) && !string.IsNullOrWhiteSpace(dataCenter?.Name.ExtractText());
        if (!hasNames || regionId == 0 || worldName.Contains('-') || worldName.Contains('_'))
        {
            return false;
        }

        var isChinaWorld = world.RowId > FirstChinaWorld && world.RowId != UnusedChinaWorld && worldName.All(c => c >= FirstChineseCharacter && c <= LastChineseCharacter);
        return regionId != ChinaRegion || isChinaWorld;
    }

    private static WorldDCGroupType? DataCenterOf(World world)
    {
        var isListed = DataCenterSheet.TryGetRow(world.Unknown0, out var dataCenter) && !dataCenter.Name.IsEmpty;
        return isListed ? dataCenter : world.DataCenter.ValueNullable;
    }

    private static Dictionary<uint, DataCenter> LoadDataCenters(List<WorldDCGroupType> data_centers)
    {
        return data_centers.ToDictionary(d => d.RowId, d => new DataCenter { Id = d.RowId, Name = Sanitize(d.Name) });
    }

    private static Dictionary<uint, DataCenter> LoadPhysicalDataCenters(List<WorldDCGroupType> data_centers)
    {
        return data_centers.GroupBy(d => PhysicalDataCenterKeyBase + d.Region.RowId)
                           .ToDictionary(g => g.Key, g => new DataCenter { Id = g.Key, Name = JoinNames(g) });
    }

    private static string JoinNames(IEnumerable<WorldDCGroupType> data_centers)
    {
        return string.Join(", ", data_centers.Select(d => Sanitize(d.Name))
                                             .Order());
    }

    private static Dictionary<uint, CharacterRace> LoadRaces()
    {
        return Plugin.DataManager.GetExcelSheet<Race>().ToDictionary(r => r.RowId, r => new CharacterRace { Id = r.RowId, MasculineName = Sanitize(r.Masculine), FeminineName = Sanitize(r.Feminine) });
    }

    private static Dictionary<uint, TextColor> LoadTextColors()
    {
        return Plugin.DataManager.GetExcelSheet<UIColor>().ToDictionary(c => c.RowId, c => new TextColor { Id = c.RowId, Foreground = c.Dark, Glow = c.Light });
    }

    private static Dictionary<uint, Job> LoadJobs()
    {
        return ClassJobSheet.ToDictionary(j => j.RowId, j => new Job { Id = j.RowId, Name = Sanitize(j.Name), Code = Sanitize(j.Abbreviation) });
    }

    private static Dictionary<uint, Territory> LoadTerritories()
    {
        var dutiesByTerritory = ContentFinderSheet.Where(d => d.RowId != 0)
                                                  .DistinctBy(d => d.TerritoryType.RowId)
                                                  .ToDictionary(d => d.TerritoryType.RowId);
        return Plugin.DataManager.GetExcelSheet<TerritoryType>().ToDictionary(t => t.RowId, t => LoadTerritory(t, dutiesByTerritory));
    }

    private static Territory LoadTerritory(TerritoryType territory_type, Dictionary<uint, ContentFinderCondition> duties_by_territory)
    {
        var loadedTerritory = new Territory
        {
            TerritoryId = territory_type.RowId,
            TerritoryName = Sanitize(territory_type.PlaceName.ValueNullable?.Name ?? default),
            LocationType = LocationType.Overworld,
        };

        if (duties_by_territory.TryGetValue(territory_type.RowId, out var duty))
        {
            loadedTerritory.ContentId = duty.RowId;
            loadedTerritory.ContentName = Sanitize(duty.Name);
            loadedTerritory.LocationType = duty.HighEndDuty ? LocationType.HighEndContent : LocationType.Content;
        }

        return loadedTerritory;
    }

    private static string Sanitize(ReadOnlySeString game_text) => Plugin.PluginInterface.Sanitizer.Sanitize(game_text.ExtractText());

    #endregion

    #region Get

    public static bool IsValidWorld(uint world_id) => WorldLookup.ContainsKey(world_id);

    public static uint GetWorldIdByName(string world_name)
    {
        return WorldLookup.FirstOrDefault(w => w.Value.Name.Equals(world_name, StringComparison.OrdinalIgnoreCase))
                          .Key;
    }

    public static string GetWorldNameById(uint world_id) => WorldLookup.TryGetValue(world_id, out var world) ? world.Name : Language.UnknownWorld;

    public static string GetDataCenterNameByWorldId(uint world_id)
    {
        var dataCenterId = WorldLookup.TryGetValue(world_id, out var world) ? world.DataCenterId : 0;
        return DataCenterLookup.TryGetValue(dataCenterId, out var dataCenter) ? dataCenter.Name : Language.UnknownWorld;
    }

    public static uint GetPhysicalDataCenterKey(uint logical_data_center_id)
    {
        var region = DataCenterSheet.GetRowOrDefault(logical_data_center_id)?.Region.RowId ?? 0;
        return region == 0 ? 0 : PhysicalDataCenterKeyBase + region;
    }

    public static TextColor FindClosestTextColor(Vector4 wanted_color, HashSet<uint>? used_color_ids = null)
    {
        var unusedColors = TextColorLookup.Values.Where(c => used_color_ids == null || !used_color_ids.Contains(c.Id));
        return unusedColors.MinBy(c => Vector4.DistanceSquared(wanted_color, ToColor(c.Foreground))) ?? TextColorLookup.Values.First();
    }

    public static TextColor GetRandomTextColor() => TextColorLookup.Values.ElementAt(Random.Shared.Next(TextColorLookup.Count));

    public static Vector4 GetUiColorAsVector4(uint color_id) => ToColor(TextColorLookup.TryGetValue(color_id, out var color) ? color.Foreground : 0);

    public static Vector4 GetLegibleFontColor(Vector4 background_color)
    {
        var luminance = (0.299f * background_color.X) + (0.587f * background_color.Y) + (0.114f * background_color.Z);
        return luminance > DarkTextLuminance ? new Vector4(0, 0, 0, 1) : Vector4.One;
    }

    public static Vector4 ToColor(uint ui_color)
    {
        var red = ui_color >> 24 & byte.MaxValue;
        var green = ui_color >> 16 & byte.MaxValue;
        var blue = ui_color >> 8 & byte.MaxValue;
        var alpha = ui_color & byte.MaxValue;
        return new Vector4(red, green, blue, alpha) / byte.MaxValue;
    }

    #endregion
}
