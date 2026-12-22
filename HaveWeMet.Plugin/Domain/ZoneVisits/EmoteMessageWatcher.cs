using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.Chat;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public static class EmoteMessageWatcher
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
            .SelectMany(e => new[] { e.LogMessageTargeted.RowId, e.LogMessageUntargeted.RowId })
            .Where(m => m != 0)
            .ToHashSet();
        Plugin.ChatGuiHandler.LogMessage += OnLogMessage;
    }

    public static void Dispose()
    {
        Plugin.ChatGuiHandler.LogMessage -= OnLogMessage;
    }

    public static bool WasShown(string player_name, uint world_id)
    {
        return LastMessages.TryGetValue((player_name, world_id), out var shownAt) &&
               Environment.TickCount64 - shownAt <= MatchWindowMs;
    }

    public static bool HasUntargetedMessage(uint emote_id)
    {
        return Plugin.DataManager.GetExcelSheet<Emote>().GetRowOrDefault(emote_id) is { LogMessageUntargeted.RowId: not 0 };
    }

    private static void OnLogMessage(ILogMessage message)
    {
        if (MessageIds.Contains(message.LogMessageId) &&
            message.SourceEntity is { IsPlayer: true } source)
        {
            var sourceName = source.Name.ExtractText();
            var now = Environment.TickCount64;
            foreach (var oldMessage in LastMessages.Where(e => now - e.Value > MatchWindowMs)
                                                   .Select(e => e.Key)
                                                   .ToList())
            {
                LastMessages.Remove(oldMessage);
            }

            LastMessages[(sourceName, source.HomeWorldId)] = now;
        }
    }

    #endregion
}
