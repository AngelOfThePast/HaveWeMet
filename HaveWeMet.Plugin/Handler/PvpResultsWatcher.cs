using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace HaveWeMet;

public unsafe class PvpResultsWatcher
{
    #region Methods

    public void Start()
    {
        Plugin.AddonLifecycle.RegisterListener(AddonEvent.PostSetup, PvpRecord.AddonNames, OnResults);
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
            ServiceContext.EncounterService.CurrentEncounter is not { } encounter ||
            !encounter.IsPvpMatch())
        {
            return;
        }

        PvpTiers.Remember(encounter.Id, AddonValues.Read(addon));
        PvpStats.SaveRanks(encounter);
    }

    private static void OnResults(AddonEvent event_type, AddonArgs args)
    {
        SafeAction.Run(() => Record(args.AddonName, (AtkUnitBase*)args.Addon.Address), "record PvP results");
    }

    private static void Record(string addon_name, AtkUnitBase* addon)
    {
        if (addon == null ||
            ServiceContext.EncounterService.CurrentEncounter is not { SaveEncounter: true } encounter ||
            !encounter.IsPvpMatch())
        {
            return;
        }

        if (PvpRecord.Parse(addon_name, AddonValues.Read(addon)) is not { } result)
        {
            Log($"Couldn't read the {addon_name} results screen, so nothing was saved.");
            return;
        }

        PvpStats.Record(encounter, result);
        Log($"Saved {PvpModes.Name(result.Mode)} results for encounter {encounter.Id}: {result.Rows.Count} players, your team {encounter.MiscInt1}, winner {result.WinningTeam}.");
    }

    private static void Log(string message)
    {
        Plugin.PluginLog.Information($"[PvP] {message}");
    }

    #endregion
}
