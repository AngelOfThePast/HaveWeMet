using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Plugin.Services;

namespace HaveWeMet;

public class TrackingFrameWatcher
{
    #region Fields

    private const int UnloadWaitMs = 3000;
    private volatile bool IsProcessing;
    private volatile bool IsStopping;

    #endregion

    #region Events

    public event Action<TrackingFrame>? FrameRead;

    #endregion

    #region Start and Stop

    public void Start() => Plugin.GameFramework.Update += this.OnGameUpdate;

    public void Dispose()
    {
        Plugin.GameFramework.Update -= this.OnGameUpdate;
        this.IsStopping = true;
        SpinWait.SpinUntil(() => !this.IsProcessing, UnloadWaitMs);
        this.FrameRead = null;
    }

    #endregion

    #region Game Events

    private void OnGameUpdate(IFramework framework)
    {
        if (!this.IsStopping && !Interlocked.Exchange(ref this.IsProcessing, true))
        {
            Plugin.GameFramework.RunOnFrameworkThread(this.ReadFrameThenShare);
        }
    }

    #endregion

    #region Responses

    private void ReadFrameThenShare()
    {
        try
        {
            if (this.IsStopping || Plugin.ConditionHandler.Any(ConditionFlag.DutyRecorderPlayback))
            {
                this.IsProcessing = false;
                return;
            }

            var frame = ReadFrame();
            ServiceContext.FieldOpService.WatchBosses();
            PullTracker.Watch();
            TreasureDungeonTracker.WatchRareGuests();
            RouletteQueue.Watch();
            Task.Run(() => this.ShareFrame(frame));
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to read players from the object table.");
            this.IsProcessing = false;
        }
    }

    private static TrackingFrame ReadFrame()
    {
        var you = Plugin.ObjectTable.LocalPlayer;
        var yourStatusIds = you?.GetStatusIds() ?? [];
        var yourContentId = you == null ? 0 : LocalPlayerReader.ContentId;
        var yourJobId = you?.ClassJob.RowId ?? 0;
        var yourPosition = you?.Position ?? default;
        var players = Plugin.ObjectTable.GetPlayers().ToList();
        players.AddRange(PartyRoster.ReadOutOfSight(players, LocalPlayerReader.ContentId));
        var visit = ZoneVisitPlaces.Read(yourPosition, ServiceContext.EncounterService.LastPlace);
        return new TrackingFrame
        {
            You = new YouThisFrame(yourContentId, yourJobId, you?.IsDead == true, PhantomJobs.Of(yourStatusIds), yourStatusIds),
            Players = players,
            PartyIds = PartyRoster.ReadMembers(players),
            FieldOp = FieldOpReader.Read(yourPosition, yourStatusIds),
            DeepDungeon = DeepDungeonReader.Read(yourContentId, yourJobId),
            PartyFinder = PartyFinderParty.ReadCurrent(yourContentId, CurrentPlace.TerritoryId),
            Hunt = HuntTrainReader.Read(yourJobId),
            Fate = FateReader.Read(yourJobId),
            Visit = visit,
            Circle = visit == null ? null : SocialCircle.Read(you),
            Emotes = EmoteWatcher.Read(you, players, visit),
        };
    }

    private void ShareFrame(TrackingFrame frame)
    {
        try
        {
            this.FrameRead?.Invoke(frame);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed while processing current players.");
        }
        finally
        {
            this.IsProcessing = false;
        }
    }

    #endregion
}
