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
    public ConfigValue<string> NameplateCustomTitle;
    public ConfigValue<bool> NameplateShowInOverworld;
    public ConfigValue<bool> NameplateShowInContent;
    public ConfigValue<bool> NameplateShowInHighEndContent;
    public ConfigValue<uint> NameplateColor;
    public ConfigValue<bool> NameplateUseColor;
    public ConfigValue<bool> NameplateUseColorIfDead;
    public ConfigValue<NameplateTitleType> NameplateTitleType;
    public ConfigValue<bool> AlertNameChange;
    public ConfigValue<bool> AlertWorldTransfer;
    public ConfigValue<bool> AlertProximity;
    public ConfigValue<bool> AlertFormatIncludeCategory;
    public ConfigValue<bool> AlertFormatIncludeCustomTitle;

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
        this.NameplateCustomTitle = new ConfigValue<string>(inheritOverride, string.Empty);
        this.NameplateShowInOverworld = new ConfigValue<bool>(inheritOverride, true);
        this.NameplateShowInContent = new ConfigValue<bool>(inheritOverride, true);
        this.NameplateShowInHighEndContent = new ConfigValue<bool>(inheritOverride, true);
        this.NameplateColor = new ConfigValue<uint>(inheritOverride, 1);
        this.NameplateUseColor = new ConfigValue<bool>(inheritOverride, false);
        this.NameplateUseColorIfDead = new ConfigValue<bool>(inheritOverride, false);
        this.NameplateTitleType = new ConfigValue<NameplateTitleType>(inheritOverride, HaveWeMet.NameplateTitleType.NoChange);
        this.AlertNameChange = new ConfigValue<bool>(inheritOverride, true);
        this.AlertWorldTransfer = new ConfigValue<bool>(inheritOverride, true);
        this.AlertProximity = new ConfigValue<bool>(inheritOverride, false);
        this.AlertFormatIncludeCategory = new ConfigValue<bool>(inheritOverride, true);
        this.AlertFormatIncludeCustomTitle = new ConfigValue<bool>(inheritOverride, true);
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
               this.NameplateCustomTitle.InheritOverride == InheritOverride.Override ||
               this.NameplateShowInOverworld.InheritOverride == InheritOverride.Override ||
               this.NameplateShowInContent.InheritOverride == InheritOverride.Override ||
               this.NameplateShowInHighEndContent.InheritOverride == InheritOverride.Override ||
               this.NameplateColor.InheritOverride == InheritOverride.Override ||
               this.NameplateUseColor.InheritOverride == InheritOverride.Override ||
               this.NameplateUseColorIfDead.InheritOverride == InheritOverride.Override ||
               this.NameplateTitleType.InheritOverride == InheritOverride.Override ||
               this.AlertNameChange.InheritOverride == InheritOverride.Override ||
               this.AlertWorldTransfer.InheritOverride == InheritOverride.Override ||
               this.AlertProximity.InheritOverride == InheritOverride.Override ||
               this.AlertFormatIncludeCategory.InheritOverride == InheritOverride.Override ||
               this.AlertFormatIncludeCustomTitle.InheritOverride == InheritOverride.Override;
    }

    #endregion
}
