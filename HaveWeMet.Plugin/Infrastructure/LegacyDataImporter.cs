using System;
using System.IO;
using Dalamud.Plugin;

namespace HaveWeMet.Infrastructure;

public static class LegacyDataImporter
{
    #region Fields

    private const string LegacyPluginName = "PlayerTrack";
    private const string DatabaseFileName = "data.db";

    #endregion

    #region Methods

    public static void ImportIfNeeded(IDalamudPluginInterface pluginInterface)
    {
        try
        {
            var currentDirectory = pluginInterface.GetPluginConfigDirectory();
            var currentDatabase = Path.Combine(currentDirectory, DatabaseFileName);
            if (File.Exists(currentDatabase))
            {
                return;
            }

            var configsRoot = Directory.GetParent(currentDirectory)?.FullName;
            if (configsRoot == null)
            {
                return;
            }

            var legacyDatabase = Path.Combine(configsRoot, LegacyPluginName, DatabaseFileName);
            if (!File.Exists(legacyDatabase))
            {
                return;
            }

            Directory.CreateDirectory(currentDirectory);
            File.Copy(legacyDatabase, currentDatabase);
            Plugin.PluginLog.Information("Imported existing data from the PlayerTrack folder.");
        }
        catch (Exception exception)
        {
            Plugin.PluginLog.Error(exception, "Failed to import data from the PlayerTrack folder.");
        }
    }

    #endregion
}