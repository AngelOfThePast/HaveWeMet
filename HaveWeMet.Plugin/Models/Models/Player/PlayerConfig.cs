using System.Linq;

namespace HaveWeMet;

public class PlayerConfig
{
    #region Fields

    public bool IsChanged;
    public int? PlayerId;
    public int? CategoryId;
    public PlayerConfigType PlayerConfigType;
    public ConfigValue<uint> PlayerListNameColor;
    public const int ListIconSlotCount = 5;
    public ConfigValue<ListIconSlot>[] ListIcons = CreateListIcons(InheritOverride.Inherit);
    public ConfigValue<NameplateMarkShape> NameplateMark;
    public ConfigValue<NameplateMarkPlacement> NameplateMarkPlacement;
    public ConfigValue<uint> NameplateColor;
    public ConfigValue<bool> NameplateUseColor;

    #endregion

    #region Properties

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
        this.PlayerListNameColor = new ConfigValue<uint>(inheritOverride, 1);
        this.ListIcons = CreateListIcons(inheritOverride);
        this.NameplateMark = new ConfigValue<NameplateMarkShape>(inheritOverride, NameplateMarkShape.Hexagon);
        this.NameplateMarkPlacement = new ConfigValue<NameplateMarkPlacement>(inheritOverride, HaveWeMet.NameplateMarkPlacement.End);
        this.NameplateColor = new ConfigValue<uint>(inheritOverride, 1);
        this.NameplateUseColor = new ConfigValue<bool>(inheritOverride, false);
    }

    #endregion

    #region Methods

    public static ConfigValue<ListIconSlot>[] CreateListIcons(InheritOverride inherit_override)
    {
        var slots = Enumerable.Repeat(new ConfigValue<ListIconSlot>(inherit_override, new ListIconSlot(ListIconSource.Empty)), ListIconSlotCount)
                              .ToArray();
        slots[0].Value = new ListIconSlot(ListIconSource.MostSeenDutyType);
        slots[1].Value = new ListIconSlot(ListIconSource.MostSeenJob);
        return slots;
    }

    public PlayerConfig Clone()
    {
        var clone = (PlayerConfig)this.MemberwiseClone();
        clone.ListIcons = (ConfigValue<ListIconSlot>[])this.ListIcons.Clone();
        return clone;
    }

    public bool HasOverrides()
    {
        return this.PlayerListNameColor.InheritOverride == InheritOverride.Override ||
               this.ListIcons.Any(s => s.InheritOverride == InheritOverride.Override) ||
               this.NameplateColor.InheritOverride == InheritOverride.Override ||
               this.NameplateMark.InheritOverride == InheritOverride.Override ||
               this.NameplateMarkPlacement.InheritOverride == InheritOverride.Override ||
               this.NameplateUseColor.InheritOverride == InheritOverride.Override;
    }

    #endregion
}
