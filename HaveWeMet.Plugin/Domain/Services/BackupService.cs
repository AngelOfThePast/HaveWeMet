using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Util = Dalamud.Utility.Util;

namespace HaveWeMet;

public class BackupService
{
    #region Fields

    private string PluginDir = null!;
    private string BackupDir = null!;
    private int PluginVersion;
    private int LastVersionBackup;

    #endregion

    #region Methods

    public static List<Backup> GetBackups()
    {
        var backups = RepositoryContext.BackupRepository.GetAllBackups() ?? [];
        return backups.OrderByDescending(b => b.Created)
                      .ToList();
    }

    public static List<Backup> GetUnprotectedBackups()
    {
        return RepositoryContext.BackupRepository.GetAllUnprotectedBackups() ?? new List<Backup>();
    }

    public void Startup()
    {
        Plugin.PluginLog.Verbose("Entering BackupService.Startup()");
        this.PluginDir = Plugin.PluginInterface.GetPluginConfigDirectory();
        this.BackupDir = Plugin.PluginInterface.PluginBackupDirectory();
        this.PluginVersion = ServiceContext.ConfigService.GetConfig().PluginVersion;
        this.LastVersionBackup = ServiceContext.ConfigService.GetConfig().LastVersionBackup;
        this.RunStartupChecks();
    }

    public void AutoDeleteBackups()
    {
        const int maxBackups = 5;

        Plugin.PluginLog.Verbose("Entering BackupService.AutoDeleteBackups()");
        var unprotectedBackups = GetUnprotectedBackups();
        if (unprotectedBackups is not { Count: > maxBackups })
        {
            return;
        }

        while (unprotectedBackups.Count > maxBackups)
        {
            this.DeleteBackup(unprotectedBackups[0]);
            unprotectedBackups.RemoveAt(0);
        }
    }

    public bool DeleteBackup(Backup backup)
    {
        Plugin.PluginLog.Verbose($"Entering BackupService.DeleteBackup(): {backup.Name}");
        try
        {
            File.Delete(Path.Combine(this.BackupDir, backup.Name));
            RepositoryContext.BackupRepository.DeleteBackup(backup.Id);
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error($"Failed to delete {backup.Name}.", ex);
            return false;
        }
    }

    public void RunBackup(BackupType backup_type)
    {
        Plugin.PluginLog.Verbose($"Entering BackupService.RunBackup(): {backup_type}");
        var backup = this.CreateBackupEntry(backup_type);
        if (!File.Exists(Path.Combine(this.BackupDir, "data.db")))
        {
            File.Copy(Path.Combine(this.PluginDir, "data.db"), Path.Combine(this.BackupDir, "data.db"));
        }

        FileHelper.CompressFile(Path.Combine(this.BackupDir, "data.db"), backup.Name);
        var fileInfo = new FileInfo(Path.Combine(this.BackupDir, backup.Name));
        backup.Size = fileInfo.Length;

        RepositoryContext.BackupRepository.CreateBackup(backup);
    }

    private Backup CreateBackupEntry(BackupType type)
    {
        var currentTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        bool isProtected;
        switch (type)
        {
            case BackupType.Automatic:
            case BackupType.Manual:
                isProtected = false;
                break;
            case BackupType.Upgrade:
            case BackupType.Unknown:
            default:
                isProtected = true;
                break;
        }

        var backup = new Backup
        {
            BackupType = type,
            Created = currentTime,
            IsRestorable = true,
            IsProtected = isProtected,
            Notes = string.Empty,
            Name = $"v{this.PluginVersion}_{currentTime}.zip",
        };

        return backup;
    }

    private void MigrateBackups(string old_backup_dir)
    {
        try
        {
            if (Directory.Exists(old_backup_dir))
            {
                foreach (var file in Directory.GetFiles(old_backup_dir))
                {
                    File.Move(file, Path.Combine(this.BackupDir, Path.GetFileName(file)));
                }

                if (!Directory.EnumerateFileSystemEntries(old_backup_dir).Any())
                {
                    Directory.Delete(old_backup_dir);
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to move old backups to new directory.");
        }

    }

    private void RunStartupChecks()
    {
        // setup directories
        Directory.CreateDirectory(this.PluginDir);
        Directory.CreateDirectory(this.BackupDir);

        // move files in old backup dir to new one
        this.MigrateBackups(Path.Combine(this.PluginDir, "backups"));
        if (Util.IsWine())
        {
            this.MigrateBackups(Plugin.PluginInterface.WindowsPluginBackupDirectory());
        }

        // create backup records for discovered files
        var files = Directory.GetFiles(this.BackupDir);
        foreach (var file in files)
        {
            var fileInfo = new FileInfo(file);
            if (!fileInfo.Extension.Equals(".zip", StringComparison.Ordinal))
            {
                Plugin.PluginLog.Warning($"Found unknown file in backup directory: {fileInfo.Name}");
                continue;
            }

            var backup = GetBackups().FirstOrDefault(b => b.Name.Equals(fileInfo.Name, StringComparison.Ordinal));
            if (backup != null)
            {
                continue;
            }

            DateTimeOffset creationTime = fileInfo.CreationTimeUtc;
            DateTimeOffset modificationTime = fileInfo.LastWriteTimeUtc;
            var creationTimestamp = creationTime.ToUnixTimeMilliseconds();
            var modificationTimestamp = modificationTime.ToUnixTimeMilliseconds();
            var backupType = fileInfo.Name switch
            {
                { } name when name.Contains("UPGRADE") => BackupType.Upgrade,
                { } name when name.Contains("AUTOMATIC") => BackupType.Automatic,
                _ => BackupType.Unknown,
            };

            var regex = new Regex(@"\d{13}", RegexOptions.Compiled);
            var match = regex.Match(fileInfo.Name);
            if (match.Success)
            {
                if (long.TryParse(match.Value, out var filenameTimestamp))
                {
                    creationTimestamp = filenameTimestamp;
                    modificationTimestamp = filenameTimestamp;
                }
            }

            backup = new Backup
            {
                Name = fileInfo.Name,
                Size = fileInfo.Length,
                BackupType = backupType,
                IsProtected = true,
                Created = creationTimestamp,
                Updated = modificationTimestamp,
            };
            RepositoryContext.BackupRepository.CreateBackup(backup, false);
        }

        // Run automatic scheduled backup if needed
        const long backupInterval = 43200000;
        var latestBackup = RepositoryContext.BackupRepository.GetLatestBackup();
        if (latestBackup == null ||
            latestBackup.Created + backupInterval < DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())
        {
            Plugin.PluginLog.Verbose($"Running automatic backup.");
            this.RunBackup(BackupType.Automatic);
        }

        // Run upgrade backup if needed
        var config = ServiceContext.ConfigService.GetConfig();
        Plugin.PluginLog.Verbose($"Checking for upgrade backup. Last backup version: {this.LastVersionBackup}. Current plugin version: {this.PluginVersion}.");
        if (this.LastVersionBackup < this.PluginVersion)
        {
            Plugin.PluginLog.Verbose($"Running upgrade backup from v{this.LastVersionBackup} to v{this.PluginVersion}.");
            this.RunBackup(BackupType.Upgrade);
            this.LastVersionBackup = this.PluginVersion;
            config.LastVersionBackup = this.PluginVersion;
            ServiceContext.ConfigService.SaveConfig(config);
        }
        else
        {
            Plugin.PluginLog.Verbose($"No upgrade backup needed.");
        }

        // Clean up deleted backup records
        foreach (var backup in GetBackups().Where(b => !File.Exists(Path.Combine(this.BackupDir, b.Name))))
        {
            Plugin.PluginLog.Verbose($"Backup {backup.Name} is missing. Marking as deleted.");
            RepositoryContext.BackupRepository.DeleteBackup(backup.Id);
        }

        // delete old backups
        this.AutoDeleteBackups();
    }

    #endregion
}
