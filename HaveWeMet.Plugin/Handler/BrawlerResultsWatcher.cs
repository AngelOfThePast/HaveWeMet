using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace HaveWeMet;

public static unsafe class BrawlerResultsWatcher
{
    #region Methods

    public static void Start()
    {
        Plugin.AddonLifecycle.RegisterListener(AddonEvent.PostSetup, BrawlerScores.ResultsAddon, OnResults);
        Plugin.AddonLifecycle.RegisterListener(AddonEvent.PostRefresh, BrawlerScores.ResultsAddon, OnResults);
    }

    public static void Dispose()
    {
        Plugin.AddonLifecycle.UnregisterListener(OnResults);
    }

    private static void OnResults(AddonEvent event_type, AddonArgs args)
    {
        SafeAction.Run(() => Record((AtkUnitBase*)args.Addon.Address), "record Keybound Brawler scores");
    }

    private static void Record(AtkUnitBase* addon)
    {
        if (addon == null ||
            addon->AtkValuesCount == 0)
        {
            return;
        }

        if (ServiceContext.EncounterService.CurrentEncounter is { SaveEncounter: true } encounter &&
            DutyCategories.IsKeyboundBrawler(encounter.TerritoryTypeId))
        {
            BrawlerScores.Record(encounter, AddonValues.Read(addon));
        }
    }

    #endregion
}
