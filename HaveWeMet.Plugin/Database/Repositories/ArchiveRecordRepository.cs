using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;

using Dapper;
using FluentDapperLite.Repository;

namespace HaveWeMet;

public class ArchiveRecordRepository : BaseRepository
{
    #region Constructors

    public ArchiveRecordRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Methods

    public bool CreateArchiveRecord(ArchiveRecord archive_record)
    {
        Plugin.PluginLog.Verbose("Entering ArchiveRecordRepository.CreateArchiveRecord()");
        using var transaction = this.Connection.BeginTransaction();
        try
        {
            var migrationArchiveDTO = this.Mapper.Map<ArchiveRecordDTO>(archive_record);
            SetCreateTimestamp(migrationArchiveDTO);

            const string sql =
                "INSERT INTO archive_records (archive_type, data, created, updated) " +
                "VALUES (@archive_type, @data, @created, @updated)";
            this.Connection.Execute(sql, migrationArchiveDTO, transaction);

            transaction.Commit();
            return true;
        }
        catch (Exception ex)
        {
            transaction.Rollback();
            Plugin.PluginLog.Error(ex, "Failed to create new migration archive.");
            return false;
        }
    }

    public bool CreateArchiveRecords(IEnumerable<ArchiveRecord> migration_archive_records)
    {
        Plugin.PluginLog.Verbose("Entering ArchiveRecordRepository.CreateArchiveRecords()");
        using var transaction = this.Connection.BeginTransaction();
        try
        {
            const string sql = @"
            INSERT INTO archive_records (
                archive_type,
                data,
                created,
                updated)
            VALUES (
                @archive_type,
                @data,
                @created,
                @updated)";

            var migrationArchiveDTOs = migration_archive_records
                .Select(this.Mapper.Map<ArchiveRecordDTO>)
                .ToList();

            foreach (var dto in migrationArchiveDTOs)
            {
                SetCreateTimestamp(dto);
            }

            this.Connection.Execute(sql, migrationArchiveDTOs, transaction);

            transaction.Commit();
            return true;
        }
        catch (Exception ex)
        {
            transaction.Rollback();
            Plugin.PluginLog.Error(ex, "Failed to create new migration archives.");
            return false;
        }
    }

    #endregion
}
