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

    #endregion

    #region Properties

    private static Dictionary<EmoteUse, string> Sentences { get; } = [];

    #endregion

    #region Drawing

    public static void Draw(Interaction interaction, Player player, Player? target)
    {
        var parts = PartsOf(interaction, player, target);
        for (var index = 0; index < parts.Count; index++)
        {
            if (index > 0)
            {
                ImGui.SameLine(0f, 0f);
            }

            DefaultTagLabel.Text(parts[index].Text, parts[index].Player?.PlayerListNameColor);
        }
    }

    #endregion

    #region Layout

    public static float Width(Interaction interaction, Player player, Player? target)
    {
        return PartsOf(interaction, player, target).Sum(p => DefaultTagLabel.TextWidth(p.Text));
    }

    #endregion

    #region Helpers

    private static List<SentencePart> PartsOf(Interaction interaction, Player player, Player? target)
    {
        var named = NamedPlayers(interaction, player, target);
        var sentence = SentenceOf(interaction, player, target, named);
        var parts = new List<SentencePart>();
        var position = 0;
        foreach (var (namedPlayer, nameStart) in NamesInOrder(sentence, named))
        {
            if (nameStart > position)
            {
                parts.Add(new SentencePart(sentence[position..nameStart], null));
            }

            parts.Add(new SentencePart(namedPlayer.Name, namedPlayer));
            position = nameStart + namedPlayer.Name.Length;
        }

        if (position < sentence.Length)
        {
            parts.Add(new SentencePart(sentence[position..], null));
        }

        return parts;
    }

    private static List<Player> NamedPlayers(Interaction interaction, Player player, Player? target)
    {
        if (target != null)
        {
            return [player, target];
        }

        return interaction.IsFromYou && interaction.IsUntargeted ? [] : [player];
    }

    private static List<(Player NamedPlayer, int NameStart)> NamesInOrder(string sentence, List<Player> named)
    {
        var names = new List<(Player NamedPlayer, int NameStart)>();
        var remaining = named.ToList();
        var position = 0;
        while (remaining.Any(p => StartOf(p, sentence, position) >= 0))
        {
            var next = remaining.Where(p => StartOf(p, sentence, position) >= 0)
                                .MinBy(p => StartOf(p, sentence, position))!;
            var nameStart = StartOf(next, sentence, position);
            names.Add((next, nameStart));
            position = nameStart + next.Name.Length;
            remaining.Remove(next);
        }

        return names;
    }

    private static int StartOf(Player named_player, string sentence, int position) => sentence.IndexOf(named_player.Name, position, StringComparison.Ordinal);

    private static string SentenceOf(Interaction interaction, Player player, Player? target, List<Player> named)
    {
        var use = new EmoteUse(interaction.EmoteId, interaction.IsFromYou, interaction.IsUntargeted, player.Name, target?.Name);
        if (!Sentences.TryGetValue(use, out var sentence))
        {
            sentence = GameSentence(use, named) ?? string.Format(FallbackFormat(use), EmoteLabel.Name(use.EmoteId), use.PlayerName, use.TargetName);
            Sentences[use] = sentence;
        }

        return sentence;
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
            var sentenceText = Plugin.SeStringEvaluator.EvaluateMacroString(WithLocalParameters(message.Value.Text.ToMacroString()), parameters).ExtractText();
            var isComplete = sentenceText.Length > 0 && named.All(p => sentenceText.Contains(p.Name));
            return isComplete ? sentenceText : null;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Warning(ex, $"Failed to read the message of emote {use.EmoteId}.");
            return null;
        }
    }

    private static string WithLocalParameters(string macro)
    {
        return GlobalNumber().Replace(GlobalText().Replace(macro, "lstr$1"), m => $"lnum{int.Parse(m.Groups[1].Value) + NamesCount}");
    }

    [GeneratedRegex(@"\bgstr(\d+)")]
    private static partial Regex GlobalText();

    [GeneratedRegex(@"\bgnum(\d+)")]
    private static partial Regex GlobalNumber();

    private static string FallbackFormat(EmoteUse use)
    {
        if (use.TargetName != null)
        {
            return Language.EmoteBetweenOthers;
        }

        if (use.IsUntargeted)
        {
            return use.IsFromYou ? Language.EmoteYouUntargeted : Language.EmoteOtherUntargeted;
        }

        return use.IsFromYou ? Language.EmoteFromYou : Language.EmoteToYou;
    }

    #endregion

    #region Nested Classes

    private readonly record struct EmoteUse(uint EmoteId, bool IsFromYou, bool IsUntargeted, string PlayerName, string? TargetName);

    private readonly record struct SentencePart(string Text, Player? Player);

    #endregion
}
