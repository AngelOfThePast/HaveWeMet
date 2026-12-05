using System;

namespace HaveWeMet.Domain;

public static class SafeAction
{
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
}
