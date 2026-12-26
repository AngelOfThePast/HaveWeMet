using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace HaveWeMet;

public static unsafe class BrawlerResultsWatcher
{
    #region Start and Stop

    public static void Start()
    {
        Plugin.AddonLifecycle.RegisterListener(AddonEvent.PostSetup, BrawlerScores.ResultsAddon, OnResults);
        Plugin.AddonLifecycle.RegisterListener(AddonEvent.PostRefresh, BrawlerScores.ResultsAddon, OnResults);
    }

    public static void Dispose() => Plugin.AddonLifecycle.UnregisterListener(OnResults);

    #endregion

    #region Game Events

    private static void OnResults(AddonEvent event_type, AddonArgs args)
    {
        SafeAction.Run(() => RecordScores((AtkUnitBase*)args.Addon.Address), "Failed to record Keybound Brawler scores.");
    }

    private static void RecordScores(AtkUnitBase* addon)
    {
        var match = ServiceContext.EncounterService.CurrentEncounter;
        if (addon != null && addon->AtkValuesCount > 0 && match?.SaveEncounter == true && DutyCategories.IsKeyboundBrawler(match.TerritoryTypeId))
        {
            BrawlerScores.Record(match, AddonValues.Read(addon));
        }
    }

    #endregion
}
