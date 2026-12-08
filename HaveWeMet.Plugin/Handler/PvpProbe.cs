using System;
using System.Linq;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using HaveWeMet.Domain;
using HaveWeMet.Models;

namespace HaveWeMet.Handler;

public static unsafe class PvpProbe
{
    private const long PlayerIntervalMilliseconds = 15000;
    private const string LogFileName = "pvp-probe.log";
    private const int MaxValues = 2000;
    private const char HudAddonPrefix = '_';

    private static long LastPlayerLog;

    public static void Start()
    {
        Plugin.AddonLifecycle.RegisterListener(AddonEvent.PostSetup, OnAddon);
        Plugin.AddonLifecycle.RegisterListener(AddonEvent.PostRefresh, OnAddon);
        Plugin.GameFramework.Update += OnUpdate;
    }

    public static void Dispose()
    {
        Plugin.AddonLifecycle.UnregisterListener(OnAddon);
        Plugin.GameFramework.Update -= OnUpdate;
    }

    private static bool InPvp() => DutyCategories.Of(Plugin.ClientStateHandler.TerritoryType) == DutyCategory.PvP;

    private static void OnAddon(AddonEvent eventType, AddonArgs args) =>
        SafeAction.Run(() => LogAddon(eventType, args), "log a PvP addon");

    private static void LogAddon(AddonEvent eventType, AddonArgs args)
    {
        if (!InPvp())
            return;

        var name = args.AddonName;
        if (name.StartsWith(HudAddonPrefix))
        {
            Write($"{eventType} {name}");
            return;
        }

        var addon = (AtkUnitBase*)args.Addon.Address;
        if (addon == null)
            return;

        var count = Math.Min((int)addon->AtkValuesCount, MaxValues);
        var values = Enumerable.Range(0, count).Select(index => $"{index}:{addon->AtkValues[index].Type}={addon->AtkValues[index].GetValueAsString()}");
        Write($"{eventType} {name} ({addon->AtkValuesCount} values) {string.Join(" | ", values)}");
    }

    private static void OnUpdate(IFramework framework) => SafeAction.Run(LogPlayers, "log PvP players");

    private static void LogPlayers()
    {
        var now = Environment.TickCount64;
        if (now - LastPlayerLog < PlayerIntervalMilliseconds || !InPvp())
            return;

        LastPlayerLog = now;
        var territoryId = Plugin.ClientStateHandler.TerritoryType;
        var partyIds = Plugin.PartyList.Select(member => member.EntityId).ToHashSet();
        var players = Plugin.ObjectTable.OfType<IPlayerCharacter>()
            .Select(player => $"{player.Name.TextValue}@{player.HomeWorld.RowId} job {player.ClassJob.RowId} flags {player.StatusFlags} party {partyIds.Contains(player.EntityId)}");
        Write($"Players in {territoryId} ({PvpModes.Of(territoryId)?.ToString() ?? "unknown mode"}): {string.Join(" ; ", players)}");
    }

    private static void Write(string line) =>
        System.IO.File.AppendAllText(System.IO.Path.Combine(Plugin.PluginInterface.GetPluginConfigDirectory(), LogFileName), $"{DateTime.Now:HH:mm:ss.fff} {line}{Environment.NewLine}");
}
