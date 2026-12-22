using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace HaveWeMet;

public unsafe class PvpResultsWatcher
{
    #region Methods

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

    private static void OnIntroduction(AddonEvent event_type, AddonArgs args)
    {
        SafeAction.Run(() => RememberTiers((AtkUnitBase*)args.Addon.Address), "read PvP tiers");
    }

    private static void RememberTiers(AtkUnitBase* addon)
    {
        if (addon == null ||
            ServiceContext.EncounterService.CurrentEncounter is not { } match ||
            !match.IsPvpMatch())
        {
            return;
        }

        PvpTiers.Remember(match.Id, AddonValues.Read(addon));
        PvpStats.SaveRanks(match);
    }

    private static void OnResults(AddonEvent event_type, AddonArgs args)
    {
        SafeAction.Run(() => Record(args.AddonName, (AtkUnitBase*)args.Addon.Address), "record PvP results");
    }

    private static void Record(string addon_name, AtkUnitBase* addon)
    {
        if (addon == null ||
            ServiceContext.EncounterService.CurrentEncounter is not { SaveEncounter: true } match ||
            !match.IsPvpMatch())
        {
            return;
        }

        if (PvpResultsParser.Parse(addon_name, AddonValues.Read(addon)) is not { } finishedMatch)
        {
            Plugin.PluginLog.Information($"[PvP] Couldn't read the {addon_name} results screen, so nothing was saved.");
            return;
        }

        PvpStats.Record(match, finishedMatch);
        Plugin.PluginLog.Information($"[PvP] Saved {PvpModes.Name(finishedMatch.Mode)} results for encounter {match.Id}: {finishedMatch.Players.Count} players, your team {match.MiscInt1}, winner {finishedMatch.WinningTeam}.");
    }

    #endregion
}
