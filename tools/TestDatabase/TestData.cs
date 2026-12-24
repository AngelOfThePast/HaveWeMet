using Microsoft.Data.Sqlite;

namespace TestDatabase;

public sealed class TestData : IDisposable
{
    #region Fields

    private const long FirstContentId = 18014498999000000;
    private const long Minute = 60000;
    private const int WhiteMage = 24;
    private const int BlackMage = 25;
    private const int HomeWorld = 79;
    private const int PartyFinderLeader = 23;

    // Settings, tags and your own characters stay. Everything about other people goes.
    private static readonly string[] KeptTables = ["version_info", "configs", "tags", "local_players", "player_config"];

    #endregion

    #region Properties

    private SqliteConnection Connection { get; }
    private Dictionary<string, int> PlayerIds { get; } = [];
    private long YourContentId { get; }

    public long Now { get; private set; }

    #endregion

    #region Constructors

    private TestData(SqliteConnection connection)
    {
        this.Connection = connection;
        this.YourContentId = this.ReadNumber("SELECT content_id FROM local_players ORDER BY updated DESC LIMIT 1");
        this.Now = DateTimeOffset.Now.AddDays(-2).ToUnixTimeMilliseconds();
    }

    #endregion

    #region Create

    public static TestData CreateFrom(string real_path, string test_path)
    {
        foreach (var oldFile in new[] { test_path, $"{test_path}-wal", $"{test_path}-shm" })
        {
            File.Delete(oldFile);
        }

        using (var real = Open(real_path, SqliteOpenMode.ReadOnly))
        {
            using var copy = real.CreateCommand();
            copy.CommandText = "VACUUM INTO $path";
            copy.Parameters.AddWithValue("$path", test_path);
            copy.ExecuteNonQuery();
        }

        var connection = Open(test_path, SqliteOpenMode.ReadWrite);
        RemovePeople(connection);
        return new TestData(connection);
    }

    private static SqliteConnection Open(string path, SqliteOpenMode mode)
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Mode = mode, Pooling = false, ForeignKeys = false }.ToString());
        connection.Open();
        return connection;
    }

    private static void RemovePeople(SqliteConnection connection)
    {
        var tables = new List<string>();
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%'";
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                tables.Add(reader.GetString(0));
            }
        }

        var deletes = tables.Except(KeptTables).Select(t => $"DELETE FROM \"{t}\";");
        using var clean = connection.CreateCommand();
        clean.CommandText = string.Concat(deletes)
                            + "DELETE FROM player_config WHERE player_id IS NOT NULL OR category_id IS NOT NULL;"
                            + "DELETE FROM configs WHERE key LIKE '%CategoryId%';"
                            + "DELETE FROM sqlite_sequence WHERE name NOT IN ('tags', 'local_players', 'player_config');"
                            + "VACUUM;";
        clean.ExecuteNonQuery();
    }

    #endregion

    #region Add

    public int AddRun(Run run)
    {
        var started = this.Now;
        var ended = started + (run.Minutes * Minute);
        var encounterId = this.AddEncounter(run.TerritoryId, started, ended, run.Session);
        this.Execute(
            "UPDATE encounters SET cleared = $cleared, wipes = $wipes, your_deaths = 0, your_jobs = $jobs, party_finder_message = $message, party_finder_listing_id = $listing WHERE id = $id",
            ("$cleared", run.IsCleared ? 1 : 0),
            ("$wipes", run.Wipes),
            ("$jobs", $"{BlackMage}"),
            ("$message", run.Leader == null ? null : "Made up for testing"),
            ("$listing", run.Leader == null ? null : encounterId),
            ("$id", encounterId));
        var party = run.Leader == null ? run.Players : run.Players.Prepend(run.Leader);
        foreach (var name in party)
        {
            this.AddToEncounter(encounterId, name, started, ended, name == run.Leader ? $"{PartyFinderLeader}" : string.Empty, true);
            this.Execute("UPDATE players SET seen_count = seen_count + 1 WHERE id = $id", ("$id", this.PlayerIds[name]));
        }

        this.Now = ended + (2 * Minute);
        return encounterId;
    }

    public int AddOverworld(string kind_column, int territory_id, int minutes, string? hunt_label = null, long? session = null)
    {
        var encounterId = this.AddEncounter(territory_id, this.Now, this.Now + (minutes * Minute), session);
        this.Execute($"UPDATE encounters SET {kind_column} = 1, hunt_label = $label, world_id = $world WHERE id = $id", ("$label", hunt_label), ("$world", HomeWorld), ("$id", encounterId));
        return encounterId;
    }

    public void FinishOverworld(int encounter_id) => this.Now = this.ReadNumber($"SELECT ended FROM encounters WHERE id = {encounter_id}") + (2 * Minute);

    public void AddPasserby(int encounter_id, string player_name)
    {
        this.AddToEncounter(encounter_id, player_name, this.Now, this.Now + Minute, string.Empty, false);
        this.Execute("UPDATE players SET overworld_seen_count = overworld_seen_count + 1 WHERE id = $id", ("$id", this.PlayerIds[player_name]));
    }

    public void AddCompanion(int encounter_id, string player_name)
    {
        this.AddToEncounter(encounter_id, player_name, this.Now, this.Now + Minute, string.Empty, false);
        this.Execute("UPDATE players SET seen_count = seen_count + 1 WHERE id = $id", ("$id", this.PlayerIds[player_name]));
    }

    public void AddFate(int encounter_id, int fate_id, int territory_id, double x, double z, int minutes_in, bool is_beaten, params string[] players)
    {
        var started = this.Now + (minutes_in * Minute);
        this.Execute(
            "INSERT INTO fate_marks (encounter_id, fate_id, territory_type_id, world_id, x, z, started, ended, beaten, player_ids) VALUES ($encounter, $fate, $territory, $world, $x, $z, $started, $ended, $beaten, $players)",
            ("$encounter", encounter_id),
            ("$fate", fate_id),
            ("$territory", territory_id),
            ("$world", HomeWorld),
            ("$x", x),
            ("$z", z),
            ("$started", started),
            ("$ended", started + (5 * Minute)),
            ("$beaten", is_beaten ? 1 : 0),
            ("$players", string.Join(',', players.Select(p => this.PlayerIds[p]))));
    }

    public void AddHuntMark(int encounter_id, int mark_id, int territory_id, double x, double z, int minutes_in)
    {
        var started = this.Now + (minutes_in * Minute);
        this.Execute(
            "INSERT INTO hunt_train_marks (encounter_id, mark_id, territory_type_id, x, z, started, ended) VALUES ($encounter, $mark, $territory, $x, $z, $started, $ended)",
            ("$encounter", encounter_id),
            ("$mark", mark_id),
            ("$territory", territory_id),
            ("$x", x),
            ("$z", z),
            ("$started", started),
            ("$ended", started + Minute));
    }

    public void AddSummons(int encounter_id, params int[] kinds)
    {
        foreach (var kind in kinds)
        {
            this.Execute(
                "INSERT INTO treasure_summons (encounter_id, name_id, kind, seen, beaten) VALUES ($encounter, 9780, $kind, (SELECT COUNT(*) FROM treasure_summons) + 1, 1)",
                ("$encounter", encounter_id),
                ("$kind", kind));
        }
    }

    public void AddGroup(string group_name, int rank, params string[] players)
    {
        var groupId = this.Insert("INSERT INTO categories (created, updated, name, rank) VALUES ($now, $now, $name, $rank)", ("$now", this.Now), ("$name", group_name), ("$rank", rank));
        foreach (var name in players)
        {
            this.Execute("INSERT INTO player_group_sources (player_id, category_id, source_type, source_id, created) VALUES ($player, $group, 0, 0, $now)", ("$player", this.PlayerIdOf(name)), ("$group", groupId), ("$now", this.Now));
        }
    }

    public void SetPlayerNotes(string player_name, string notes) => this.Execute("UPDATE players SET notes = $notes WHERE id = $id", ("$notes", notes), ("$id", this.PlayerIdOf(player_name)));

    public void SetEncounterNotes(int encounter_id, string notes) => this.Execute("UPDATE encounters SET notes = $notes WHERE id = $id", ("$notes", notes), ("$id", encounter_id));

    private int AddEncounter(int territory_id, long started, long ended, long? session)
    {
        return this.Insert(
            "INSERT INTO encounters (created, updated, territory_type_id, ended, your_content_id, session_started) VALUES ($started, $ended, $territory, $ended, $you, $session)",
            ("$started", started),
            ("$ended", ended),
            ("$territory", territory_id),
            ("$you", this.YourContentId),
            ("$session", session));
    }

    private void AddToEncounter(int encounter_id, string player_name, long started, long ended, string marker_ids, bool is_in_party)
    {
        var playerId = this.PlayerIdOf(player_name);
        this.Execute(
            "INSERT INTO player_encounters (created, updated, job_id, ended, job_lvl, player_id, encounter_id, marker_ids, in_party) VALUES ($started, $ended, $job, $ended, 100, $player, $encounter, $markers, $party)",
            ("$started", started),
            ("$ended", ended),
            ("$job", WhiteMage),
            ("$player", playerId),
            ("$encounter", encounter_id),
            ("$markers", marker_ids),
            ("$party", is_in_party ? 1 : 0));
        this.Execute("UPDATE players SET last_seen = $ended, updated = $ended, last_territory_type = (SELECT territory_type_id FROM encounters WHERE id = $encounter) WHERE id = $player", ("$ended", ended), ("$encounter", encounter_id), ("$player", playerId));
    }

    private int PlayerIdOf(string player_name)
    {
        if (!this.PlayerIds.TryGetValue(player_name, out var playerId))
        {
            playerId = this.Insert(
                @"INSERT INTO players (created, updated, last_seen, first_seen, seen_count, lodestone_status, lodestone_verified_on, free_company_state, free_company_tag, key, name, notes, lodestone_id, world_id, last_territory_type, content_id)
                  VALUES ($now, $now, $now, $now, 0, 0, 0, 0, '', '', $name, '', 0, $world, 0, $content)",
                ("$now", this.Now),
                ("$name", player_name),
                ("$world", HomeWorld),
                ("$content", FirstContentId + this.PlayerIds.Count + 1));
            this.PlayerIds[player_name] = playerId;
        }

        return playerId;
    }

    #endregion

    #region Helpers

    public SqliteTransaction Begin() => this.Connection.BeginTransaction();

    public long CountBrokenLinks() => this.ReadNumber("SELECT COUNT(*) FROM pragma_foreign_key_check");

    public void Dispose() => this.Connection.Dispose();

    private long ReadNumber(string sql)
    {
        using var command = this.Connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt64(command.ExecuteScalar());
    }

    private int Insert(string sql, params (string Name, object? Value)[] values)
    {
        this.Execute(sql, values);
        return (int)this.ReadNumber("SELECT last_insert_rowid()");
    }

    private void Execute(string sql, params (string Name, object? Value)[] values)
    {
        using var command = this.Connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in values)
        {
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }

        command.ExecuteNonQuery();
    }

    #endregion
}

public sealed record Run(int TerritoryId, bool IsCleared, string? Leader = null, int Minutes = 8, int Wipes = 0, long? Session = null)
{
    public string[] Players { get; init; } = [];
}
