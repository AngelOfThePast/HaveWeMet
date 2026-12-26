using System;
using System.Collections.Generic;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.DutyState;

namespace HaveWeMet;

public class TerritoryWatcher
{
    #region Properties

    private uint CurrentTerritoryId { get; set; }

    #endregion

    #region Events

    public event Action<Territory>? TerritoryEntered;
    public event Action<Territory>? TerritoryExited;
    public event Action? LoggedOut;

    #endregion

    #region Start and Stop

    public void Start()
    {
        Plugin.ClientStateHandler.TerritoryChanged += this.ChangeTerritory;
        Plugin.ClientStateHandler.Logout += this.OnLogout;
        Plugin.ClientStateHandler.Login += this.OnLogin;
        Plugin.DutyState.DutyCompleted += this.OnDutyCompleted;
        Plugin.DutyState.DutyWiped += this.OnDutyWiped;
        if (Plugin.ClientStateHandler.IsLoggedIn)
        {
            this.ChangeTerritory(Plugin.ClientStateHandler.TerritoryType);
        }
    }

    public void Dispose()
    {
        Plugin.ClientStateHandler.TerritoryChanged -= this.ChangeTerritory;
        Plugin.ClientStateHandler.Logout -= this.OnLogout;
        Plugin.ClientStateHandler.Login -= this.OnLogin;
        Plugin.DutyState.DutyCompleted -= this.OnDutyCompleted;
        Plugin.DutyState.DutyWiped -= this.OnDutyWiped;
        this.TerritoryEntered = null;
        this.TerritoryExited = null;
        this.LoggedOut = null;
    }

    #endregion

    #region Game Events

    private void OnDutyCompleted(IDutyStateEventArgs args) => SafeAction.Run(CompleteUnlessReplay, "Failed to record duty clear.");

    private static void CompleteUnlessReplay()
    {
        Plugin.PluginLog.Debug($"[Clears] DutyCompleted event received from Dalamud in duty {CurrentPlace.DutyId}, territory {CurrentPlace.TerritoryId}.");

        if (IsReplayPlaying())
        {
            Plugin.PluginLog.Debug("[Clears] Ignored because a Duty Recorder replay is playing.");
            return;
        }

        SafeAction.Run(() => PullTracker.EndPull(true), "Failed to record the clearing pull.");
        ServiceContext.EncounterService.CompleteCurrentEncounter();
        ServiceContext.DeepDungeonService.CompleteSet();
    }

    private void OnDutyWiped(IDutyStateEventArgs args)
    {
        if (IsReplayPlaying())
        {
            return;
        }

        SafeAction.Run(() => PullTracker.EndPull(false), "Failed to record the wiped pull.");
        SafeAction.Run(ServiceContext.EncounterService.RecordWipe, "Failed to record duty wipe.");
        SafeAction.Run(ServiceContext.DeepDungeonService.RecordWipe, "Failed to record a floor set wipe.");
    }

    private static bool IsReplayPlaying() => Plugin.ConditionHandler.Any(ConditionFlag.DutyRecorderPlayback);

    private void OnLogin()
    {
        var territoryId = (uint)Plugin.ClientStateHandler.TerritoryType;
        if (territoryId != 0)
        {
            this.ChangeTerritory(territoryId);
        }
    }

    private void OnLogout(int type, int code)
    {
        this.LoggedOut?.Invoke();
        this.CurrentTerritoryId = 0;
    }

    #endregion

    #region Responses

    public Territory? GetCurrentTerritory() => Sheets.TerritoryLookup.GetValueOrDefault(this.CurrentTerritoryId);

    #endregion

    #region Helpers

    private void ChangeTerritory(uint new_territory_id)
    {
        if (new_territory_id == this.CurrentTerritoryId)
        {
            return;
        }

        SafeAction.Run(ServiceContext.DeepDungeonService.LeaveSet, "Failed to record leaving a floor set.");

        if (Sheets.TerritoryLookup.TryGetValue(this.CurrentTerritoryId, out var exitedTerritory) && this.CurrentTerritoryId != 0)
        {
            SafeAction.Run(() => this.TerritoryExited?.Invoke(exitedTerritory), $"Failed to end location {this.CurrentTerritoryId}.");
        }

        this.StartLocation(new_territory_id);
        this.CurrentTerritoryId = new_territory_id;
    }

    private void StartLocation(uint territory_id)
    {
        if (Sheets.TerritoryLookup.TryGetValue(territory_id, out var enteredTerritory) && territory_id != 0)
        {
            Plugin.PluginLog.Debug($"[Tracking] Location started: territory {territory_id} ({enteredTerritory.LocationType}), duty {CurrentPlace.DutyId}.");
            SafeAction.Run(() => this.TerritoryEntered?.Invoke(enteredTerritory), $"Failed to start location {territory_id}.");
        }
        else if (territory_id != 0)
        {
            Plugin.PluginLog.Warning($"[Tracking] Territory {territory_id} is not in the location sheet, so no encounter was started.");
        }
    }

    #endregion
}
