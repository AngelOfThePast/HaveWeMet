using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Text.Evaluator;
using HaveWeMet.Models;
using Lumina.Excel.Sheets;

namespace HaveWeMet.Windows.Components;

public static partial class EmoteSentence
{
    private const string YouMarker = "You";
    private const int NamesCount = 3;
    private const int ParameterCount = 20;
    private const string FromYouFormat = "You use {0} on {1}.";
    private const string ToYouFormat = "{1} uses {0} on you.";
    private static readonly Dictionary<(uint EmoteId, bool IsFromYou, string Name), string> Sentences = [];

    private static string Of(uint emoteId, bool isFromYou, string playerName)
    {
        var key = (emoteId, isFromYou, playerName);
        if (!Sentences.TryGetValue(key, out var sentence))
            Sentences[key] = sentence = GameSentence(emoteId, isFromYou, playerName) ?? string.Format(isFromYou ? FromYouFormat : ToYouFormat, EmoteLabel.Name(emoteId), playerName);

        return sentence;
    }

    public static float Width(uint emoteId, bool isFromYou, Player player)
    {
        var (before, after) = AroundName(emoteId, isFromYou, player.Name);
        return DefaultTagLabel.TextWidth(before) + DefaultTagLabel.TextWidth(player.Name) + DefaultTagLabel.TextWidth(after);
    }

    public static void Draw(uint emoteId, bool isFromYou, Player player)
    {
        var (before, after) = AroundName(emoteId, isFromYou, player.Name);
        if (before.Length > 0)
        {
            DefaultTagLabel.Text(before);
            ImGui.SameLine(0f, 0f);
        }

        DefaultTagLabel.Text(player.Name, player.PlayerListNameColor);
        ImGui.SameLine(0f, 0f);
        DefaultTagLabel.Text(after);
    }

    private static (string Before, string After) AroundName(uint emoteId, bool isFromYou, string playerName)
    {
        var sentence = Of(emoteId, isFromYou, playerName);
        var nameStart = sentence.IndexOf(playerName, StringComparison.Ordinal);
        return nameStart < 0 ? (sentence, string.Empty) : (sentence[..nameStart], sentence[(nameStart + playerName.Length)..]);
    }

    private static string? GameSentence(uint emoteId, bool isFromYou, string playerName)
    {
        var message = Plugin.DataManager.GetExcelSheet<Emote>().GetRowOrDefault(emoteId)?.LogMessageTargeted.ValueNullable;
        if (message == null)
            return null;

        try
        {
            var (source, target) = isFromYou ? (YouMarker, playerName) : (playerName, YouMarker);
            SeStringParameter[] parameters = [YouMarker, source, target, .. Enumerable.Repeat<SeStringParameter>(0u, ParameterCount - NamesCount)];
            var text = Plugin.SeStringEvaluator.EvaluateMacroString(WithLocalParameters(message.Value.Text.ToMacroString()), parameters).ExtractText();
            return text.Contains(playerName) ? text : null;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Warning(ex, $"Failed to read the message of emote {emoteId}.");
            return null;
        }
    }

    private static string WithLocalParameters(string macro) =>
        GlobalNumber().Replace(GlobalText().Replace(macro, "lstr$1"), match => $"lnum{int.Parse(match.Groups[1].Value) + NamesCount}");

    [GeneratedRegex(@"\bgstr(\d+)")]
    private static partial Regex GlobalText();

    [GeneratedRegex(@"\bgnum(\d+)")]
    private static partial Regex GlobalNumber();
}
