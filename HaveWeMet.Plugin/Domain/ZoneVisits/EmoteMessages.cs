using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.Chat;
using Lumina.Excel.Sheets;

namespace HaveWeMet.Domain;

public static class EmoteMessages
{
    #region Fields

    private const long MatchWindowMs = 1000;
    private static readonly Dictionary<(string Name, uint WorldId), long> LastMessages = [];
    private static HashSet<uint> MessageIds = [];

    #endregion

    #region Methods

    public static void Start()
    {
        MessageIds = Plugin.DataManager.GetExcelSheet<Emote>()
            .SelectMany(emote => new[] { emote.LogMessageTargeted.RowId, emote.LogMessageUntargeted.RowId })
            .Where(messageId => messageId != 0)
            .ToHashSet();
        Plugin.ChatGuiHandler.LogMessage += OnLogMessage;
    }

    public static void Dispose() => Plugin.ChatGuiHandler.LogMessage -= OnLogMessage;

    public static bool WasShown(string name, uint worldId) =>
        LastMessages.TryGetValue((name, worldId), out var shownAt) && Environment.TickCount64 - shownAt <= MatchWindowMs;

    public static bool HasUntargetedMessage(uint emoteId) =>
        Plugin.DataManager.GetExcelSheet<Emote>().GetRowOrDefault(emoteId) is { LogMessageUntargeted.RowId: not 0 };

    private static void OnLogMessage(ILogMessage message)
    {
        if (MessageIds.Contains(message.LogMessageId) && message.SourceEntity is { IsPlayer: true } source)
        {
            Remember(source.Name.ExtractText(), source.HomeWorldId);
        }
    }

    private static void Remember(string name, uint worldId)
    {
        var now = Environment.TickCount64;
        foreach (var old in LastMessages.Where(entry => now - entry.Value > MatchWindowMs).Select(entry => entry.Key).ToList())
        {
            LastMessages.Remove(old);
        }

        LastMessages[(name, worldId)] = now;
    }

    #endregion
}
