using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Text.Json;
using HaveWeMet.Data;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public sealed record HuntRunState(
    long Started,
    long SessionStarted,
    long LastMarkAt,
    uint WorldId,
    long? CityEnteredAt,
    bool PartyDisbanded,
    ulong YourContentId,
    List<HuntMarkFought> Marks,
    Dictionary<ulong, PlayerData> Riders,
    HashSet<ulong> PartyContentIds,
    List<uint> YourJobs,
    List<HuntTeleport>? Teleports = null);

public sealed record MarkInProgressState(ulong ObjectId, HuntMarkInfo Info, uint TerritoryId, Vector3 Position, long Started, HashSet<ulong> RiderIds);

public sealed record HuntInProgressState(long StoredAt, HuntRunState? Train, HuntRunState? SRank, long? SRankDiedAt, List<MarkInProgressState> ActiveMarks, HuntShoutsState Shouts);

public static class HuntInProgress
{
    #region Fields

    private const string FileName = "hunt-in-progress.json";
    private static readonly JsonSerializerOptions Options = new() { IncludeFields = true };

    #endregion

    #region Properties

    private static string FilePath => Path.Combine(Plugin.PluginInterface.GetPluginConfigDirectory(), FileName);

    #endregion

    #region Methods

    public static bool Store(HuntInProgressState state)
    {
        try
        {
            File.WriteAllText(FilePath, JsonSerializer.Serialize(state, Options));
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to store the hunt in progress.");
            return false;
        }
    }

    public static HuntInProgressState? Take()
    {
        try
        {
            if (!File.Exists(FilePath))
            {
                return null;
            }

            var state = JsonSerializer.Deserialize<HuntInProgressState>(File.ReadAllText(FilePath), Options);
            File.Delete(FilePath);
            return state;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to pick up the hunt in progress.");
            return null;
        }
    }

    #endregion
}
