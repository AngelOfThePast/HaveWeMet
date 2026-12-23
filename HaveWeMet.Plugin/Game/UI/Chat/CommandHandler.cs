using System;
using Dalamud.Game.Command;

namespace HaveWeMet;

public static class CommandHandler
{
    #region Fields

    private const string CurrentPartyArgument = "pty";

    #endregion

    #region Properties

    private static string[] PlayerWindowCommands { get; } = ["/havewemet", "/hwm"];

    #endregion

    #region Events

    public static event Action? PlayerWindowToggled;
    public static event Action? CurrentPartyRequested;

    #endregion

    #region Start and Stop

    public static void Start()
    {
        foreach (var command in PlayerWindowCommands)
        {
            Plugin.CommandManager.AddHandler(command, new CommandInfo((_, arguments) => OnCommand(arguments))
            {
                HelpMessage = Language.ShowHideHaveWeMet,
                ShowInHelp = command == PlayerWindowCommands[0],
            });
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

    #region Game Events

    private static void OnCommand(string arguments)
    {
        if (arguments.Trim().Equals(CurrentPartyArgument, StringComparison.OrdinalIgnoreCase))
        {
            CurrentPartyRequested?.Invoke();
        }
        else
        {
            PlayerWindowToggled?.Invoke();
        }
    }

    #endregion
}
