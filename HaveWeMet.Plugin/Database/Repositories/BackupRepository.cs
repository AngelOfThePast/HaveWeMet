using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;

using Dapper;
using FluentDapperLite.Repository;

namespace HaveWeMet;

public class BackupRepository : BaseRepository
{
    #region Constructors

    public BackupRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Methods

    public List<Backup>? GetAllBackups()
    {
        Plugin.PluginLog.Verbose("Entering BackupRepository.GetAllBackups()");
        try
        {
            const string sql = "SELECT * FROM backups";
            return this.Connection.Query<BackupDTO>(sql).Select(d => this.Mapper.Map<Backup>(d))
                                                        .ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to get all backups.");
            return null;
        }
    }

    public List<Backup>? GetAllUnprotectedBackups()
    {
        Plugin.PluginLog.Verbose("Entering BackupRepository.GetAllUnprotectedBackups()");
        try
        {
            const string sql = "SELECT * FROM backups WHERE is_protected = @is_protected ORDER BY created";
            return this.Connection.Query<BackupDTO>(sql, new { is_protected = 0 }).Select(d => this.Mapper.Map<Backup>(d))
                                                                                  .ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to get unprotected backups.");
            return null;
        }
    }

    public int CreateBackup(Backup new_backup, bool set_timestamps = true)
    {
        Plugin.PluginLog.Verbose($"Entering BackupRepository.CreateBackup(), backup: {new_backup.Name}");
        try
        {
            var newBackupDTO = this.Mapper.Map<BackupDTO>(new_backup);
            if (set_timestamps)
            {
                SetCreateTimestamp(newBackupDTO);
            }

            const string insertSql = @"INSERT INTO backups
                                (created, updated, backup_type, name, size, is_restorable, is_protected, notes)
                                VALUES (@created, @updated, @backup_type, @name, @size, @is_restorable, @is_protected, @notes)
                                RETURNING id";

            return this.Connection.ExecuteScalar<int>(insertSql, newBackupDTO);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to create backup.", new_backup);
            return 0;
        }
    }

    public bool DeleteBackup(int backup_id)
    {
        Plugin.PluginLog.Verbose($"Entering BackupRepository.DeleteBackup(): {backup_id}");
        try
        {
            const string sql = @"DELETE FROM backups WHERE id = @id";
            this.Connection.Execute(sql, new { id = backup_id });
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to delete backup with ID {backup_id}.");
            return false;
        }
    }

    public Backup? GetLatestBackup()
    {
        Plugin.PluginLog.Verbose("Entering BackupRepository.GetLatestBackup()");
        try
        {
            const string sql = @"SELECT * FROM backups ORDER BY created DESC LIMIT 1";
            var latestBackupDTO = this.Connection.QueryFirstOrDefault<BackupDTO>(sql);
            return latestBackupDTO != null ? this.Mapper.Map<Backup>(latestBackupDTO) : null;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to get the latest backup.");
            return null;
        }
    }

    #endregion
}
