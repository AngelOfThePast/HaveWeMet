using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Text.Evaluator;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public static partial class EmoteSentence
{
    #region Fields

    private const string YouMarker = "You";
    private const int NamesCount = 3;
    private const int ParameterCount = 20;
    private const string FromYouFormat = "You use {0} on {1}.";
    private const string ToYouFormat = "{1} uses {0} on you.";
    private const string BetweenOthersFormat = "{1} uses {0} on {2}.";
    private const string YouUntargetedFormat = "You use {0}.";
    private const string OtherUntargetedFormat = "{1} uses {0}.";
    private static readonly Dictionary<EmoteUse, string> Sentences = [];

    #endregion

    #region Methods

    public static float Width(Interaction row, Player player, Player? target)
    {
        return PartsOf(row, player, target).Sum(p => DefaultTagLabel.TextWidth(p.Text));
    }

    public static void Draw(Interaction row, Player player, Player? target)
    {
        var isFirst = true;
        foreach (var part in PartsOf(row, player, target))
        {
            if (!isFirst)
            {
                ImGui.SameLine(0f, 0f);
            }

            isFirst = false;
            if (part.Player is { } named)
            {
                DefaultTagLabel.Text(part.Text, named.PlayerListNameColor);
            }
            else
            {
                DefaultTagLabel.Text(part.Text);
            }
        }
    }

    private static List<SentencePart> PartsOf(Interaction row, Player player, Player? target)
    {
        var use = new EmoteUse(row.EmoteId, row.IsFromYou, row.IsUntargeted, player.Name, target?.Name);
        var named = NamedPlayers(row, player, target);
        if (!Sentences.TryGetValue(use, out var sentence))
        {
            Sentences[use] = sentence = GameSentence(use, named) ?? string.Format(FallbackFormat(use), EmoteLabel.Name(use.EmoteId), use.PlayerName, use.TargetName);
        }

        return SplitAtNames(sentence, named);
    }

    private static List<Player> NamedPlayers(Interaction row, Player player, Player? target)
    {
        if (target != null)
        {
            return [player, target];
        }

        return row is { IsFromYou: true, IsUntargeted: true } ? [] : [player];
    }

    private static List<SentencePart> SplitAtNames(string sentence, List<Player> named)
    {
        var parts = new List<SentencePart>();
        var remaining = named.ToList();
        var position = 0;
        while (remaining.Where(p => sentence.IndexOf(p.Name, position, StringComparison.Ordinal) >= 0)
                        .MinBy(p => sentence.IndexOf(p.Name, position, StringComparison.Ordinal)) is { } next)
        {
            var nameStart = sentence.IndexOf(next.Name, position, StringComparison.Ordinal);
            if (nameStart > position)
            {
                parts.Add(new SentencePart(sentence[position..nameStart], null));
            }

            parts.Add(new SentencePart(next.Name, next));
            position = nameStart + next.Name.Length;
            remaining.Remove(next);
        }

        if (position < sentence.Length)
        {
            parts.Add(new SentencePart(sentence[position..], null));
        }

        return parts;
    }

    private static string FallbackFormat(EmoteUse use)
    {
        return (use.IsFromYou, use.IsUntargeted) switch
        {
            _ when use.TargetName != null => BetweenOthersFormat,
            (true, true) => YouUntargetedFormat,
            (false, true) => OtherUntargetedFormat,
            (true, false) => FromYouFormat,
            (false, false) => ToYouFormat,
        };
    }

    private static string? GameSentence(EmoteUse use, List<Player> named)
    {
        var emote = Plugin.DataManager.GetExcelSheet<Emote>().GetRowOrDefault(use.EmoteId);
        var message = use.IsUntargeted ? emote?.LogMessageUntargeted.ValueNullable : emote?.LogMessageTargeted.ValueNullable;
        if (message == null)
        {
            return null;
        }

        try
        {
            var (source, target) = use.IsFromYou ? (YouMarker, use.PlayerName) : (use.PlayerName, use.TargetName ?? YouMarker);
            SeStringParameter[] parameters = [YouMarker, source, target, .. Enumerable.Repeat<SeStringParameter>(0u, ParameterCount - NamesCount)];
            var text = Plugin.SeStringEvaluator.EvaluateMacroString(WithLocalParameters(message.Value.Text.ToMacroString()), parameters).ExtractText();
            return text.Length > 0 &&
                   named.All(p => text.Contains(p.Name)) ? text : null;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Warning(ex, $"Failed to read the message of emote {use.EmoteId}.");
            return null;
        }
    }

    private static string WithLocalParameters(string macro)
    {
        return GlobalNumber().Replace(GlobalText().Replace(macro, "lstr$1"), match => $"lnum{int.Parse(match.Groups[1].Value) + NamesCount}");
    }

    [GeneratedRegex(@"\bgstr(\d+)")]
    private static partial Regex GlobalText();

    [GeneratedRegex(@"\bgnum(\d+)")]
    private static partial Regex GlobalNumber();

    #endregion

    #region Nested Classes

    private readonly record struct EmoteUse(uint EmoteId, bool IsFromYou, bool IsUntargeted, string PlayerName, string? TargetName);

    private readonly record struct SentencePart(string Text, Player? Player);

    #endregion
}
