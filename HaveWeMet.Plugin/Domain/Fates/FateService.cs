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
            this.End(this.Runs.Values.ToList(), waitForSave: true);
        }
    }

    public void Update(FateFrame? frame, List<PlayerData> objectPlayers, HashSet<ulong> partyIds, ulong yourContentId)
    {
        lock (this.Lock)
        {
            this.End(this.Runs.Values.Where(run => run.IsOver(frame)).ToList(), waitForSave: false);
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

            run.Note(current, frame.YourJobId, objectPlayers, partyIds, yourContentId, now);
        }
    }

    private static bool HaveYouJoined(NearbyFate fate, long now) =>
        fate.AreYouFighting || (FateInteractions.Last is { } interaction && now - interaction.At <= InteractionFreshMilliseconds && IsPartOf(interaction, fate));

    private static bool IsPartOf(FateInteraction interaction, NearbyFate fate) =>
        interaction.FateId == 0 ? fate.Contains(interaction.Position) : interaction.FateId == fate.FateId;

    private void End(List<FateRun> ended, bool waitForSave)
    {
        foreach (var run in ended)
        {
            this.Runs.Remove(run.FateId);
            var save = Task.Run(() => SafeAction.Run(() => FateSaver.Save(run), "Failed to save a FATE."));
            if (waitForSave)
            {
                save.Wait();
            }
        }
    }

    #endregion
}
