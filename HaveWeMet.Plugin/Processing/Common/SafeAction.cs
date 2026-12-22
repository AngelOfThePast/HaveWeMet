using System;

namespace HaveWeMet;

public static class SafeAction
{
    #region Methods

    public static void Run(Action action, string failure_message)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, failure_message);
        }
    }

    #endregion
}
