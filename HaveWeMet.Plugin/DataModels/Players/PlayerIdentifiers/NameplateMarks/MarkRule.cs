using System.Collections.Generic;

namespace HaveWeMet;

public class MarkRule
{
    #region Fields

    public const int SlotsPerSide = 5;
    public const int SlotCount = SlotsPerSide * 2;

    #endregion

    #region Properties

    public string Name { get; set; } = Language.NewMark;

    public MarkPlaces ShownIn { get; set; } = MarkPlaces.All;

    public MarkRuleType Type { get; set; } = MarkRuleType.ClearedWith;

    public MarkResolution Resolution { get; set; } = MarkResolution.Any;

    public int AtLeast { get; set; } = 1;

    public List<MarkCondition> Conditions { get; set; } = [];

    public MarkSlot[] Slots { get; set; } = new MarkSlot[SlotCount];

    #endregion

    #region Answers

    public static MarkRule Known()
    {
        var rule = new MarkRule
        {
            Name = Language.Known,
            Type = MarkRuleType.Known,
        };
        rule.Slots[SlotsPerSide] = new MarkSlot(NameplateMarkShape.Hexagon, 0);
        return rule;
    }

    #endregion
}

public class MarkCondition
{
    #region Properties

    public DutyCategory Category { get; set; } = DutyCategory.UltimateRaid;

    public uint TerritoryId { get; set; }

    public uint? RaidId { get; set; }

    public int Count { get; set; } = 1;

    #endregion
}

public readonly record struct MarkSlot(NameplateMarkShape Shape, uint ColorId);
