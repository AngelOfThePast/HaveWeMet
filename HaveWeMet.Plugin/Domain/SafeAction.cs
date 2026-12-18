using System;

namespace HaveWeMet;

public static class SafeAction
{
    #region Methods

    public static void Run(Action action, string failureMessage)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, failureMessage);
        }
    }

    #endregion
}
