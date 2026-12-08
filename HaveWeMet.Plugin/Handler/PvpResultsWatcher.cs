using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using FFXIVClientStructs.FFXIV.Component.GUI;
using HaveWeMet.Domain;
using HaveWeMet.Models;

namespace HaveWeMet.Handler;

public unsafe class PvpResultsWatcher
{
    public void Start() => Plugin.AddonLifecycle.RegisterListener(AddonEvent.PostSetup, FrontlineRecord.AddonName, OnFrontlineResults);

    public void Dispose() => Plugin.AddonLifecycle.UnregisterListener(OnFrontlineResults);

    private static void OnFrontlineResults(AddonEvent eventType, AddonArgs args) =>
        SafeAction.Run(() => RecordFrontline((AtkUnitBase*)args.Addon.Address), "record Frontlines results");

    private static void RecordFrontline(AtkUnitBase* addon)
    {
        if (addon == null || ServiceContext.EncounterService.CurrentEncounter is not { SaveEncounter: true } encounter || !encounter.IsPvpMatch())
            return;

        if (FrontlineRecord.Parse(AddonValues.Read(addon)) is not { } result)
        {
            Log("Couldn't read the Frontlines results screen, so nothing was saved.");
            return;
        }

        PvpStats.Record(encounter, result);
        Log($"Saved Frontlines results for encounter {encounter.Id}: {result.Rows.Count} players, your team {result.YourTeam}, winner {result.WinningTeam}.");
    }

    private static void Log(string message) => Plugin.PluginLog.Information($"[PvP] {message}");
}
