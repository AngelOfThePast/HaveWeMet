using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Interface.Colors;
using Dapper.Contrib.Extensions;

namespace HaveWeMet;

public class Player : IComparable<Player>, IEquatable<Player>
{
    #region Properties

    public int Id { get; set; }

    public long Created { get; set; }

    public long Updated { get; set; }

    public long FirstSeen { get; set; }

    public long LastSeen { get; set; }

    public byte[]? Customize { get; set; }

    public int SeenCount { get; set; }

    public int OverworldSeenCount { get; set; }

    public KeyValuePair<FreeCompanyState, string> FreeCompany { get; set; } = new(FreeCompanyState.Unknown, string.Empty);

    public string Key { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Notes { get; set; } = string.Empty;

    public uint EntityId { get; set; }

    public uint WorldId { get; set; }

    public uint LastTerritoryType { get; set; }

    public ulong ContentId { get; set; }

    [Write(false)] public int PrimaryGroupId { get; set; }

    [Write(false)] public bool IsCurrent { get; set; }

    [Write(false)] public bool IsYourCharacter { get; set; }

    [Write(false)] public int OpenPlayerEncounterId { get; set; }

    [Write(false)] public string[] PreviousNames { get; set; } = [];

    [Write(false)] public string[] PreviousWorlds { get; set; } = [];

    [Write(false)] public PlayerConfig PlayerConfig { get; set; } = new(PlayerConfigType.Player);

    [Write(false)] public List<Tag> AssignedTags { get; set; } = [];

    public Dictionary<int, TagVisibility> TagVisibilities { get; set; } = [];

    [Write(false)] public List<Group> AssignedGroups { get; set; } = [];

    [Write(false)] public List<GroupAssignment> GroupLinks { get; set; } = [];

    [Write(false)] public Vector4 PlayerListNameColor { get; set; } = ImGuiColors.DalamudWhite;

    [Write(false)] public List<ListIcon> ListIcons { get; set; } = [];

    [Write(false)] public EncounterTallies EncounterTallies { get; set; } = new();

    public bool IsFemale => this.Customize?.ElementAtOrDefault((int)CustomizeIndex.Gender) == 1;

    #endregion

    #region Answers

    public int CompareTo(Player? other_player)
    {
        return other_player == null ? -1 : string.Compare(this.Name, other_player.Name, StringComparison.CurrentCultureIgnoreCase);
    }

    public bool Equals(Player? other_player) => this.GetHashCode() == other_player?.GetHashCode();

    public override bool Equals(object? other)
    {
        return other?.GetType() == typeof(Player) && this.GetHashCode() == other.GetHashCode();
    }

    public override int GetHashCode() => this.Key.GetHashCode();

    public string WorldName() => Sheets.GetWorldNameById(this.WorldId);

    public string DataCenterName() => Sheets.GetDataCenterNameByWorldId(this.WorldId);

    public string RaceName()
    {
        if (this.Customize == null || this.Customize.Length == 0)
        {
            return string.Empty;
        }

        var race = Sheets.RaceLookup[CharacterAppearance.Read(this.Customize).Race];
        return this.IsFemale ? race.FeminineName : race.MasculineName;
    }

    public string GenderName()
    {
        if (this.Customize == null || this.Customize.Length == 0)
        {
            return string.Empty;
        }

        return this.IsFemale ? Language.Female : Language.Male;
    }

    #endregion

}
