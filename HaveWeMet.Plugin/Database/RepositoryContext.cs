using System;
using System.Data;
using AutoMapper;
using FluentDapperLite.Extension;
using System.Text.Json;
using Dapper;
using FluentDapperLite.Maintenance;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace HaveWeMet;

public static class RepositoryContext
{
    #region Fields

    private const long WeekInMilliseconds = 7 * 24 * 60 * 60 * 1000;

    #endregion

    #region Properties

    public static BackupRepository BackupRepository { get; set; } = null!;

    public static GroupRepository GroupRepository { get; set; } = null!;

    public static EncounterRepository EncounterRepository { get; set; } = null!;

    public static PlayerRepository PlayerRepository { get; set; } = null!;

    public static ConfigRepository ConfigRepository { get; set; } = null!;

    public static TagRepository TagRepository { get; set; } = null!;

    public static PlayerEncounterRepository PlayerEncounterRepository { get; set; } = null!;

    public static PlayerNameWorldHistoryRepository PlayerNameWorldHistoryRepository { get; set; } = null!;

    public static PlayerCustomizeHistoryRepository PlayerCustomizeHistoryRepository { get; set; } = null!;

    public static PlayerGroupRepository PlayerGroupRepository { get; set; } = null!;

    public static PlayerTagRepository PlayerTagRepository { get; set; } = null!;

    public static PlayerConfigRepository PlayerConfigRepository { get; set; } = null!;

    public static LocalPlayerRepository LocalPlayerRepository { get; set; } = null!;

    public static SocialListRepository SocialListRepository { get; set; } = null!;

    public static SocialListMemberRepository SocialListMemberRepository { get; set; } = null!;

    public static EncounterEventRepository EncounterEventRepository { get; set; } = null!;

    public static DeepDungeonSaveRepository DeepDungeonSaveRepository { get; set; } = null!;

    public static HuntTrainRepository HuntTrainRepository { get; set; } = null!;

    public static FateRepository FateRepository { get; set; } = null!;

    public static InteractionRepository InteractionRepository { get; set; } = null!;

    public static TreasureDungeonRepository TreasureDungeonRepository { get; set; } = null!;

    private static string DatabaseFolder { get; set; } = string.Empty;
    private static IDbConnection Database { get; set; } = null!;
    private static IMapper Mapper { get; set; } = null!;

    #endregion

    #region Start and Stop

    public static void Initialize(string path)
    {
        DatabaseFolder = path;
        Database = SQLiteDbConnectionBuilder.Build(path);

        Mapper = new MapperConfiguration(c =>
        {
            c.AddProfile<BackupMappingProfile>();
            c.AddProfile<GroupMappingProfile>();
            c.AddProfile<EncounterMappingProfile>();
            c.AddProfile<PlayerCustomizeHistoryMappingProfile>();
            c.AddProfile<PlayerEncounterMappingProfile>();
            c.AddProfile<PlayerMappingProfile>();
            c.AddProfile<PlayerNameWorldHistoryMappingProfile>();
            c.AddProfile<PlayerConfigMappingProfile>();
            c.AddProfile<PlayerTagMappingProfile>();
            c.AddProfile<TagMappingProfile>();
            c.AddProfile<LocalPlayerMappingProfile>();
            c.AddProfile<SocialListMappingProfile>();
            c.AddProfile<SocialListMemberMappingProfile>();
        }).CreateMapper();

        BackupRepository = new BackupRepository(Database, Mapper);
        GroupRepository = new GroupRepository(Database, Mapper);
        EncounterRepository = new EncounterRepository(Database, Mapper);
        PlayerRepository = new PlayerRepository(Database, Mapper);
        ConfigRepository = new ConfigRepository(Database, Mapper);
        PlayerEncounterRepository = new PlayerEncounterRepository(Database, Mapper);
        TagRepository = new TagRepository(Database, Mapper);
        PlayerNameWorldHistoryRepository = new PlayerNameWorldHistoryRepository(Database, Mapper);
        PlayerCustomizeHistoryRepository = new PlayerCustomizeHistoryRepository(Database, Mapper);
        PlayerGroupRepository = new PlayerGroupRepository(Database, Mapper);
        PlayerTagRepository = new PlayerTagRepository(Database, Mapper);
        PlayerConfigRepository = new PlayerConfigRepository(Database, Mapper);
        LocalPlayerRepository = new LocalPlayerRepository(Database, Mapper);
        SocialListRepository = new SocialListRepository(Database, Mapper);
        SocialListMemberRepository = new SocialListMemberRepository(Database, Mapper);
        EncounterEventRepository = new EncounterEventRepository(Database, Mapper);
        DeepDungeonSaveRepository = new DeepDungeonSaveRepository(Database, Mapper);
        HuntTrainRepository = new HuntTrainRepository(Database, Mapper);
        FateRepository = new FateRepository(Database, Mapper);
        InteractionRepository = new InteractionRepository(Database, Mapper);
        TreasureDungeonRepository = new TreasureDungeonRepository(Database, Mapper);
        RunWinePragmas();
        RunWeeklyMaintenance();
    }

    private static void RunWinePragmas()
    {
        if (!Plugin.IsOnWine)
        {
            return;
        }

        Plugin.PluginLog.Debug("Wine detected, running Wine specific pragmas.");
        using var command = Database.CreateCommand();
        command.CommandText = "PRAGMA cache_size = 32768;";
        command.ExecuteNonQuery();
    }

    public static void Dispose()
    {
        try
        {
            Database.Dispose();
        }
        catch (Exception)
        {
            Plugin.PluginLog.Warning("Failed to dispose RepositoryContext");
        }
    }

    #endregion

    #region Get

    public static string ExecuteSqlQuery(string sql)
    {
        Plugin.PluginLog.Debug($"Executing SQL query: {sql}.");
        try
        {
            if (!sql.StartsWith("PRAGMA", StringComparison.OrdinalIgnoreCase) && !sql.StartsWith("SELECT", StringComparison.OrdinalIgnoreCase))
            {
                return Language.SQLExecutorRestriction;
            }

            using var reader = SQLiteDbConnectionBuilder.Build(DatabaseFolder);
            reader.Execute("PRAGMA query_only = ON");
            var results = reader.Query<dynamic>(sql).AsList();
            return JsonSerializer.Serialize(results, new JsonSerializerOptions { WriteIndented = true });
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to execute query: {sql}.", sql);
            return ex.Message;
        }
    }

    #endregion

    #region Add

    // Changes that are only in the write-ahead log so far are left out of the file itself, so copying data.db would miss them.
    public static void CopyDatabase(string copy_path)
    {
        using var reader = SQLiteDbConnectionBuilder.Build(DatabaseFolder);
        reader.Execute("VACUUM INTO @copy_path", new { copy_path });
    }

    #endregion

    #region Update

    public static void CleanUpAfterDeleting() => SafeAction.Run(RunMaintenance, "Failed to clean up the database after deleting records.");

    private static void RunWeeklyMaintenance()
    {
        var config = ConfigRepository.GetPluginConfig();
        if (config != null && Clock.Now - config.MaintenanceLastRunOn >= WeekInMilliseconds)
        {
            try
            {
                Plugin.PluginLog.Verbose($"Running maintenance. Last run: {config.MaintenanceLastRunOn}");
                RunMaintenance();
                config.MaintenanceLastRunOn = Clock.Now;
                ConfigRepository.UpdatePluginConfig(config);
            }
            catch
            {
                // Closing the database lets its file be repaired or replaced while the game is running.
                Database.Dispose();
                throw;
            }
        }
    }

    private static void RunMaintenance()
    {
        lock (RepositoryBase.SaveTurn)
        {
            SQLiteDbMaintenance.Reindex(Database);
            SQLiteDbMaintenance.Vacuum(Database);
            SQLiteDbMaintenance.Analyze(Database);
            SQLiteDbMaintenance.Optimize(Database);
        }
    }

    #endregion
}
