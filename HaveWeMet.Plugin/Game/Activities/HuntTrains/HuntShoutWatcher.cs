using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Dalamud.Game.Chat;
using Dalamud.Game.Text;
using Dalamud.Game.Text.SeStringHandling.Payloads;

namespace HaveWeMet;

public static class HuntShoutWatcher
{
    #region Fields

    private const string TyftWord = "tyft";
    private const long KeptMilliseconds = 10800000;
    private const uint SsMinionsMessage = 9332;
    private static long LastSsSpawnAt;

    #endregion

    #region Properties

    private static HashSet<XivChatType> TyftChats { get; } = [XivChatType.Shout, XivChatType.Yell, XivChatType.Say, XivChatType.Party, XivChatType.CrossParty, XivChatType.Alliance];
    private static List<HuntShout> Shouts { get; } = [];
    private static object Lock { get; } = new();

    #endregion

    #region Start and Stop

    public static void Start()
    {
        Plugin.ChatGuiHandler.ChatMessage += OnChat;
        Plugin.ChatGuiHandler.LogMessage += OnLogMessage;
    }

    public static void Restore(HuntShoutsState state)
    {
        lock (Lock)
        {
            Shouts.InsertRange(0, state.Shouts);
        }

        if (state.LastSsSpawnAt > Interlocked.Read(ref LastSsSpawnAt))
        {
            Interlocked.Exchange(ref LastSsSpawnAt, state.LastSsSpawnAt);
        }
    }

    public static void Dispose()
    {
        Plugin.ChatGuiHandler.ChatMessage -= OnChat;
        Plugin.ChatGuiHandler.LogMessage -= OnLogMessage;
    }

    #endregion

    #region Game Events

    private static void OnLogMessage(ILogMessage message)
    {
        if (message.LogMessageId == SsMinionsMessage)
        {
            Interlocked.Exchange(ref LastSsSpawnAt, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            Plugin.PluginLog.Information("[HuntTrain] SS rank minions appeared.");
        }
    }

    private static void OnChat(IChatMessage message)
    {
        SafeAction.Run(() => NoteShout(message), "record a hunt shout");
    }

    private static void NoteShout(IChatMessage message)
    {
        var sender = message.Sender.Payloads.OfType<PlayerPayload>()
                                            .FirstOrDefault();
        var isPlayerShout = sender != null && message.LogKind == XivChatType.Shout;
        var hasMapLink = isPlayerShout &&
                         message.Message.Payloads.OfType<MapLinkPayload>()
                                                 .Any();
        var saysTyft = TyftChats.Contains(message.LogKind) && message.Message.TextValue.Contains(TyftWord, StringComparison.OrdinalIgnoreCase);
        if (!hasMapLink && !saysTyft)
        {
            return;
        }

        if (saysTyft)
        {
            Plugin.PluginLog.Information($"[HuntTrain] Heard a tyft in {message.LogKind}.");
        }

        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        lock (Lock)
        {
            Shouts.Add(new HuntShout(now, sender?.PlayerName ?? string.Empty, sender?.World.RowId ?? 0, hasMapLink, saysTyft));
            Shouts.RemoveAll(s => s.At < now - KeptMilliseconds);
        }
    }

    #endregion

    #region Responses

    public static HuntShoutsState ToState()
    {
        lock (Lock)
        {
            return new HuntShoutsState(Shouts.ToList(), Interlocked.Read(ref LastSsSpawnAt));
        }
    }

    public static bool SsSpawnedSince(long since) => Interlocked.Read(ref LastSsSpawnAt) >= since;

    public static int TyftsSince(long since)
    {
        lock (Lock)
        {
            return Shouts.Count(s => s.SaysTyft && s.At >= since);
        }
    }

    public static List<Shouter> MapLinkShoutersSince(long since)
    {
        lock (Lock)
        {
            return Shouts.Where(s => s.HasMapLink && s.At >= since)
                         .GroupBy(s => (s.Name, s.WorldId))
                         .Select(g => new Shouter(g.Key.Name, g.Key.WorldId, g.Count()))
                         .OrderByDescending(s => s.Count)
                         .ToList();
        }
    }

    #endregion
}

public readonly record struct Shouter(string Name, uint WorldId, int Count);

public readonly record struct HuntShout(long At, string Name, uint WorldId, bool HasMapLink, bool SaysTyft);

public sealed record HuntShoutsState(List<HuntShout> Shouts, long LastSsSpawnAt);
