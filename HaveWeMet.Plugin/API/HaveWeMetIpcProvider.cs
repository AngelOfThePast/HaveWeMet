using System;

using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;

// ReSharper disable InconsistentNaming
namespace HaveWeMet;

public class HaveWeMetIpcProvider
{
    #region Fields

    private const string ApiVersionLabel = "HaveWeMet.APIVersion";
    private const string GetPlayerCurrentNameWorldLabel = "HaveWeMet.GetPlayerCurrentNameWorld";
    private const string GetPlayerNotesLabel = "HaveWeMet.GetPlayerNotes";
    private const string GetAllPlayerNameWorldHistoriesLabel = "HaveWeMet.GetAllPlayerNameWorldHistories";

    #endregion

    #region Properties

    private ICallGateProvider<int>? ApiVersion { get; set; }
    private ICallGateProvider<string, uint, string>? GetPlayerCurrentNameWorld { get; set; }
    private ICallGateProvider<string, uint, string>? GetPlayerNotes { get; set; }
    private ICallGateProvider<((string, uint), (string, uint)[])[]>? GetAllPlayerNameWorldHistories { get; set; }

    #endregion

    #region Constructors

    public HaveWeMetIpcProvider(IDalamudPluginInterface plugin_interface, IHaveWeMetAPI api)
    {
        Register(ApiVersionLabel, () =>
        {
            this.ApiVersion = plugin_interface.GetIpcProvider<int>(ApiVersionLabel);
            this.ApiVersion.RegisterFunc(() => api.APIVersion);
        });

        Register(GetPlayerCurrentNameWorldLabel, () =>
        {
            this.GetPlayerCurrentNameWorld = plugin_interface.GetIpcProvider<string, uint, string>(GetPlayerCurrentNameWorldLabel);
            this.GetPlayerCurrentNameWorld.RegisterFunc(api.GetPlayerCurrentNameWorld);
        });

        Register(GetPlayerNotesLabel, () =>
        {
            this.GetPlayerNotes = plugin_interface.GetIpcProvider<string, uint, string>(GetPlayerNotesLabel);
            this.GetPlayerNotes.RegisterFunc(api.GetPlayerNotes);
        });

        Register(GetAllPlayerNameWorldHistoriesLabel, () =>
        {
            this.GetAllPlayerNameWorldHistories = plugin_interface.GetIpcProvider<((string, uint), (string, uint)[])[]>(GetAllPlayerNameWorldHistoriesLabel);
            this.GetAllPlayerNameWorldHistories.RegisterFunc(api.GetAllPlayerNameWorldHistories);
        });
    }

    #endregion

    #region Start and Stop

    private static void Register(string label, Action register) => SafeAction.Run(register, $"Failed to register the IPC provider for {label}.");

    public void Dispose()
    {
        this.ApiVersion?.UnregisterFunc();
        this.GetPlayerCurrentNameWorld?.UnregisterFunc();
        this.GetPlayerNotes?.UnregisterFunc();
        this.GetAllPlayerNameWorldHistories?.UnregisterFunc();
    }

    #endregion
}
