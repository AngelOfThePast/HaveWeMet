using Dalamud.Game.Command;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Glasswork.Dalamud;

namespace GlassDemo;

/// <summary>
/// The plugin: creates the Glasswork host, registers <c>/glassdemo</c>, and draws the window every frame between
/// the host's <see cref="GlassworkHost.BeginFrame"/> and <see cref="GlassworkHost.EndFrame"/>.
/// </summary>
public sealed class Plugin : IDalamudPlugin
{
    private const string CommandName = "/glassdemo";

    private readonly IDalamudPluginInterface pluginInterface;
    private readonly ICommandManager commandManager;
    private readonly GlassworkHost host;
    private readonly MainWindow window;

    /// <summary>Creates the plugin: the host first, then the window and the command.</summary>
    /// <param name="pluginInterface">Dalamud's plugin interface.</param>
    /// <param name="commandManager">Dalamud's chat command registry.</param>
    /// <param name="log">The plugin's log.</param>
    public Plugin(IDalamudPluginInterface pluginInterface, ICommandManager commandManager, IPluginLog log)
    {
        this.pluginInterface = pluginInterface;
        this.commandManager = commandManager;
        host = new GlassworkHost(pluginInterface, log);
        window = new MainWindow(host);
        commandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
        {
            HelpMessage = "Toggles the GlassDemo window.",
        });
        pluginInterface.UiBuilder.Draw += OnDraw;
        pluginInterface.UiBuilder.OpenMainUi += OnOpenMainUi;
        pluginInterface.UiBuilder.OpenConfigUi += OnOpenMainUi;
    }

    /// <summary>Unsubscribes from drawing first, so no glass callback is recorded after the host's memory is freed, then disposes the host.</summary>
    public void Dispose()
    {
        pluginInterface.UiBuilder.Draw -= OnDraw;
        pluginInterface.UiBuilder.OpenMainUi -= OnOpenMainUi;
        pluginInterface.UiBuilder.OpenConfigUi -= OnOpenMainUi;
        commandManager.RemoveHandler(CommandName);
        host.Dispose();
    }

    private void OnDraw()
    {
        host.BeginFrame();
        window.Draw();
        host.EndFrame();
    }

    private void OnOpenMainUi() => window.Open();

    private void OnCommand(string command, string arguments) => window.Toggle();
}
