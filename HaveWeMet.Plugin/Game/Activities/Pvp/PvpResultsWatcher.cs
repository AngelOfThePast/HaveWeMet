using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace HaveWeMet;

public unsafe class PvpResultsWatcher
{
    #region Start and Stop

    public void Start()
    {
        Plugin.AddonLifecycle.RegisterListener(AddonEvent.PostSetup, PvpResultsParser.AddonNames, OnResults);
        Plugin.AddonLifecycle.RegisterListener(AddonEvent.PostSetup, PvpTiers.IntroductionAddon, OnIntroduction);
    }

    public void Dispose()
    {
        Plugin.AddonLifecycle.UnregisterListener(OnResults);
        Plugin.AddonLifecycle.UnregisterListener(OnIntroduction);
    }

    #endregion

    #region Game Events

    private static void OnIntroduction(AddonEvent event_type, AddonArgs args)
    {
        SafeAction.Run(() => RememberTiers((AtkUnitBase*)args.Addon.Address), "Failed to read PvP tiers.");
    }

    private static void RememberTiers(AtkUnitBase* addon)
    {
        var match = ServiceContext.EncounterService.CurrentEncounter;
        if (addon != null && match != null && match.IsPvpMatch())
        {
            PvpTiers.Remember(match.Id, AddonValues.Read(addon));
            PvpStats.SaveRanks(match);
        }
    }

    private static void OnResults(AddonEvent event_type, AddonArgs args)
    {
        SafeAction.Run(() => RecordResults(args.AddonName, (AtkUnitBase*)args.Addon.Address), "Failed to record PvP results.");
    }

    private static void RecordResults(string addon_name, AtkUnitBase* addon)
    {
        var match = ServiceContext.EncounterService.CurrentEncounter;
        if (addon == null || match?.SaveEncounter != true || !match.IsPvpMatch())
        {
            return;
        }

        var finishedMatch = PvpResultsParser.Parse(addon_name, AddonValues.Read(addon));
        if (finishedMatch == null)
        {
            Plugin.PluginLog.Warning($"[PvP] Couldn't read the {addon_name} results screen, so nothing was saved.");
            return;
        }

        PvpStats.Record(match, finishedMatch);
        Plugin.PluginLog.Debug($"[PvP] Saved {PvpModes.Name(finishedMatch.Mode)} results for encounter {match.Id}: {finishedMatch.Players.Count} players, your team {match.MiscInt1}, winner {finishedMatch.WinningTeam}.");
    }

    #endregion
}
