using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HaveWeMet;

public class FateService
{
    #region Fields

    private const long InteractionFreshMilliseconds = 5000;

    #endregion

    #region Properties

    private Dictionary<uint, FateRun> Runs { get; } = [];
    private object Lock { get; } = new();

    #endregion

    #region Start and Stop

    public void Dispose()
    {
        lock (this.Lock)
        {
            this.End(this.Runs.Values.ToList(), wait_for_save: true);
        }
    }

    #endregion

    #region Update

    public void Update(FateFrame? frame, List<PlayerData> object_players, HashSet<ulong> party_ids, ulong your_content_id)
    {
        lock (this.Lock)
        {
            var endedRuns = this.Runs.Values.Where(r => r.IsOver(frame))
                                            .ToList();
            this.End(endedRuns, wait_for_save: false);
            if (frame?.Current == null)
            {
                return;
            }

            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var nearbyFate = frame.Current.Value;
            if (!this.Runs.TryGetValue(nearbyFate.FateId, out var run) && HaveYouJoined(nearbyFate, now))
            {
                this.Runs[nearbyFate.FateId] = run = new FateRun(nearbyFate, frame, now);
                Plugin.PluginLog.Information($"[Fate] Joined FATE {nearbyFate.FateId} by {(nearbyFate.AreYouFighting ? "fighting" : "interacting")}.");
            }

            run?.Note(nearbyFate, frame.YourJobId, object_players, party_ids, your_content_id, now);
        }
    }

    private static bool HaveYouJoined(NearbyFate nearby_fate, long now)
    {
        var interaction = FateInteractionWatcher.Last;
        if (nearby_fate.AreYouFighting || interaction == null || now - interaction.Value.At > InteractionFreshMilliseconds)
        {
            return nearby_fate.AreYouFighting;
        }

        return interaction.Value.FateId == 0 ? nearby_fate.Contains(interaction.Value.Position) : interaction.Value.FateId == nearby_fate.FateId;
    }

    private void End(List<FateRun> ended, bool wait_for_save)
    {
        foreach (var run in ended)
        {
            this.Runs.Remove(run.FateId);
            var save = Task.Run(() => SafeAction.Run(() => FateSaver.Save(run), "Failed to save a FATE."));
            if (wait_for_save)
            {
                save.Wait();
            }
        }
    }

    #endregion
}
