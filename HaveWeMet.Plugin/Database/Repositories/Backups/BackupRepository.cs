using System.Collections.Generic;
using System.Data;
using AutoMapper;

namespace HaveWeMet;

public class BackupRepository : RepositoryBase
{
    #region Constructors

    public BackupRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Get

    public List<Backup> GetAllBackups()
    {
        const string sql = "SELECT * FROM backups";
        return this.ReadAs<BackupDTO, Backup>(sql, null, "get all backups");
    }

    public List<Backup> GetAllUnprotectedBackups()
    {
        const string sql = "SELECT * FROM backups WHERE is_protected = @is_protected ORDER BY created";
        return this.ReadAs<BackupDTO, Backup>(sql, new { is_protected = 0 }, "get unprotected backups");
    }

    public Backup? GetLatestBackup()
    {
        const string sql = @"SELECT * FROM backups ORDER BY created DESC LIMIT 1";
        var latestBackupDTO = this.ReadFirst<BackupDTO>(sql, null, "get the latest backup");
        return latestBackupDTO != null ? this.Mapper.Map<Backup>(latestBackupDTO) : null;
    }

    #endregion

    #region Add

    public int CreateBackup(Backup new_backup, bool set_timestamps = true)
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

        return this.Insert(insertSql, newBackupDTO, "create backup");
    }

    #endregion

    #region Delete

    public bool DeleteBackup(int backup_id)
    {
        const string sql = @"DELETE FROM backups WHERE id = @id";
        return this.Run(sql, new { id = backup_id }, $"delete backup with ID {backup_id}");
    }

    #endregion
}
