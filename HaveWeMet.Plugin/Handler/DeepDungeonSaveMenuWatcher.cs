using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.Addon.Events;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using FFXIVClientStructs.FFXIV.Component.GUI;
using HaveWeMet.Domain;
using Lumina.Excel.Sheets;

namespace HaveWeMet.Handler;

public unsafe class DeepDungeonSaveMenuWatcher
{
    private const string SaveMenuName = "DeepDungeonSaveData";
    private const string ConfirmDialogName = "SelectYesno";
    private const uint YesButtonParam = 0;
    private const uint ResetPromptAddonId = 10464;

    private record ShownMenu(ulong ContentId, uint DeepDungeonId, List<SaveSlot> Slots, bool IsResetMenu);

    private static readonly Lazy<string> ResetPrompt = new(() => Plugin.DataManager.GetExcelSheet<Addon>().GetRow(ResetPromptAddonId).Text.ExtractText());

    private static ShownMenu? Menu;
    private static SaveSlot? PickedSlot;

    public void Start()
    {
        Plugin.AddonLifecycle.RegisterListener(AddonEvent.PostSetup, SaveMenuName, OnSaveMenuShown);
        Plugin.AddonLifecycle.RegisterListener(AddonEvent.PostRefresh, SaveMenuName, OnSaveMenuShown);
        Plugin.AddonLifecycle.RegisterListener(AddonEvent.PostReceiveEvent, SaveMenuName, OnSaveMenuClicked);
        Plugin.AddonLifecycle.RegisterListener(AddonEvent.PostReceiveEvent, ConfirmDialogName, OnConfirmClicked);
    }

    public void Dispose() => Plugin.AddonLifecycle.UnregisterListener(OnSaveMenuShown, OnSaveMenuClicked, OnConfirmClicked);

    private static void OnSaveMenuShown(AddonEvent eventType, AddonArgs args) =>
        SafeAction.Run(() => ReconcileSaves((AtkUnitBase*)args.Addon.Address), "reconcile deep dungeon saves");

    private static void OnSaveMenuClicked(AddonEvent eventType, AddonArgs args)
    {
        if (args is not AddonReceiveEventArgs { AtkEventType: AddonEventType.ListItemClick } click || click.AtkEventData == 0 || Menu is not { IsResetMenu: true } menu)
            return;

        var index = ((AtkEventData*)click.AtkEventData)->ListItemData.SelectedIndex;
        PickedSlot = menu.Slots.FirstOrDefault(slot => slot.Index == index);
        Plugin.PluginLog.Information($"[Deep Dungeon] Picked save slot {index} to delete ({PickedSlot?.ToString() ?? "empty"}).");
    }

    private static void OnConfirmClicked(AddonEvent eventType, AddonArgs args)
    {
        if (args is not AddonReceiveEventArgs { AtkEventType: AddonEventType.ButtonClick } click || !IsSaveMenuOpen())
            return;

        if (click.EventParam == YesButtonParam && Menu is { } menu && PickedSlot is { } slot)
            SafeAction.Run(() => ServiceContext.DeepDungeonService.AbandonSlot(menu.ContentId, menu.DeepDungeonId, slot), "abandon a deleted deep dungeon save");

        PickedSlot = null;
    }

    private static bool IsSaveMenuOpen() => !Plugin.GameGui.GetAddonByName(SaveMenuName).IsNull;

    private static void ReconcileSaves(AtkUnitBase* addon)
    {
        Menu = null;
        var contentId = Plugin.PlayerState.ContentId;
        if (addon == null || contentId == 0)
            return;

        var territoryId = (uint)Plugin.ClientStateHandler.TerritoryType;
        if (DeepDungeonSaveSlots.DeepDungeonAt(territoryId) is not { } deepDungeonId)
        {
            Plugin.PluginLog.Information($"[Deep Dungeon] Save menu opened in territory {territoryId}, which isn't a known deep dungeon entrance.");
            return;
        }

        var values = ReadValues(addon);
        if (DeepDungeonSaveSlots.Parse(values) is not { } slots)
        {
            Plugin.PluginLog.Information("[Deep Dungeon] Couldn't read the save menu's slots, so no saves were changed.");
            return;
        }

        Menu = new ShownMenu(contentId, deepDungeonId, slots, values.Any(value => value.Text == ResetPrompt.Value));
        Plugin.PluginLog.Information($"[Deep Dungeon] Save menu shows {string.Join(", ", slots)}.");
        ServiceContext.DeepDungeonService.ReconcileSaves(contentId, deepDungeonId, slots);
    }

    private static List<SaveMenuValue> ReadValues(AtkUnitBase* addon)
    {
        var values = new List<SaveMenuValue>(addon->AtkValuesCount);
        for (var index = 0; index < addon->AtkValuesCount; index++)
        {
            var value = addon->AtkValues[index];
            var number = value.Type == AtkValueType.UInt ? value.UInt : 0;
            values.Add(new SaveMenuValue(value.GetValueAsString() ?? string.Empty, number));
        }

        return values;
    }
}
