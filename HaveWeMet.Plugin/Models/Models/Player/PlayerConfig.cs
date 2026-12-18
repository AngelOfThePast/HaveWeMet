using System.Linq;
using HaveWeMet.Models.Structs;

namespace HaveWeMet.Models;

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

    public PlayerConfig(PlayerConfigType playerConfigType)
    {
        PlayerConfigType = playerConfigType;
        var inheritOverride = PlayerConfigType == PlayerConfigType.Default ? InheritOverride.None : InheritOverride.Inherit;
        PlayerListNameColor = new ConfigValue<uint>(inheritOverride, 1);
        ListIcons = CreateListIcons(inheritOverride);
        NameplateCustomTitle = new ConfigValue<string>(inheritOverride, string.Empty);
        NameplateShowInOverworld = new ConfigValue<bool>(inheritOverride, true);
        NameplateShowInContent = new ConfigValue<bool>(inheritOverride, true);
        NameplateShowInHighEndContent = new ConfigValue<bool>(inheritOverride, true);
        NameplateColor = new ConfigValue<uint>(inheritOverride, 1);
        NameplateUseColor = new ConfigValue<bool>(inheritOverride, false);
        NameplateUseColorIfDead = new ConfigValue<bool>(inheritOverride, false);
        NameplateTitleType = new ConfigValue<NameplateTitleType>(inheritOverride, Models.NameplateTitleType.NoChange);
        AlertNameChange = new ConfigValue<bool>(inheritOverride, true);
        AlertWorldTransfer = new ConfigValue<bool>(inheritOverride, true);
        AlertProximity = new ConfigValue<bool>(inheritOverride, false);
        AlertFormatIncludeCategory = new ConfigValue<bool>(inheritOverride, true);
        AlertFormatIncludeCustomTitle = new ConfigValue<bool>(inheritOverride, true);
    }

    #endregion

    #region Methods

    public static ConfigValue<ListIconSlot>[] CreateListIcons(InheritOverride inheritOverride)
    {
        var slots = Enumerable.Repeat(new ConfigValue<ListIconSlot>(inheritOverride, new ListIconSlot(ListIconSource.Empty)), ListIconSlotCount).ToArray();
        slots[0].Value = new ListIconSlot(ListIconSource.MostSeenDutyType);
        slots[1].Value = new ListIconSlot(ListIconSource.MostSeenJob);
        return slots;
    }

    public PlayerConfig Clone()
    {
        var clone = (PlayerConfig)MemberwiseClone();
        clone.ListIcons = (ConfigValue<ListIconSlot>[])ListIcons.Clone();
        return clone;
    }

    public bool HasOverrides() =>
        PlayerListNameColor.InheritOverride == InheritOverride.Override
        || ListIcons.Any(slot => slot.InheritOverride == InheritOverride.Override)
        || NameplateCustomTitle.InheritOverride == InheritOverride.Override
        || NameplateShowInOverworld.InheritOverride == InheritOverride.Override
        || NameplateShowInContent.InheritOverride == InheritOverride.Override
        || NameplateShowInHighEndContent.InheritOverride == InheritOverride.Override
        || NameplateColor.InheritOverride == InheritOverride.Override
        || NameplateUseColor.InheritOverride == InheritOverride.Override
        || NameplateUseColorIfDead.InheritOverride == InheritOverride.Override
        || NameplateTitleType.InheritOverride == InheritOverride.Override
        || AlertNameChange.InheritOverride == InheritOverride.Override
        || AlertWorldTransfer.InheritOverride == InheritOverride.Override
        || AlertProximity.InheritOverride == InheritOverride.Override
        || AlertFormatIncludeCategory.InheritOverride == InheritOverride.Override
        || AlertFormatIncludeCustomTitle.InheritOverride == InheritOverride.Override;

    #endregion
}
