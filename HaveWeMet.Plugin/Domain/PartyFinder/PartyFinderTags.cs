using System;
using System.Linq;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;

namespace HaveWeMet;

[Flags]
public enum PartyFinderTag
{
    None = 0,
    DutyComplete = 1,
    DutyIncomplete = 2,
    WeeklyRewardUnclaimed = 4,
    GreedOnly = 8,
    Lootmaster = 16,
    BeginnersWelcome = 32,
    OnePlayerPerJob = 64,
    UnrestrictedParty = 128,
    MinimumItemLevel = 256,
    SilenceEcho = 512,
    Japanese = 1 << 10,
    English = 1 << 11,
    German = 1 << 12,
    French = 1 << 13,
    LeaderJapanese = 1 << 14,
    LeaderEnglish = 1 << 15,
    LeaderGerman = 1 << 16,
    LeaderFrench = 1 << 17,
}

public readonly record struct PartyFinderLanguage(string Letter, bool IsAllowed, bool IsLeaders);

public static class PartyFinderTags
{
    #region Fields

    private const int LanguageShift = 10;
    private const int LeaderLanguageShift = 14;
    private static readonly (string Letter, PartyFinderTag Allowed, PartyFinderTag Leaders)[] LanguageLetters =
    [
        ("J", PartyFinderTag.Japanese, PartyFinderTag.LeaderJapanese),
        ("E", PartyFinderTag.English, PartyFinderTag.LeaderEnglish),
        ("D", PartyFinderTag.German, PartyFinderTag.LeaderGerman),
        ("F", PartyFinderTag.French, PartyFinderTag.LeaderFrench),
    ];
    private static readonly (PartyFinderTag Tag, string Name)[] Names =
    [
        (PartyFinderTag.DutyComplete, "Duty Complete"),
        (PartyFinderTag.DutyIncomplete, "Duty Incomplete"),
        (PartyFinderTag.WeeklyRewardUnclaimed, "Duty Complete (Weekly Reward Unclaimed)"),
        (PartyFinderTag.GreedOnly, "Greed Only"),
        (PartyFinderTag.Lootmaster, "Lootmaster"),
        (PartyFinderTag.BeginnersWelcome, "Beginners Welcome"),
        (PartyFinderTag.OnePlayerPerJob, "One Player per Job"),
        (PartyFinderTag.UnrestrictedParty, "Unrestricted Party"),
        (PartyFinderTag.MinimumItemLevel, "Minimum IL"),
        (PartyFinderTag.SilenceEcho, "Silence Echo"),
    ];

    #endregion

    #region Methods

    public static PartyFinderTag From(AgentLookingForGroup.CompletionStatus completion, AgentLookingForGroup.LootRule loot_rule, AgentLookingForGroup.DutyFinderSetting settings, bool beginners_welcome, bool one_player_per_job, AgentLookingForGroup.Language languages, AgentLookingForGroup.Language leader_language)
    {
        return Completion(completion) | Loot(loot_rule) | Settings(settings) |
        (PartyFinderTag)((int)languages << LanguageShift) | (PartyFinderTag)((int)leader_language << LeaderLanguageShift) |
        (beginners_welcome ? PartyFinderTag.BeginnersWelcome : PartyFinderTag.None) |
        (one_player_per_job ? PartyFinderTag.OnePlayerPerJob : PartyFinderTag.None);
    }

    public static PartyFinderLanguage[] Languages(PartyFinderTag tags)
    {
        return LanguageLetters.Select(l => new PartyFinderLanguage(l.Letter, tags.HasFlag(l.Allowed), tags.HasFlag(l.Leaders)))
                              .ToArray();
    }

    public static bool HasLanguages(PartyFinderTag tags) => LanguageLetters.Any(l => tags.HasFlag(l.Allowed));

    public static string? BracketText(int? objective, int? tags)
    {
        var flags = (PartyFinderTag)(tags ?? 0);
        var names = Names.Where(e => flags.HasFlag(e.Tag))
                         .Select(e => e.Name)
                         .Prepend(PartyFinderObjectives.Name(objective))
                         .OfType<string>()
                         .ToList();
        return names.Count == 0 ? null : string.Concat(names.Select(n => $"[{n}]"));
    }

    private static PartyFinderTag Completion(AgentLookingForGroup.CompletionStatus completion)
    {
        return completion switch
        {
            AgentLookingForGroup.CompletionStatus.DutyComplete => PartyFinderTag.DutyComplete,
            AgentLookingForGroup.CompletionStatus.DutyIncomplete => PartyFinderTag.DutyIncomplete,
            AgentLookingForGroup.CompletionStatus.DutyCompleteWeeklyUnclaimed => PartyFinderTag.WeeklyRewardUnclaimed,
            _ => PartyFinderTag.None,
        };
    }

    private static PartyFinderTag Loot(AgentLookingForGroup.LootRule loot_rule)
    {
        return loot_rule switch
        {
            AgentLookingForGroup.LootRule.GreedOnly => PartyFinderTag.GreedOnly,
            AgentLookingForGroup.LootRule.Lootmaster => PartyFinderTag.Lootmaster,
            _ => PartyFinderTag.None,
        };
    }

    private static PartyFinderTag Settings(AgentLookingForGroup.DutyFinderSetting settings)
    {
        return (settings.HasFlag(AgentLookingForGroup.DutyFinderSetting.UnrestrictedParty) ? PartyFinderTag.UnrestrictedParty : PartyFinderTag.None) |
        (settings.HasFlag(AgentLookingForGroup.DutyFinderSetting.MinimumIL) ? PartyFinderTag.MinimumItemLevel : PartyFinderTag.None) |
        (settings.HasFlag(AgentLookingForGroup.DutyFinderSetting.SilenceEcho) ? PartyFinderTag.SilenceEcho : PartyFinderTag.None);
    }

    #endregion
}
