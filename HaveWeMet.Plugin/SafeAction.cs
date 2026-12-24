using System;

namespace HaveWeMet;

public static class SafeAction
{
    #region Actions

    public static bool Run(Action action, string failure_message)
    {
        try
        {
            action();
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, failure_message);
            return false;
        }
    }

    #endregion
}
