using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HaveWeMet;

public class FateService
{
    #region Fields

    private const long InteractionFreshMilliseconds = 5000;
    private readonly Dictionary<uint, FateRun> Runs = [];
    private readonly object Lock = new();

    #endregion

    #region Methods

    public void Dispose()
    {
        lock (this.Lock)
        {
            this.End(this.Runs.Values.ToList(), wait_for_save: true);
        }
    }

    public void Update(FateFrame? frame, List<PlayerData> object_players, HashSet<ulong> party_ids, ulong your_content_id)
    {
        lock (this.Lock)
        {
            this.End(this.Runs.Values.Where(r => r.IsOver(frame))
                                     .ToList(), wait_for_save: false);
            if (frame?.Current is not { } current)
            {
                return;
            }

            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (!this.Runs.TryGetValue(current.FateId, out var run))
            {
                if (!HaveYouJoined(current, now))
                {
                    return;
                }

                this.Runs[current.FateId] = run = new FateRun(current, frame, now);
                Plugin.PluginLog.Information($"[Fate] Joined FATE {current.FateId} by {(current.AreYouFighting ? "fighting" : "interacting")}.");
            }

            run.Note(current, frame.YourJobId, object_players, party_ids, your_content_id, now);
        }
    }

    private static bool HaveYouJoined(NearbyFate fate, long now)
    {
        return fate.AreYouFighting ||
               (FateInteractions.Last is { } interaction &&
                now - interaction.At <= InteractionFreshMilliseconds &&
                IsPartOf(interaction, fate));
    }

    private static bool IsPartOf(FateInteraction interaction, NearbyFate fate)
    {
        return interaction.FateId == 0 ? fate.Contains(interaction.Position) : interaction.FateId == fate.FateId;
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
