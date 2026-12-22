using System;
using System.IO;
using System.Linq;
using Dalamud.Plugin;

namespace HaveWeMet;

public static class PluginInterfaceExtensions
{
    #region Methods

    public static string WindowsPluginBackupDirectory(this IDalamudPluginInterface plugin_interface)
    {
        var appDataDir = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var backupsDir = Path.Combine(appDataDir, "XIVLauncher", $"{FirstCharToLower(plugin_interface.InternalName)}Backups");
        Directory.CreateDirectory(backupsDir);
        return backupsDir;
    }

    public static string PluginBackupDirectory(this IDalamudPluginInterface plugin_interface)
    {
        var appDir = plugin_interface.ConfigDirectory.Parent?.Parent;
        if (appDir == null)
        {
            return WindowsPluginBackupDirectory(plugin_interface); // use as a fallback
        }

        var backupsDir = Path.Combine(appDir.FullName, $"{FirstCharToLower(plugin_interface.InternalName)}Backups");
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

    public static int GetPluginVersion(this IDalamudPluginInterface plugin_interface)
    {
        var currentVersion = plugin_interface.IsTesting ? plugin_interface.Manifest.TestingAssemblyVersion : plugin_interface.Manifest.AssemblyVersion;
        return (currentVersion!.Major * 1000000) + (currentVersion.Minor * 10000) + (currentVersion.Build * 100) + currentVersion.Revision;
    }

    private static string FirstCharToLower(string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return input;
        }

        return char.ToLowerInvariant(input[0]) + input[1..];
    }

    #endregion
}
