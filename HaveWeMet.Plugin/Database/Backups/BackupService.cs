using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Dalamud.Utility;

namespace HaveWeMet;

public class BackupService
{
    #region Fields

    private const string DatabaseFileName = "data.db";
    private const int MaxUnprotectedBackups = 5;
    private const long AutomaticBackupInterval = 12 * 60 * 60 * 1000;

    #endregion

    #region Properties

    private string PluginDir { get; set; } = null!;
    private string BackupDir { get; set; } = null!;
    private int PluginVersion { get; set; }

    #endregion

    #region Start and Stop

    public void Startup()
    {
        var config = ServiceContext.ConfigService.GetConfig();
        this.PluginDir = Plugin.PluginInterface.GetPluginConfigDirectory();
        this.BackupDir = Plugin.PluginInterface.PluginBackupDirectory();
        this.PluginVersion = config.PluginVersion;
        Directory.CreateDirectory(this.PluginDir);
        Directory.CreateDirectory(this.BackupDir);

        this.MoveOldBackups(Path.Combine(this.PluginDir, "backups"));
        if (Util.IsWine())
        {
            this.MoveOldBackups(Plugin.PluginInterface.WindowsPluginBackupDirectory());
        }

        this.AddFoundBackups();
        this.RunAutomaticBackup();
        this.RunUpgradeBackup(config);
        this.ForgetMissingBackups();
        this.AutoDeleteBackups();
    }

    private void MoveOldBackups(string old_backup_dir)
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

    private void AddFoundBackups()
    {
        var knownNames = GetBackups().Select(b => b.Name)
                                     .ToHashSet();
        foreach (var foundFile in new DirectoryInfo(this.BackupDir).GetFiles().Where(f => !knownNames.Contains(f.Name)))
        {
            if (foundFile.Extension == ".zip")
            {
                RepositoryContext.BackupRepository.CreateBackup(FoundBackup(foundFile), false);
            }
            else
            {
                Plugin.PluginLog.Warning($"Found unknown file in backup directory: {foundFile.Name}");
            }
        }
    }

    private static Backup FoundBackup(FileInfo found_file)
    {
        var hasNamedTime = long.TryParse(Regex.Match(found_file.Name, @"\d{13}").Value, out var namedTime);
        return new Backup
        {
            Name = found_file.Name,
            Size = found_file.Length,
            BackupType = FoundBackupType(found_file.Name),
            IsProtected = true,
            Created = hasNamedTime ? namedTime : new DateTimeOffset(found_file.CreationTimeUtc).ToUnixTimeMilliseconds(),
            Updated = hasNamedTime ? namedTime : new DateTimeOffset(found_file.LastWriteTimeUtc).ToUnixTimeMilliseconds(),
        };
    }

    private static BackupType FoundBackupType(string file_name)
    {
        if (file_name.Contains("UPGRADE"))
        {
            return BackupType.Upgrade;
        }

        return file_name.Contains("AUTOMATIC") ? BackupType.Automatic : BackupType.Unknown;
    }

    private void RunAutomaticBackup()
    {
        var latestBackup = RepositoryContext.BackupRepository.GetLatestBackup();
        if (latestBackup == null || latestBackup.Created + AutomaticBackupInterval < DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())
        {
            Plugin.PluginLog.Verbose("Running automatic backup.");
            this.RunBackup(BackupType.Automatic);
        }
    }

    private void RunUpgradeBackup(PluginConfig config)
    {
        Plugin.PluginLog.Verbose($"Checking for upgrade backup. Last backup version: {config.LastVersionBackup}. Current plugin version: {this.PluginVersion}.");
        if (config.LastVersionBackup < this.PluginVersion)
        {
            Plugin.PluginLog.Verbose($"Running upgrade backup from v{config.LastVersionBackup} to v{this.PluginVersion}.");
            this.RunBackup(BackupType.Upgrade);
            config.LastVersionBackup = this.PluginVersion;
            ServiceContext.ConfigService.SaveConfig(config);
        }
    }

    private void ForgetMissingBackups()
    {
        foreach (var missingBackup in GetBackups().Where(b => !File.Exists(Path.Combine(this.BackupDir, b.Name))))
        {
            Plugin.PluginLog.Verbose($"Backup {missingBackup.Name} is missing. Marking as deleted.");
            RepositoryContext.BackupRepository.DeleteBackup(missingBackup.Id);
        }
    }

    #endregion

    #region Get

    public static List<Backup> GetBackups()
    {
        return RepositoryContext.BackupRepository.GetAllBackups().OrderByDescending(b => b.Created)
                                                                 .ToList();
    }

    #endregion

    #region Add

    public void RunBackup(BackupType backup_type)
    {
        var newBackup = this.CreateBackupEntry(backup_type);
        var copiedDatabase = Path.Combine(this.BackupDir, DatabaseFileName);
        if (!File.Exists(copiedDatabase))
        {
            File.Copy(Path.Combine(this.PluginDir, DatabaseFileName), copiedDatabase);
        }

        BackupFiles.CompressAndDeleteFile(copiedDatabase, newBackup.Name);
        newBackup.Size = new FileInfo(Path.Combine(this.BackupDir, newBackup.Name)).Length;
        RepositoryContext.BackupRepository.CreateBackup(newBackup);
    }

    private Backup CreateBackupEntry(BackupType backup_type)
    {
        var currentTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        return new Backup
        {
            BackupType = backup_type,
            Created = currentTime,
            IsRestorable = true,
            IsProtected = backup_type != BackupType.Automatic && backup_type != BackupType.Manual,
            Notes = string.Empty,
            Name = $"v{this.PluginVersion}_{currentTime}.zip",
        };
    }

    #endregion

    #region Delete

    public void AutoDeleteBackups()
    {
        var unprotectedBackups = RepositoryContext.BackupRepository.GetAllUnprotectedBackups();
        foreach (var oldBackup in unprotectedBackups.SkipLast(MaxUnprotectedBackups))
        {
            this.DeleteBackup(oldBackup);
        }
    }

    public bool DeleteBackup(Backup backup_to_delete)
    {
        try
        {
            File.Delete(Path.Combine(this.BackupDir, backup_to_delete.Name));
            return RepositoryContext.BackupRepository.DeleteBackup(backup_to_delete.Id);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to delete {backup_to_delete.Name}.");
            return false;
        }
    }

    #endregion
}
