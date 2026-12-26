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

    #endregion

    #region Properties

    private static Lazy<string> ResetPrompt { get; } = new(() => Plugin.DataManager.GetExcelSheet<Addon>().GetRow(ResetPromptAddonId).Text.ExtractText());
    private static ShownMenu? Menu { get; set; }
    private static SaveSlot? PickedSlot { get; set; }

    #endregion

    #region Start and Stop

    public void Start()
    {
        Plugin.AddonLifecycle.RegisterListener(AddonEvent.PostSetup, SaveMenuName, OnSaveMenuShown);
        Plugin.AddonLifecycle.RegisterListener(AddonEvent.PostRefresh, SaveMenuName, OnSaveMenuShown);
        Plugin.AddonLifecycle.RegisterListener(AddonEvent.PostReceiveEvent, SaveMenuName, OnSaveMenuClicked);
        Plugin.AddonLifecycle.RegisterListener(AddonEvent.PostReceiveEvent, ConfirmDialogName, OnConfirmClicked);
    }

    public void Dispose() => Plugin.AddonLifecycle.UnregisterListener(OnSaveMenuShown, OnSaveMenuClicked, OnConfirmClicked);

    #endregion

    #region Game Events

    private static void OnSaveMenuShown(AddonEvent event_type, AddonArgs args)
    {
        SafeAction.Run(() => ReconcileSaves((AtkUnitBase*)args.Addon.Address), "Failed to reconcile deep dungeon saves.");
    }

    private static void ReconcileSaves(AtkUnitBase* addon)
    {
        Menu = null;
        var contentId = Plugin.PlayerState.ContentId;
        if (addon == null || contentId == 0)
        {
            return;
        }

        var territoryId = (uint)Plugin.ClientStateHandler.TerritoryType;
        var deepDungeonId = DeepDungeonSaveSlots.DeepDungeonAt(territoryId);
        if (deepDungeonId == null)
        {
            Plugin.PluginLog.Warning($"[Deep Dungeon] Save menu opened in territory {territoryId}, which isn't a known deep dungeon entrance.");
            return;
        }

        var values = AddonValues.Read(addon);
        var slots = DeepDungeonSaveSlots.Parse(values, deepDungeonId.Value);
        if (slots == null)
        {
            Plugin.PluginLog.Warning("[Deep Dungeon] Couldn't read the save menu's slots, so no saves were changed.");
            return;
        }

        Menu = new ShownMenu(contentId, deepDungeonId.Value, slots, values.Any(v => v.Text == ResetPrompt.Value));
        Plugin.PluginLog.Debug($"[Deep Dungeon] Save menu shows {string.Join(", ", slots)}.");
        ServiceContext.DeepDungeonService.ReconcileSaves(contentId, deepDungeonId.Value, slots);
    }

    private static void OnSaveMenuClicked(AddonEvent event_type, AddonArgs args)
    {
        SafeAction.Run(() => PickSlot((AddonReceiveEventArgs)args), "Failed to pick a deep dungeon save slot.");
    }

    private static void PickSlot(AddonReceiveEventArgs click)
    {
        if (click.AtkEventType != AddonEventType.ListItemClick || click.AtkEventData == 0 || Menu?.IsResetMenu != true)
        {
            return;
        }

        var index = ((AtkEventData*)click.AtkEventData)->ListItemData.SelectedIndex;
        PickedSlot = Menu.Slots.FirstOrDefault(s => s.Index == index);
        Plugin.PluginLog.Debug($"[Deep Dungeon] Picked save slot {index} to delete ({PickedSlot?.ToString() ?? "empty"}).");
    }

    private static void OnConfirmClicked(AddonEvent event_type, AddonArgs args)
    {
        SafeAction.Run(() => AbandonPickedSlot((AddonReceiveEventArgs)args), "Failed to abandon a deleted deep dungeon save.");
    }

    private static void AbandonPickedSlot(AddonReceiveEventArgs click)
    {
        if (click.AtkEventType != AddonEventType.ButtonClick || Plugin.GameGui.GetAddonByName(SaveMenuName).IsNull)
        {
            return;
        }

        var deletedSlot = PickedSlot;
        PickedSlot = null;
        if (click.EventParam == YesButtonParam && Menu != null && deletedSlot != null)
        {
            ServiceContext.DeepDungeonService.AbandonSlot(Menu.ContentId, Menu.DeepDungeonId, deletedSlot);
        }
    }

    #endregion

    #region Nested Classes

    private record ShownMenu(ulong ContentId, uint DeepDungeonId, List<SaveSlot> Slots, bool IsResetMenu);

    #endregion
}
