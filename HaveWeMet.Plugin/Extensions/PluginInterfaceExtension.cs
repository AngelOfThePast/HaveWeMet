using System;
using System.IO;
using System.Linq;
using Dalamud.Plugin;

namespace HaveWeMet;

public static class PluginInterfaceExtension
{
    #region Methods

    public static string WindowsPluginBackupDirectory(this IDalamudPluginInterface plugin_interface)
    {
        var appDataDir = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var backupsDir = Path.Combine(appDataDir, "XIVLauncher", $"{plugin_interface.InternalName.FirstCharToLower()}Backups");
        Directory.CreateDirectory(backupsDir);
        return backupsDir;
    }

    public static string PluginBackupDirectory(this IDalamudPluginInterface plugin_interface)
    {
        var configDir = plugin_interface.ConfigDirectory.Parent;
        var appDir = configDir?.Parent;
        if (appDir == null)
        {
            return WindowsPluginBackupDirectory(plugin_interface); // use as a fallback
        }

        var backupsDir = Path.Combine(appDir.FullName, $"{plugin_interface.InternalName.FirstCharToLower()}Backups");
        Directory.CreateDirectory(backupsDir);
        return backupsDir;
    }

    public static bool IsDifferentVersionLoaded(this IDalamudPluginInterface plugin_interface, string version = "Canary")
    {
        var internalName = plugin_interface.InternalName;
        var otherName = $"{internalName}{version}";
        if (internalName.EndsWith(version, StringComparison.CurrentCulture))
        {
            otherName = internalName.Replace(version, string.Empty);
        }

        return plugin_interface.InstalledPlugins.FirstOrDefault(p => p.Name == otherName)?.IsLoaded == true;
    }

    #endregion
}
