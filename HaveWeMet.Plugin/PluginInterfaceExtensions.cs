using System;
using System.IO;
using System.Linq;
using Dalamud.Plugin;

namespace HaveWeMet;

public static class PluginInterfaceExtensions
{
    #region Answers

    public static string WindowsPluginBackupDirectory(this IDalamudPluginInterface plugin_interface)
    {
        var appDataFolder = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return CreateBackupDirectory(plugin_interface, Path.Combine(appDataFolder, "XIVLauncher"));
    }

    public static string PluginBackupDirectory(this IDalamudPluginInterface plugin_interface)
    {
        var launcherFolder = plugin_interface.ConfigDirectory.Parent?.Parent;
        return launcherFolder == null ? WindowsPluginBackupDirectory(plugin_interface) : CreateBackupDirectory(plugin_interface, launcherFolder.FullName);
    }

    private static string CreateBackupDirectory(IDalamudPluginInterface plugin_interface, string parent_folder)
    {
        var internalName = plugin_interface.InternalName;
        var backupFolder = Path.Combine(parent_folder, $"{char.ToLowerInvariant(internalName[0])}{internalName[1..]}Backups");
        Directory.CreateDirectory(backupFolder);
        return backupFolder;
    }

    public static bool IsDifferentVersionLoaded(this IDalamudPluginInterface plugin_interface, string version = "Canary")
    {
        var internalName = plugin_interface.InternalName;
        var isThatVersion = internalName.EndsWith(version, StringComparison.CurrentCulture);
        var otherName = isThatVersion ? internalName.Replace(version, string.Empty) : $"{internalName}{version}";

        return plugin_interface.InstalledPlugins.FirstOrDefault(p => p.Name == otherName)?.IsLoaded == true;
    }

    public static int GetPluginVersion(this IDalamudPluginInterface plugin_interface)
    {
        var currentVersion = plugin_interface.IsTesting ? plugin_interface.Manifest.TestingAssemblyVersion : plugin_interface.Manifest.AssemblyVersion;
        return (currentVersion!.Major * 1000000) + (currentVersion.Minor * 10000) + (currentVersion.Build * 100) + currentVersion.Revision;
    }

    #endregion
}
