using System;
using System.Collections.Generic;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.DutyState;

namespace HaveWeMet;

/// <summary>
/// Manages player locations based on territory changes and game data.
/// Provides events for location start and end points.
/// </summary>
public class PlayerLocationManager
{
    #region Fields

    private uint CurrentTerritoryType;
    public event LocationDelegate? OnLocationStarted;
    public event LocationDelegate? OnLocationEnded;
    public event Action? OnLoggedOut;

    #endregion

    #region Methods

    /// <summary>
    /// Starts the location manager and begins processing territory changes.
    /// </summary>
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

    /// <summary>
    /// Retrieves the current location based on the territory type.
    /// </summary>
    /// <returns>The current location as a <see cref="LocationData" />.</returns>
    public LocationData? GetCurrentLocation()
    {
        return Sheets.Locations.GetValueOrDefault(this.CurrentTerritoryType);
    }

    /// <summary>
    /// Disposes the location manager and stops processing territory changes.
    /// </summary>
    public void Dispose()
    {
        Plugin.ClientStateHandler.TerritoryChanged -= this.ProcessTerritoryChange;
        Plugin.ClientStateHandler.Logout -= this.OnLogout;
        Plugin.ClientStateHandler.Login -= this.OnLogin;
        Plugin.DutyState.DutyCompleted -= this.OnDutyCompleted;
        Plugin.DutyState.DutyWiped -= this.OnDutyWiped;
        this.OnLocationStarted = null;
        this.OnLocationEnded = null;
        this.OnLoggedOut = null;
    }

    private void ProcessTerritoryChange(uint new_territory_type)
    {
        if (new_territory_type == this.CurrentTerritoryType)
        {
            return;
        }

        SafeAction.Run(ServiceContext.DeepDungeonService.LeaveSet, "Failed to record leaving a floor set.");
        this.EndLocation(this.CurrentTerritoryType);
        this.StartLocation(new_territory_type);
        this.CurrentTerritoryType = new_territory_type;
    }

    private void EndLocation(uint territory_type)
    {
        if (territory_type == 0 ||
            !Sheets.Locations.TryGetValue(territory_type, out var location))
        {
            return;
        }

        SafeAction.Run(() => this.OnLocationEnded?.Invoke(location), $"Failed to end location {territory_type}.");
    }

    private void StartLocation(uint territory_type)
    {
        if (territory_type == 0)
        {
            return;
        }

        if (!Sheets.Locations.TryGetValue(territory_type, out var location))
        {
            Plugin.PluginLog.Warning($"[Tracking] Territory {territory_type} is not in the location sheet, so no encounter was started.");
            return;
        }

        Plugin.PluginLog.Information($"[Tracking] Location started: territory {territory_type} ({location.LocationType}).");
        SafeAction.Run(() => this.OnLocationStarted?.Invoke(location), $"Failed to start location {territory_type}.");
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

    public delegate void LocationDelegate(LocationData toad_location);

    #endregion
}
