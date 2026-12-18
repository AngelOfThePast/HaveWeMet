using HaveWeMet.Resource;

namespace HaveWeMet.Handler;

using System;
using Dalamud.Game.Command;

public static class CommandHandler
{
    #region Fields

    private static readonly string[] PlayerWindowCommands = ["/havewemet", "/hwm"];
    private const string CurrentPartyArgument = "pty";
    public static event PlayerWindowToggledDelegate? OnPlayerWindowToggled;
    public static event CurrentPartyRequestedDelegate? OnCurrentPartyRequested;

    #endregion

    #region Methods

    public static void Start()
    {
        Plugin.PluginLog.Verbose("Entering CommandHandler.Start()");
        foreach (var command in PlayerWindowCommands)
        {
            Plugin.CommandManager.AddHandler(command, new CommandInfo((_, arguments) => OnCommand(arguments))
            {
                HelpMessage = Language.ShowHideHaveWeMet,
                ShowInHelp = command == PlayerWindowCommands[0],
            });
        }
    }

    private static void OnCommand(string arguments)
    {
        var isCurrentPartyRequest = arguments.Trim().Equals(CurrentPartyArgument, StringComparison.OrdinalIgnoreCase);
        if (isCurrentPartyRequest)
        {
            OnCurrentPartyRequested?.Invoke();
        }
        else
        {
            OnPlayerWindowToggled?.Invoke();
        }
    }

    public static void Dispose()
    {
        foreach (var command in PlayerWindowCommands)
        {
            Plugin.CommandManager.RemoveHandler(command);
        }
    }

    #endregion

    #region Nested Classes

    public delegate void PlayerWindowToggledDelegate();

    public delegate void CurrentPartyRequestedDelegate();

    #endregion
}
