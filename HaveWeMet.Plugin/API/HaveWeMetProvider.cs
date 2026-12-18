using System;

using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;

// ReSharper disable InconsistentNaming
namespace HaveWeMet;

/// <summary>
/// IPC for HaveWeMet plugin.
/// </summary>
public class HaveWeMetProvider
{
    #region Fields

    /// <summary>
    /// API Version.
    /// </summary>
    public const string LabelProviderApiVersion = "HaveWeMet.APIVersion";
    /// <summary>
    /// GetPlayerCurrentNameWorld.
    /// </summary>
    public const string LabelProviderGetPlayerCurrentNameWorld = "HaveWeMet.GetPlayerCurrentNameWorld";
    /// <summary>
    /// GetPlayerNotes.
    /// </summary>
    public const string LabelProviderGetPlayerNotes = "HaveWeMet.GetPlayerNotes";
    /// <summary>
    /// GetAllPlayerNameWorldHistories.
    /// </summary>
    public const string LabelProviderGetAllPlayerNameWorldHistories = "HaveWeMet.GetAllPlayerNameWorldHistories";
    /// <summary>
    /// API.
    /// </summary>
    public readonly IHaveWeMetAPI API;
    /// <summary>
    /// ProviderAPIVersion.
    /// </summary>
    public readonly ICallGateProvider<int>? ProviderAPIVersion;
    /// <summary>
    /// GetPlayerCurrentNameWorld.
    /// </summary>
    public readonly ICallGateProvider<string, uint, string>? ProviderGetPlayerCurrentNameWorld;
    /// <summary>
    /// GetPlayerNotes.
    /// </summary>
    public readonly ICallGateProvider<string, uint, string>? ProviderGetPlayerNotes;
    /// <summary>
    /// ProviderGetAllPlayerNameWorldHistories.
    /// </summary>
    public readonly ICallGateProvider<((string, uint), (string, uint)[])[]>? ProviderGetAllPlayerNameWorldHistories;

    #endregion

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="HaveWeMetProvider"/> class.
    /// </summary>
    /// <param name="pluginInterface">plugin interface.</param>
    /// <param name="api">plugin api.</param>
    public HaveWeMetProvider(IDalamudPluginInterface plugin_interface, IHaveWeMetAPI api)
    {
        Plugin.PluginLog.Verbose("Entering HaveWeMetProvider");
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

    /// <summary>
    /// Dispose IPC.
    /// </summary>
    public void Dispose()
    {
        Plugin.PluginLog.Verbose("Entering HaveWeMetProvider.Dispose");
        this.ProviderAPIVersion?.UnregisterFunc();
        this.ProviderGetPlayerCurrentNameWorld?.UnregisterFunc();
        this.ProviderGetPlayerNotes?.UnregisterFunc();
        this.ProviderGetAllPlayerNameWorldHistories?.UnregisterFunc();
    }

    #endregion
}
