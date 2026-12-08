using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using FFXIVClientStructs.FFXIV.Component.GUI;
using HaveWeMet.Domain;

namespace HaveWeMet.Handler;

public unsafe class PvpResultsWatcher
{
    public void Start() => Plugin.AddonLifecycle.RegisterListener(AddonEvent.PostSetup, PvpRecord.AddonNames, OnResults);

    public void Dispose() => Plugin.AddonLifecycle.UnregisterListener(OnResults);

    private static void OnResults(AddonEvent eventType, AddonArgs args) =>
        SafeAction.Run(() => Record(args.AddonName, (AtkUnitBase*)args.Addon.Address), "record PvP results");

    private static void Record(string addonName, AtkUnitBase* addon)
    {
        if (addon == null || ServiceContext.EncounterService.CurrentEncounter is not { SaveEncounter: true } encounter || !encounter.IsPvpMatch())
            return;

        if (PvpRecord.Parse(addonName, AddonValues.Read(addon)) is not { } result)
        {
            Log($"Couldn't read the {addonName} results screen, so nothing was saved.");
            return;
        }

        PvpStats.Record(encounter, result);
        Log($"Saved {PvpModes.Name(result.Mode)} results for encounter {encounter.Id}: {result.Rows.Count} players, your team {encounter.MiscInt1}, winner {result.WinningTeam}.");
    }

    private static void Log(string message) => Plugin.PluginLog.Information($"[PvP] {message}");
}
