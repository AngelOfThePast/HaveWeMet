using HaveWeMet;

namespace ProcessingTests;

public static class MarkTests
{
    private const uint HellOnRails = 1308;
    private const uint Everkeep = 1201;

    [Rule("Known marks anyone on the list, even at 0 times seen")]
    public static void Known(PretendPlay play)
    {
        PlayerTrackingService.CreateNewPlayer("Just Added", PretendPlay.HomeWorld, play.ContentIdOf("Just Added"), false);
        play.Settings.MarkRules = [MarkRule.Known()];
        ExpectMarks(play, "Just Added", (MarkRule.SlotsPerSide, "Known"));
    }

    [Rule("Cleared With counts every clear, and Seen With counts a run group once")]
    public static void Counting(PretendPlay play)
    {
        play.Run(HellOnRails, true, ["Farm Leader"], "Farm Leader");
        play.Run(HellOnRails, true, ["Farm Leader"], "Farm Leader");
        play.Settings.MarkRules =
        [
            Rule("two clears", MarkRuleType.ClearedWith, 0, MarkResolution.Any, Condition(HellOnRails, 2)),
            Rule("two meetings", MarkRuleType.SeenWith, 1, MarkResolution.Any, Condition(HellOnRails, 2)),
            Rule("one meeting", MarkRuleType.SeenWith, 2, MarkResolution.Any, Condition(HellOnRails, 1)),
        ];
        ExpectMarks(play, "Farm Leader", (0, "two clears"), (2, "one meeting"));
    }

    [Rule("A run without a clear counts as seen and not as cleared")]
    public static void Uncleared(PretendPlay play)
    {
        play.Run(HellOnRails, false, ["Prog Tank"], wipes: 5);
        play.Settings.MarkRules =
        [
            Rule("cleared", MarkRuleType.ClearedWith, 0, MarkResolution.Any, Condition(HellOnRails, 1)),
            Rule("seen", MarkRuleType.SeenWith, 1, MarkResolution.Any, Condition(HellOnRails, 1)),
        ];
        ExpectMarks(play, "Prog Tank", (1, "seen"));
    }

    [Rule("All, Any and At Least N need that many conditions")]
    public static void Resolutions(PretendPlay play)
    {
        play.Run(HellOnRails, true, ["Mark Friend"]);
        play.Run(Everkeep, true, ["Mark Friend"]);
        MarkCondition[] conditions = [Condition(HellOnRails, 1), Condition(Everkeep, 1), Condition(Everkeep, 9)];
        var (two, three) = (Rule("at least two", MarkRuleType.ClearedWith, 2, MarkResolution.AtLeast, conditions), Rule("at least three", MarkRuleType.ClearedWith, 3, MarkResolution.AtLeast, conditions));
        two.AtLeast = 2;
        three.AtLeast = 3;
        play.Settings.MarkRules =
        [
            Rule("any", MarkRuleType.ClearedWith, 0, MarkResolution.Any, conditions),
            Rule("all", MarkRuleType.ClearedWith, 1, MarkResolution.All, conditions),
            two,
            three,
            Rule("whole type", MarkRuleType.ClearedWith, 4, MarkResolution.All, new MarkCondition { Category = DutyCategory.ExtremeTrial, Count = 2 }),
        ];
        ExpectMarks(play, "Mark Friend", (0, "any"), (2, "at least two"), (4, "whole type"));
    }

    [Rule("In each slot the highest rule wins, and lower rules fill what it leaves empty")]
    public static void Slots(PretendPlay play)
    {
        play.Run(HellOnRails, true, ["Mark Friend"]);
        var high = Rule("high", MarkRuleType.Known, 0, MarkResolution.Any);
        var low = Rule("low", MarkRuleType.Known, 0, MarkResolution.Any);
        low.Slots[1] = new MarkSlot(NameplateMarkShape.Link, 0);
        play.Settings.MarkRules = [high, low];
        ExpectMarks(play, "Mark Friend", (0, "high"), (1, "low"));
    }

    private static MarkRule Rule(string name, MarkRuleType type, int slot, MarkResolution resolution, params MarkCondition[] conditions)
    {
        var rule = new MarkRule { Name = name, Type = type, Resolution = resolution, Conditions = [.. conditions] };
        rule.Slots[slot] = new MarkSlot(NameplateMarkShape.Star, 0);
        return rule;
    }

    private static MarkCondition Condition(uint territory_id, int count)
    {
        return new MarkCondition { Category = DutyCategories.Of(territory_id), TerritoryId = territory_id, Count = count };
    }

    private static void ExpectMarks(PretendPlay play, string name, params (int Slot, string Rule)[] expected)
    {
        play.ForgetGroups();
        var marks = MarkRuleMatcher.MarksAnywhere(play.Known(name)).Select((m, i) => (Slot: i, m)).Where(m => m.m.Slot.Shape != NameplateMarkShape.None).Select(m => $"{m.Slot} {m.m.RuleName}");
        play.Expect($"marks around {name}", string.Join(", ", expected.Select(e => $"{e.Slot} {e.Rule}")), string.Join(", ", marks));
    }
}
