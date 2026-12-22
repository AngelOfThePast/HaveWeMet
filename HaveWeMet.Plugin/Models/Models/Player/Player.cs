using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Interface;
using Dalamud.Interface.Colors;
using Dapper.Contrib.Extensions;

namespace HaveWeMet;

using System.Linq;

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

    [Write(false)]
    public int PrimaryCategoryId { get; set; }

    [Write(false)]
    public bool IsCurrent { get; set; }

    [Write(false)]
    public bool IsYourCharacter { get; set; }

    [Write(false)]
    public int OpenPlayerEncounterId { get; set; }

    [Write(false)]
    public string[] PreviousNames { get; set; } = [];

    [Write(false)]
    public string[] PreviousWorlds { get; set; } = [];

    [Write(false)]
    public PlayerConfig PlayerConfig { get; set; } = new(PlayerConfigType.Player);

    [Write(false)]
    public List<Tag> AssignedTags { get; set; } = [];

    public Dictionary<int, TagVisibility> TagVisibilities { get; set; } = [];

    [Write(false)]
    public List<Category> AssignedCategories { get; set; } = [];

    [Write(false)]
    public List<GroupAssignment> GroupLinks { get; set; } = [];

    [Write(false)]
    public Vector4 PlayerListNameColor { get; set; } = ImGuiColors.DalamudWhite;

    [Write(false)]
    public List<ListIcon> ListIcons { get; set; } = [];

    [Write(false)]
    public EncounterTallies EncounterTallies { get; set; } = new();

    public bool IsFemale => this.Customize is { Length: > (int)CustomizeIndex.Gender } customize &&
                            customize[(int)CustomizeIndex.Gender] == 1;

    #endregion

    #region Methods

    public override int GetHashCode()
    {
        return this.Key.GetHashCode();
    }

    public int CompareTo(Player? other_player)
    {
        if (other_player is null)
        {
            return -1;
        }

        return string.Compare(this.Name, other_player.Name, StringComparison.CurrentCultureIgnoreCase);
    }

    public bool Equals(Player? other_player)
    {
        if (other_player is null)
        {
            return false;
        }

        return this.GetHashCode() == other_player.GetHashCode();
    }

    public override bool Equals(object? obj)
    {
        if (obj is not Player otherPlayer)
        {
            return false;
        }

        return this.GetHashCode() == otherPlayer.GetHashCode();
    }

    public string WorldName()
    {
        return Sheets.GetWorldNameById(this.WorldId);
    }

    public string DataCenterName()
    {
        return Sheets.GetDataCenterNameByWorldId(this.WorldId);
    }

    public string FullyQualifiedName()
    {
        return $"{this.Name}@{this.WorldName()} (#{this.Id})";
    }

    public string RaceName()
    {
        var customizeArr = this.Customize;
        if (customizeArr is { Length: > 0 })
        {
            var customize = CharaCustomizeData.MapCustomizeData(customizeArr);
            var gender = customize.Gender;
            return gender switch
            {
                0 => Sheets.RaceLookup[customize.Race].MasculineName,
                1 => Sheets.RaceLookup[customize.Race].FeminineName,
                _ => string.Empty
            };
        }

        return string.Empty;
    }

    public string GenderName()
    {
        var customizeArr = this.Customize;
        if (customizeArr is { Length: > 0 })
        {
            var customize = CharaCustomizeData.MapCustomizeData(customizeArr);
            var gender = customize.Gender;
            return gender switch
            {
                0 => Language.Male,
                1 => Language.Female,
                _ => string.Empty
            };
        }

        return string.Empty;
    }

    #endregion
}
