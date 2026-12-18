using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.Addon.Events;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public unsafe class DeepDungeonSaveMenuWatcher
{
    #region Fields

    private const string SaveMenuName = "DeepDungeonSaveData";
    private const string ConfirmDialogName = "SelectYesno";
    private const uint YesButtonParam = 0;
    private const uint ResetPromptAddonId = 10464;
    private static readonly Lazy<string> ResetPrompt = new(() => Plugin.DataManager.GetExcelSheet<Addon>().GetRow(ResetPromptAddonId).Text.ExtractText());
    private static ShownMenu? Menu;
    private static SaveSlot? PickedSlot;

    #endregion

    #region Methods

    public void Start()
    {
        Plugin.AddonLifecycle.RegisterListener(AddonEvent.PostSetup, SaveMenuName, OnSaveMenuShown);
        Plugin.AddonLifecycle.RegisterListener(AddonEvent.PostRefresh, SaveMenuName, OnSaveMenuShown);
        Plugin.AddonLifecycle.RegisterListener(AddonEvent.PostReceiveEvent, SaveMenuName, OnSaveMenuClicked);
        Plugin.AddonLifecycle.RegisterListener(AddonEvent.PostReceiveEvent, ConfirmDialogName, OnConfirmClicked);
    }

    public void Dispose()
    {
        Plugin.AddonLifecycle.UnregisterListener(OnSaveMenuShown, OnSaveMenuClicked, OnConfirmClicked);
    }

    private static void OnSaveMenuShown(AddonEvent event_type, AddonArgs args)
    {
        SafeAction.Run(() => ReconcileSaves((AtkUnitBase*)args.Addon.Address), "reconcile deep dungeon saves");
    }

    private static void OnSaveMenuClicked(AddonEvent event_type, AddonArgs args)
    {
        if (args is not AddonReceiveEventArgs { AtkEventType: AddonEventType.ListItemClick } click ||
            click.AtkEventData == 0 ||
            Menu is not { IsResetMenu: true } menu)
        {
            return;
        }

        var index = ((AtkEventData*)click.AtkEventData)->ListItemData.SelectedIndex;
        PickedSlot = menu.Slots.FirstOrDefault(s => s.Index == index);
        Plugin.PluginLog.Information($"[Deep Dungeon] Picked save slot {index} to delete ({PickedSlot?.ToString() ?? "empty"}).");
    }

    private static void OnConfirmClicked(AddonEvent event_type, AddonArgs args)
    {
        if (args is not AddonReceiveEventArgs { AtkEventType: AddonEventType.ButtonClick } click ||
            !IsSaveMenuOpen())
        {
            return;
        }

        if (click.EventParam == YesButtonParam &&
            Menu is { } menu &&
            PickedSlot is { } slot)
        {
            SafeAction.Run(() => ServiceContext.DeepDungeonService.AbandonSlot(menu.ContentId, menu.DeepDungeonId, slot), "abandon a deleted deep dungeon save");
        }

        PickedSlot = null;
    }

    private static bool IsSaveMenuOpen()
    {
        return !Plugin.GameGui.GetAddonByName(SaveMenuName).IsNull;
    }

    private static void ReconcileSaves(AtkUnitBase* addon)
    {
        Menu = null;
        var contentId = Plugin.PlayerState.ContentId;
        if (addon == null ||
            contentId == 0)
        {
            return;
        }

        var territoryId = (uint)Plugin.ClientStateHandler.TerritoryType;
        if (DeepDungeonSaveSlots.DeepDungeonAt(territoryId) is not { } deepDungeonId)
        {
            Plugin.PluginLog.Information($"[Deep Dungeon] Save menu opened in territory {territoryId}, which isn't a known deep dungeon entrance.");
            return;
        }

        var values = AddonValues.Read(addon);
        if (DeepDungeonSaveSlots.Parse(values) is not { } slots)
        {
            Plugin.PluginLog.Information("[Deep Dungeon] Couldn't read the save menu's slots, so no saves were changed.");
            return;
        }

        Menu = new ShownMenu(contentId, deepDungeonId, slots, values.Any(v => v.Text == ResetPrompt.Value));
        Plugin.PluginLog.Information($"[Deep Dungeon] Save menu shows {string.Join(", ", slots)}.");
        ServiceContext.DeepDungeonService.ReconcileSaves(contentId, deepDungeonId, slots);
    }

    #endregion

    #region Nested Classes

    private record ShownMenu(ulong ContentId, uint DeepDungeonId, List<SaveSlot> Slots, bool IsResetMenu);

    #endregion
}
