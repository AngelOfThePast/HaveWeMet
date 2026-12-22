using System;
using System.Collections.Generic;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.DutyState;

namespace HaveWeMet;

public class TerritoryWatcher
{
    #region Fields

    private uint CurrentTerritoryType;
    public event TerritoryDelegate? OnTerritoryEntered;
    public event TerritoryDelegate? OnTerritoryExited;
    public event Action? OnLoggedOut;

    #endregion

    #region Methods

    public void Start()
    {
        Plugin.ClientStateHandler.TerritoryChanged += this.ProcessTerritoryChange;
        Plugin.ClientStateHandler.Logout += this.OnLogout;
        Plugin.ClientStateHandler.Login += this.OnLogin;
        Plugin.DutyState.DutyCompleted += this.OnDutyCompleted;
        Plugin.DutyState.DutyWiped += this.OnDutyWiped;
        if (Plugin.ClientStateHandler.IsLoggedIn)
        {
            this.ProcessTerritoryChange(Plugin.ClientStateHandler.TerritoryType);
        }
    }

    public Territory? GetCurrentTerritory()
    {
        return Sheets.TerritoryLookup.GetValueOrDefault(this.CurrentTerritoryType);
    }

    public void Dispose()
    {
        Plugin.ClientStateHandler.TerritoryChanged -= this.ProcessTerritoryChange;
        Plugin.ClientStateHandler.Logout -= this.OnLogout;
        Plugin.ClientStateHandler.Login -= this.OnLogin;
        Plugin.DutyState.DutyCompleted -= this.OnDutyCompleted;
        Plugin.DutyState.DutyWiped -= this.OnDutyWiped;
        this.OnTerritoryEntered = null;
        this.OnTerritoryExited = null;
        this.OnLoggedOut = null;
    }

    private void ProcessTerritoryChange(uint new_territory_type)
    {
        if (new_territory_type == this.CurrentTerritoryType)
        {
            return;
        }

        SafeAction.Run(ServiceContext.DeepDungeonService.LeaveSet, "Failed to record leaving a floor set.");

        var territoryType = this.CurrentTerritoryType;
        if (territoryType != 0 && Sheets.TerritoryLookup.TryGetValue(territoryType, out var exitedTerritory))
        {
            SafeAction.Run(() => this.OnTerritoryExited?.Invoke(exitedTerritory), $"Failed to end location {territoryType}.");
        }

        this.StartLocation(new_territory_type);
        this.CurrentTerritoryType = new_territory_type;
    }

    private void StartLocation(uint territory_type)
    {
        if (territory_type == 0)
        {
            return;
        }

        if (!Sheets.TerritoryLookup.TryGetValue(territory_type, out var enteredTerritory))
        {
            Plugin.PluginLog.Warning($"[Tracking] Territory {territory_type} is not in the location sheet, so no encounter was started.");
            return;
        }

        Plugin.PluginLog.Information($"[Tracking] Location started: territory {territory_type} ({enteredTerritory.LocationType}).");
        SafeAction.Run(() => this.OnTerritoryEntered?.Invoke(enteredTerritory), $"Failed to start location {territory_type}.");
    }

    private void OnDutyCompleted(IDutyStateEventArgs args)
    {
        SafeAction.Run(CompleteUnlessReplay, "Failed to record duty clear.");
    }

    private static void CompleteUnlessReplay()
    {
        Plugin.PluginLog.Information("[Clears] DutyCompleted event received from Dalamud.");

        if (IsReplayPlaying())
        {
            Plugin.PluginLog.Information("[Clears] Ignored because a Duty Recorder replay is playing.");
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

    private static bool IsReplayPlaying()
    {
        return Plugin.ConditionHandler.Any(ConditionFlag.DutyRecorderPlayback);
    }

    private void OnLogin()
    {
        var territoryType = (uint)Plugin.ClientStateHandler.TerritoryType;
        if (territoryType != 0)
        {
            this.ProcessTerritoryChange(territoryType);
        }
    }

    private void OnLogout(int type, int code)
    {
        this.OnLoggedOut?.Invoke();
        this.CurrentTerritoryType = 0;
    }

    #endregion

    #region Nested Classes

    public delegate void TerritoryDelegate(Territory changed_territory);

    #endregion
}
