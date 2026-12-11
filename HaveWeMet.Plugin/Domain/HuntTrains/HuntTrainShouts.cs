using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.Chat;
using Dalamud.Game.Text;
using Dalamud.Game.Text.SeStringHandling.Payloads;

namespace HaveWeMet.Domain;

public readonly record struct Shouter(string Name, uint WorldId, int Count);

public static class HuntTrainShouts
{
    private const string TyftWord = "tyft";
    private const long KeptMilliseconds = 10800000;

    private readonly record struct Shout(long At, string Name, uint WorldId, bool HasMapLink, bool SaysTyft);

    private static readonly List<Shout> Shouts = [];
    private static readonly object Lock = new();

    public static void Start() => Plugin.ChatGuiHandler.ChatMessage += OnChat;

    public static void Dispose() => Plugin.ChatGuiHandler.ChatMessage -= OnChat;

    public static int TyftsSince(long since)
    {
        lock (Lock)
            return Shouts.Count(shout => shout.SaysTyft && shout.At >= since);
    }

    public static List<Shouter> MapLinkShoutersSince(long since)
    {
        lock (Lock)
        {
            return Shouts.Where(shout => shout.HasMapLink && shout.At >= since)
                .GroupBy(shout => (shout.Name, shout.WorldId))
                .Select(group => new Shouter(group.Key.Name, group.Key.WorldId, group.Count()))
                .OrderByDescending(shouter => shouter.Count)
                .ToList();
        }
    }

    private static void OnChat(IChatMessage message) =>
        SafeAction.Run(() => Record(message), "record a hunt shout");

    private static void Record(IChatMessage message)
    {
        if (message.LogKind != XivChatType.Shout || message.Sender.Payloads.OfType<PlayerPayload>().FirstOrDefault() is not { } sender)
            return;

        var hasMapLink = message.Message.Payloads.OfType<MapLinkPayload>().Any();
        var saysTyft = message.Message.TextValue.Contains(TyftWord, StringComparison.OrdinalIgnoreCase);
        if (!hasMapLink && !saysTyft)
            return;

        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        lock (Lock)
        {
            Shouts.Add(new Shout(now, sender.PlayerName, sender.World.RowId, hasMapLink, saysTyft));
            Shouts.RemoveAll(shout => shout.At < now - KeptMilliseconds);
        }
    }
}
