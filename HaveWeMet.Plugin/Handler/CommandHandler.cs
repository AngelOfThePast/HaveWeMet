using HaveWeMet.Resource;

namespace HaveWeMet.Handler;

using Dalamud.Game.Command;

public static class CommandHandler
{
    private static readonly string[] PlayerWindowCommands = ["/havewemet", "/hwm"];

    public delegate void PlayerWindowToggledDelegate();

    public static event PlayerWindowToggledDelegate? OnPlayerWindowToggled;

    public static void Start()
    {
        Plugin.PluginLog.Verbose("Entering CommandHandler.Start()");
        foreach (var command in PlayerWindowCommands)
        {
            Plugin.CommandManager.AddHandler(command, new CommandInfo((_, _) => { OnPlayerWindowToggled?.Invoke(); })
            {
                HelpMessage = Language.ShowHideHaveWeMet,
                ShowInHelp = command == PlayerWindowCommands[0],
            });
        }
    }

    public static void Dispose()
    {
        foreach (var command in PlayerWindowCommands)
            Plugin.CommandManager.RemoveHandler(command);
    }
}
