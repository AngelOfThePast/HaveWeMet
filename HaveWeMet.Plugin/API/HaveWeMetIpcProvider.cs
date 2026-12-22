using System;

using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;

// ReSharper disable InconsistentNaming
namespace HaveWeMet;

public class HaveWeMetIpcProvider
{
    #region Fields

    public const string LabelProviderApiVersion = "HaveWeMet.APIVersion";
    public const string LabelProviderGetPlayerCurrentNameWorld = "HaveWeMet.GetPlayerCurrentNameWorld";
    public const string LabelProviderGetPlayerNotes = "HaveWeMet.GetPlayerNotes";
    public const string LabelProviderGetAllPlayerNameWorldHistories = "HaveWeMet.GetAllPlayerNameWorldHistories";
    public readonly IHaveWeMetAPI API;
    public readonly ICallGateProvider<int>? ProviderAPIVersion;
    public readonly ICallGateProvider<string, uint, string>? ProviderGetPlayerCurrentNameWorld;
    public readonly ICallGateProvider<string, uint, string>? ProviderGetPlayerNotes;
    public readonly ICallGateProvider<((string, uint), (string, uint)[])[]>? ProviderGetAllPlayerNameWorldHistories;

    #endregion

    #region Constructors

    public HaveWeMetIpcProvider(IDalamudPluginInterface plugin_interface, IHaveWeMetAPI api)
    {
        Plugin.PluginLog.Verbose("Entering HaveWeMetIpcProvider");
        this.API = api;

        try
        {
            this.ProviderAPIVersion = plugin_interface.GetIpcProvider<int>(LabelProviderApiVersion);
            this.ProviderAPIVersion.RegisterFunc(() => api.APIVersion);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error($"Error registering IPC provider for {LabelProviderApiVersion}:\n{ex}");
        }

        try
        {
            this.ProviderGetPlayerCurrentNameWorld = plugin_interface.GetIpcProvider<string, uint, string>(LabelProviderGetPlayerCurrentNameWorld);
            this.ProviderGetPlayerCurrentNameWorld.RegisterFunc(api.GetPlayerCurrentNameWorld);
        }
        catch (Exception e)
        {
            Plugin.PluginLog.Error($"Error registering IPC provider for {LabelProviderGetPlayerCurrentNameWorld}:\n{e}");
        }

        try
        {
            this.ProviderGetPlayerNotes = plugin_interface.GetIpcProvider<string, uint, string>(LabelProviderGetPlayerNotes);
            this.ProviderGetPlayerNotes.RegisterFunc(api.GetPlayerNotes);
        }
        catch (Exception e)
        {
            Plugin.PluginLog.Error($"Error registering IPC provider for {LabelProviderGetPlayerNotes}:\n{e}");
        }

        try
        {
            this.ProviderGetAllPlayerNameWorldHistories = plugin_interface.GetIpcProvider<((string, uint), (string, uint)[])[]>(LabelProviderGetAllPlayerNameWorldHistories);
            this.ProviderGetAllPlayerNameWorldHistories.RegisterFunc(api.GetAllPlayerNameWorldHistories);
        }
        catch (Exception e)
        {
            Plugin.PluginLog.Error($"Error registering IPC provider for {LabelProviderGetAllPlayerNameWorldHistories}:\n{e}");
        }
    }

    #endregion

    #region Methods

    public void Dispose()
    {
        Plugin.PluginLog.Verbose("Entering HaveWeMetIpcProvider.Dispose");
        this.ProviderAPIVersion?.UnregisterFunc();
        this.ProviderGetPlayerCurrentNameWorld?.UnregisterFunc();
        this.ProviderGetPlayerNotes?.UnregisterFunc();
        this.ProviderGetAllPlayerNameWorldHistories?.UnregisterFunc();
    }

    #endregion
}
