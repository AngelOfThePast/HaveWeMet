using System.Linq;

namespace HaveWeMet;

public class PlayerConfig
{
    #region Fields

    public bool IsChanged;
    public InheritableSetting<uint> PlayerListNameColor;
    public const int ListIconSlotCount = 5;

    #endregion

    #region Properties

    public int? PlayerId { get; set; }

    public int? GroupId { get; set; }

    public PlayerConfigType PlayerConfigType { get; set; }

    public InheritableSetting<ListIconSlot>[] ListIcons { get; set; } = CreateListIcons(InheritOverride.Inherit);

    public int Id { get; set; }

    public long Created { get; set; }

    public long Updated { get; set; }

    #endregion

    #region Constructors

    public PlayerConfig() { }

    public PlayerConfig(PlayerConfigType player_config_type)
    {
        this.PlayerConfigType = player_config_type;
        var inheritOverride = this.PlayerConfigType == PlayerConfigType.Default ? InheritOverride.None : InheritOverride.Inherit;
        this.PlayerListNameColor = new InheritableSetting<uint>(inheritOverride, 1);
        this.ListIcons = CreateListIcons(inheritOverride);
    }

    #endregion

    #region Answers

    public static InheritableSetting<ListIconSlot>[] CreateListIcons(InheritOverride inherit_override)
    {
        var slots = Enumerable.Repeat(new InheritableSetting<ListIconSlot>(inherit_override, new ListIconSlot(ListIconSource.Empty)), ListIconSlotCount)
                              .ToArray();
        slots[0].Value = new ListIconSlot(ListIconSource.MostSeenDutyType);
        slots[1].Value = new ListIconSlot(ListIconSource.MostSeenJob);
        return slots;
    }

    public PlayerConfig Clone()
    {
        var clone = (PlayerConfig)this.MemberwiseClone();
        clone.ListIcons = (InheritableSetting<ListIconSlot>[])this.ListIcons.Clone();
        return clone;
    }

    public bool HasOverrides()
    {
        return this.PlayerListNameColor.InheritOverride == InheritOverride.Override || this.ListIcons.Any(s => s.InheritOverride == InheritOverride.Override);
    }

    #endregion
}
