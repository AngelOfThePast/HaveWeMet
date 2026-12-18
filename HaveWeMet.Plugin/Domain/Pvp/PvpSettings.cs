using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public readonly record struct PvpTrackingSettings(PvpTracking Tracking, bool ShowKda, bool ShowMatchResult, bool ShowMatchStatistics, bool ShowMedals, IReadOnlyList<int> DefaultGroupIds, GroupSource DefaultGroupSource)
{
    #region Properties

    public bool SavesPlayers => Tracking != PvpTracking.DontTrack;

    #endregion
}

public static class PvpSettings
{
    #region Properties

    private static PvpTrackingConfig Config => ServiceContext.ConfigService.GetConfig().Pvp;

    public static bool SplitsModesByMap => Config.SplitModesByMap;

    #endregion

    #region Methods

    public static PvpTrackingSettings Defaults() =>
        new(Config.Tracking, Config.ShowKda, Config.ShowMatchResult, Config.ShowMatchStatistics, Config.ShowMedals, Config.DefaultGroupIds, GroupSource.PvpDefault);

    public static PvpTrackingSettings For(PvpMode? mode) => mode is { } pvpMode ? ForMode(pvpMode) : Defaults();

    public static PvpTrackingSettings ForTerritory(uint territoryId) => For(PvpModes.Of(territoryId));

    public static PvpSettingsLayer? ModeLayer(PvpMode mode) => Config.ModeSettings.GetValueOrDefault(mode);

    public static PvpSettingsLayer EditModeLayer(PvpMode mode)
    {
        if (!Config.ModeSettings.TryGetValue(mode, out var layer))
        {
            Config.ModeSettings[mode] = layer = new PvpSettingsLayer();
        }

        return layer;
    }

    public static void Prune()
    {
        var defaults = Defaults();
        foreach (var (mode, layer) in Config.ModeSettings.ToList())
        {
            PruneLayer(layer, defaults);
            if (layer.IsEmpty)
            {
                Config.ModeSettings.Remove(mode);
            }
        }
    }

    private static PvpTrackingSettings ForMode(PvpMode mode)
    {
        var defaults = Defaults();
        if (ModeLayer(mode) is not { } layer)
        {
            return defaults;
        }

        return new PvpTrackingSettings(
            layer.Tracking ?? defaults.Tracking,
            layer.ShowKda ?? defaults.ShowKda,
            layer.ShowMatchResult ?? defaults.ShowMatchResult,
            layer.ShowMatchStatistics ?? defaults.ShowMatchStatistics,
            layer.ShowMedals ?? defaults.ShowMedals,
            layer.DefaultGroupIds ?? defaults.DefaultGroupIds,
            layer.DefaultGroupIds != null ? GroupSource.PvpModeDefault(mode) : defaults.DefaultGroupSource);
    }

    private static void PruneLayer(PvpSettingsLayer layer, PvpTrackingSettings inherited)
    {
        if (layer.Tracking == inherited.Tracking)
        {
            layer.Tracking = null;
        }

        if (layer.ShowKda == inherited.ShowKda)
        {
            layer.ShowKda = null;
        }

        if (layer.ShowMatchResult == inherited.ShowMatchResult)
        {
            layer.ShowMatchResult = null;
        }

        if (layer.ShowMatchStatistics == inherited.ShowMatchStatistics)
        {
            layer.ShowMatchStatistics = null;
        }

        if (layer.ShowMedals == inherited.ShowMedals)
        {
            layer.ShowMedals = null;
        }

        if (layer.DefaultGroupIds != null && layer.DefaultGroupIds.Order().SequenceEqual(inherited.DefaultGroupIds.Order()))
        {
            layer.DefaultGroupIds = null;
        }
    }

    #endregion
}
