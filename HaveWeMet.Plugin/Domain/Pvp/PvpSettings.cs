using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public readonly record struct PvpTrackingSettings(PvpTracking Tracking, bool ShowKda, bool ShowMatchResult, bool ShowMatchStatistics, bool ShowMedals, IReadOnlyList<int> DefaultGroupIds, GroupSource DefaultGroupSource)
{
    #region Properties

    public bool SavesPlayers => this.Tracking != PvpTracking.DontTrack;

    #endregion
}

public static class PvpSettings
{
    #region Properties

    private static PvpTrackingConfig Config => ServiceContext.ConfigService.GetConfig().Pvp;

    public static bool SplitsModesByMap => Config.SplitModesByMap;

    #endregion

    #region Methods

    public static PvpTrackingSettings Defaults()
    {
        return new(Config.Tracking, Config.ShowKda, Config.ShowMatchResult, Config.ShowMatchStatistics, Config.ShowMedals, Config.DefaultGroupIds, GroupSource.PvpDefault);
    }

    public static PvpTrackingSettings For(PvpMode? mode)
    {
        return mode is { } pvpMode ? ForMode(pvpMode) : Defaults();
    }

    public static PvpTrackingSettings ForTerritory(uint territory_id)
    {
        return For(PvpModes.Of(territory_id));
    }

    public static PvpSettingsLayer? ModeLayer(PvpMode mode)
    {
        return Config.ModeSettings.GetValueOrDefault(mode);
    }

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
            if (layer.Tracking == defaults.Tracking)
            {
                layer.Tracking = null;
            }

            if (layer.ShowKda == defaults.ShowKda)
            {
                layer.ShowKda = null;
            }

            if (layer.ShowMatchResult == defaults.ShowMatchResult)
            {
                layer.ShowMatchResult = null;
            }

            if (layer.ShowMatchStatistics == defaults.ShowMatchStatistics)
            {
                layer.ShowMatchStatistics = null;
            }

            if (layer.ShowMedals == defaults.ShowMedals)
            {
                layer.ShowMedals = null;
            }

            if (layer.DefaultGroupIds != null &&
                layer.DefaultGroupIds.Order()
                                     .SequenceEqual(defaults.DefaultGroupIds.Order()))
            {
                layer.DefaultGroupIds = null;
            }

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

    #endregion
}
