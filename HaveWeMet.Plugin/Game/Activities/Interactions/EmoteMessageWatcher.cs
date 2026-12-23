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

    #endregion

    #region Properties

    private static Dictionary<(string Name, uint WorldId), long> LastMessages { get; } = [];
    private static HashSet<uint> MessageIds { get; set; } = [];

    #endregion

    #region Start and Stop

    public static void Start()
    {
        MessageIds = Plugin.DataManager.GetExcelSheet<Emote>().SelectMany(e => new[] { e.LogMessageTargeted.RowId, e.LogMessageUntargeted.RowId })
                                                              .Where(m => m != 0)
                                                              .ToHashSet();
        Plugin.ChatGuiHandler.LogMessage += OnLogMessage;
    }

    public static void Dispose() => Plugin.ChatGuiHandler.LogMessage -= OnLogMessage;

    #endregion

    #region Game Events

    private static void OnLogMessage(ILogMessage message)
    {
        var source = message.SourceEntity;
        if (source?.IsPlayer != true || !MessageIds.Contains(message.LogMessageId))
        {
            return;
        }

        var now = Environment.TickCount64;
        var oldMessages = LastMessages.Where(m => now - m.Value > MatchWindowMs)
                                      .Select(m => m.Key)
                                      .ToList();
        foreach (var oldMessage in oldMessages)
        {
            LastMessages.Remove(oldMessage);
        }

        LastMessages[(source.Name.ExtractText(), source.HomeWorldId)] = now;
    }

    #endregion

    #region Responses

    public static bool WasShown(string player_name, uint world_id)
    {
        return LastMessages.TryGetValue((player_name, world_id), out var shownAt) && Environment.TickCount64 - shownAt <= MatchWindowMs;
    }

    public static bool HasUntargetedMessage(uint emote_id)
    {
        return Plugin.DataManager.GetExcelSheet<Emote>().GetRowOrDefault(emote_id)?.LogMessageUntargeted.RowId > 0;
    }

    #endregion
}
