using System.Data.SQLite;
using System.Numerics;
using System.Reflection;
using FluentDapperLite.Runner;
using HaveWeMet;

namespace ProcessingTests;

// One made-up play session, on a new database. Every step goes through the same calls the game's events make.
public sealed class PretendPlay : IDisposable
{
    #region Fields

    public const ulong YourContentId = 18014498900000001;
    public const uint LimsaLowerDecks = 129;
    public const uint WhiteMage = 24;
    public const uint BlackMage = 25;
    public const uint HomeWorld = 79;
    private const long Second = 1000;
    private const int LongestSaveMilliseconds = 5000;
    private const string EmptyDatabase = "empty.db";

    #endregion

    #region Properties

    private static MethodInfo ProcessPlayers { get; } = typeof(PlayerTrackingService).GetMethod("ProcessPlayers", BindingFlags.NonPublic | BindingFlags.Instance)!;

    private SQLiteConnection Reader { get; }
    private Dictionary<string, ulong> ContentIds { get; } = [];
    private uint TerritoryId { get; set; }

    public long Now { get; private set; } = new DateTimeOffset(2026, 12, 20, 20, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();
    public PluginConfig Settings => ServiceContext.ConfigService.GetConfig();
    public HashSet<string> Party { get; } = [];
    public HashSet<string> Friends { get; } = [];
    public PartyFinderListing? Listing { get; set; }
    public int Floor { get; set; }
    public string Poms { get; set; } = "1:3,2:3";
    public uint World { get; set; } = HomeWorld;
    public int? Ward { get; set; }
    public uint[] YourStatuses { get; set; } = [];

    #endregion

    #region Constructors

    public PretendPlay()
    {
        Clock.Source = () => this.Now;
        FakeGame.Errors.Clear();
        FakeGame.Log.Clear();
        var folder = FakeGame.Folder.CreateSubdirectory(Guid.NewGuid().ToString("N")).FullName;
        var path = Path.Combine(folder, "data.db");
        File.Copy(EmptyDatabasePath(), path);
        RepositoryContext.Initialize(folder);
        ServiceContext.Initialize();
        ServiceContext.PlayerCacheService.LoadPlayers();
        SessionClock.End();
        Interactions.Close();
        this.Reader = new SQLiteConnection($"Data Source={path}");
        this.Reader.Open();
        this.ForgetEverything();
    }

    private static string EmptyDatabasePath()
    {
        var path = Path.Combine(FakeGame.Folder.FullName, EmptyDatabase);
        if (!File.Exists(path))
        {
            SQLiteFluentMigratorRunner.Run(path, typeof(Plugin).Assembly);
            SQLiteConnection.ClearAllPools();
        }

        return path;
    }

    #endregion

    #region Play

    public void Enter(uint territory_id)
    {
        if (this.TerritoryId != 0)
        {
            ServiceContext.DeepDungeonService.LeaveSet();
            ServiceContext.EncounterService.LeaveCurrentEncounter();
        }

        this.TerritoryId = territory_id;
        FakeGame.TerritoryId = territory_id;
        this.Floor = DeepDungeonSets.Of(territory_id)?.FirstFloor ?? 0;
        ServiceContext.EncounterService.StartCurrentEncounter(Sheets.TerritoryLookup[territory_id]);
    }

    public void See(params string[] names) => this.Update(names.Select(n => this.Person(n)).ToList());

    public void Update(List<PlayerData> people, FateFrame? fate = null, EmoteFrame? emotes = null, bool are_you_dead = false, FieldOpEvent? field_op_event = null, List<VisibleMark>? marks = null)
    {
        var isOverworld = Sheets.TerritoryLookup[this.TerritoryId].LocationType == LocationType.Overworld;
        var isFieldOp = DutyCategories.IsFieldOpVisit(this.TerritoryId);
        var frame = new TrackingFrame
        {
            You = new YouThisFrame(YourContentId, BlackMage, are_you_dead, PhantomJobs.Of(this.YourStatuses), this.YourStatuses),
            Players = people,
            PartyIds = this.Party.Select(this.ContentIdOf).ToHashSet(),
            Emotes = emotes ?? new EmoteFrame([], [], []),
            PartyFinder = this.Listing,
            Fate = fate,
            FieldOp = isFieldOp ? new FieldOpFrame(field_op_event, this.Party.Select(this.ContentIdOf).ToHashSet()) : null,
            DeepDungeon = this.DeepDungeonFrame(),
            Hunt = new HuntFrame(this.TerritoryId, this.World, isOverworld, !isOverworld, this.TerritoryId == LimsaLowerDecks, BlackMage, marks ?? [], null),
            Visit = isOverworld ? new VisitFrame(this.TerritoryId, new VisitPlace(this.TerritoryId, this.Ward, this.World), Vector3.Zero) : null,
            Circle = new SocialCircle(this.Friends.Select(this.ContentIdOf).ToHashSet(), string.Empty, HomeWorld),
        };
        ProcessPlayers.Invoke(ServiceContext.PlayerTrackingService, [frame]);
        this.Now += Second;
    }

    // HWM unloading and loading again where you stand, as an update or /xldev reload does.
    public void Reload()
    {
        ServiceContext.FieldOpService.Dispose();
        ServiceContext.HuntTrainService.Dispose();
        ServiceContext.FateService.Dispose();
        ServiceContext.EncounterService.Dispose();
        this.Load();
    }

    // The game closing without HWM getting to save anything, and you logging back in where you were.
    public void Crash() => this.Load();

    private void Load()
    {
        ServiceContext.Initialize();
        EncounterService.EnsureNoOpenEncounters();
        ServiceContext.PlayerCacheService.LoadPlayers();
        Interactions.Close();
        ServiceContext.EncounterService.StartCurrentEncounter(Sheets.TerritoryLookup[this.TerritoryId]);
    }

    public void Wait(double minutes) => this.Now += (long)(minutes * 60 * Second);

    public void Clear()
    {
        ServiceContext.EncounterService.CompleteCurrentEncounter();
        ServiceContext.DeepDungeonService.CompleteSet();
    }

    public void Wipe()
    {
        ServiceContext.EncounterService.RecordWipe();
        ServiceContext.DeepDungeonService.RecordWipe();
    }

    public void LogOut()
    {
        ServiceContext.EncounterService.EndCurrentEncounter();
        Interactions.Close();
        ServiceContext.EncounterService.ForgetVisit();
        SessionClock.End();
        this.TerritoryId = 0;
    }

    // One whole duty from the overworld and back: everyone is in your party for all of it.
    public void Run(uint territory_id, bool is_cleared, string[] party, string? leader = null, double minutes = 10, int wipes = 0)
    {
        this.Party.Clear();
        this.Party.UnionWith(party);
        this.Listing = leader == null ? null : this.ListingBy(leader, territory_id);
        this.Enter(territory_id);
        this.See(party);
        for (var wipe = 0; wipe < wipes; wipe++)
        {
            this.Wipe();
        }

        this.Wait(minutes);
        this.See(party);
        if (is_cleared)
        {
            this.Clear();
        }

        this.Enter(LimsaLowerDecks);
        this.See();
        this.Listing = null;
        this.Wait(1);
    }

    // Your queue for a roulette popping, with these people queued in your party.
    public void QueueRoulette(uint roulette_id, params string[] names)
    {
        var queue = typeof(RouletteQueue);
        queue.GetField("Queued", BindingFlags.NonPublic | BindingFlags.Static)!.SetValue(null, new QueuedRoulette(roulette_id, names.Select(this.ContentIdOf).ToHashSet()));
        queue.GetProperty("LastQueuedAt", BindingFlags.NonPublic | BindingFlags.Static)!.SetValue(null, Environment.TickCount64);
    }

    // The game counts you in the party of a deep dungeon, with everyone's class.
    private DeepDungeonFrame? DeepDungeonFrame()
    {
        var floorSet = DeepDungeonSets.Of(this.TerritoryId);
        if (floorSet == null)
        {
            return null;
        }

        var partyIds = this.Party.Select(this.ContentIdOf).ToHashSet();
        partyIds.Add(YourContentId);
        var party = string.Join(',', partyIds.Order().Select(i => $"{i}:{(i == YourContentId ? BlackMage : WhiteMage)}"));
        return new DeepDungeonFrame(floorSet.Value, YourContentId, party, this.Poms, true, new FieldOpFrame(new FieldOpEvent(EncounterEventType.DeepDungeonSet, this.TerritoryId, Vector3.Zero, float.MaxValue), partyIds), this.Floor);
    }

    public PlayerData Person(string name, uint job_id = WhiteMage, bool is_dead = false, Vector3 position = default)
    {
        var contentId = this.ContentIdOf(name);
        return new PlayerData { Name = name, ContentId = contentId, HomeWorld = HomeWorld, ClassJob = job_id, Level = 100, EntityId = (uint)(contentId % 100000), IsDead = is_dead, Position = position, Customize = new byte[26] };
    }

    // FATEs and hunts are saved in the background, and HWM logs a line once each one is in.
    public void WaitForSaves(string logged, int count)
    {
        if (!SpinWait.SpinUntil(() => FakeGame.TimesLogged(logged) >= count, LongestSaveMilliseconds))
        {
            throw new WrongResultException($"HWM logged \"{logged}\" {FakeGame.TimesLogged(logged)} times instead of {count}");
        }
    }

    // Groups and tags are handed out in the background, so this waits until the check holds.
    public void WaitUntil(string what, Func<bool> has_happened)
    {
        if (!SpinWait.SpinUntil(has_happened, LongestSaveMilliseconds))
        {
            throw new WrongResultException($"{what}: it never happened");
        }
    }

    public void Finish()
    {
        ServiceContext.FateService.Dispose();
        ServiceContext.HuntTrainService.Update(null, [], [], YourContentId);
        ServiceContext.FieldOpService.Dispose();
        this.ExpectSameAfterReload();
    }

    public ulong ContentIdOf(string name)
    {
        if (!this.ContentIds.TryGetValue(name, out var contentId))
        {
            contentId = YourContentId + (ulong)this.ContentIds.Count + 1;
            this.ContentIds[name] = contentId;
        }

        return contentId;
    }

    #endregion

    #region Checks

    public void Expect<T>(string what, T expected, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new WrongResultException($"{what}: expected {expected}, got {actual}");
        }
    }

    public Player Known(string name) => ServiceContext.PlayerDataService.GetPlayer(this.ContentIdOf(name)) ?? throw new WrongResultException($"{name} isn't on the player list");

    public bool HasMedal(string name, EncounterMarker medal)
    {
        return this.Count($"player_encounters pe JOIN players p ON p.id = pe.player_id WHERE p.name = '{name}' AND ',' || pe.marker_ids || ',' LIKE '%,{(int)medal},%'") > 0;
    }

    public void ExpectMedal(string name, EncounterMarker medal, bool expected = true) => this.Expect($"{name} has {medal}", expected, this.HasMedal(name, medal));

    public long Count(string from) => this.Number($"SELECT COUNT(*) FROM {from}");

    public long Number(string sql)
    {
        using var command = new SQLiteCommand(sql, this.Reader);
        return Convert.ToInt64(command.ExecuteScalar() is { } value and not DBNull ? value : -1);
    }

    public void Change(string sql)
    {
        using var command = new SQLiteCommand(sql, this.Reader);
        command.ExecuteNonQuery();
    }

    public void ExpectTimesSeen(string name, int expected)
    {
        this.ForgetGroups();
        var player = ServiceContext.PlayerDataService.GetPlayer(this.ContentIdOf(name));
        this.Expect($"{name} times seen", expected, player == null ? -1 : TimesSeen.Meetings(player));
    }

    public void ExpectOnPlayerList(string name, bool expected) => this.Expect($"{name} on the player list", expected, this.Count($"players WHERE name = '{name}'") == 1);

    // How many rows the runs of a duty make in the encounter list.
    public void ExpectListRows(int expected, params uint[] territory_ids)
    {
        this.ForgetGroups();
        var runs = RepositoryContext.EncounterRepository.GetDutyRuns().Where(r => territory_ids.Contains((uint)r.territory_type_id))
                                                                      .ToList();
        this.Expect("rows in the encounter list", expected, runs.Select(r => RunGroups.MeetingId(r.id)).Distinct().Count());
    }

    // What HWM counted while playing has to match what it counts from the database the next time it loads.
    private void ExpectSameAfterReload()
    {
        var whilePlaying = this.CountsPerPlayer();
        ServiceContext.PlayerCacheService.LoadPlayers();
        foreach (var (name, counts) in this.CountsPerPlayer())
        {
            this.Expect($"{name} after a reload", whilePlaying.GetValueOrDefault(name), counts);
        }
    }

    private Dictionary<string, string> CountsPerPlayer()
    {
        return this.ContentIds.Select(c => ServiceContext.PlayerDataService.GetPlayer(c.Value))
                              .OfType<Player>()
                              .ToDictionary(p => $"{p.Name} ({p.Id})", p => $"seen {p.SeenCount}, passed {p.OverworldSeenCount}, classes {Describe(p.EncounterTallies.Jobs)}, field op classes {Describe(p.EncounterTallies.FieldOpJobs)}, classes passed {Describe(p.EncounterTallies.PasserbyJobs)}, duty types {Describe(p.EncounterTallies.DutyTypes)}, tags {string.Join(" ", p.AssignedTags.Select(t => t.Id).Order())}, groups {string.Join(" ", p.AssignedGroups.Select(g => g.Id).Order())}, first group {p.PrimaryGroupId}, name color {p.PlayerListNameColor}, icons {string.Join(" ", p.ListIcons)}");
    }

    private static string Describe(Dictionary<uint, SeenTally> tallies) => string.Join(" ", tallies.OrderBy(t => t.Key).Select(t => $"{t.Key}x{t.Value.Count}")) is { Length: > 0 } text ? text : "none";

    public int ClassesSeen(string name) => ServiceContext.PlayerDataService.GetPlayer(this.ContentIdOf(name))!.EncounterTallies.Jobs.Count;

    public bool IsFocusedGroup(uint territory_id) => RunGroups.Find((int)this.Number($"SELECT MIN(id) FROM encounters WHERE territory_type_id = {territory_id}"))?.IsFocused == true;

    // HWM keeps a few answers for a while, or until something changes them. Each test starts with a new database, so none may be left.
    private void ForgetEverything()
    {
        this.ForgetGroups();
        ServiceContext.PlayerCacheService.InvalidatePlayerGroups();
        FateFarms.Changed();
        EncounterRatings.Forget();
        typeof(PinnedRuns).GetProperty("ByPlayerId", BindingFlags.NonPublic | BindingFlags.Static)!.SetValue(null, null);
        ((List<HuntShout>)typeof(HuntShoutWatcher).GetProperty("Shouts", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!).Clear();
        typeof(HuntShoutWatcher).GetField("LastSsSpawnAt", BindingFlags.NonPublic | BindingFlags.Static)!.SetValue(null, 0L);
        PvpTiers.Remember(0, []);
    }

    public void ForgetGroups()
    {
        var index = (dynamic)typeof(RunGroups).GetProperty("Index", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
        ((object)index).GetType().GetMethod("Invalidate")!.Invoke((object)index, null);
    }

    #endregion

    #region Helpers

    public PartyFinderListing ListingBy(string leader, uint territory_id) => PretendListing.For(this.ContentIdOf(leader), territory_id);

    public void Dispose()
    {
        this.Reader.Dispose();
        RepositoryContext.Dispose();
    }

    #endregion
}
