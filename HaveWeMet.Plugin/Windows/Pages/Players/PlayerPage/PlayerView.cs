using System.Collections.Generic;

namespace HaveWeMet;

public class PlayerView
{
    #region Properties

    public int Id { get; set; }

    public bool IsYourCharacter { get; init; }

    public string Name { get; set; } = null!;

    public PlayerMark[] Marks { get; set; } = [];

    public string HomeWorld { get; set; } = null!;

    public string FreeCompany { get; set; } = null!;

    public string FirstSeen { get; set; } = null!;

    public string LastSeen { get; set; } = null!;

    public string LastLocation { get; set; } = null!;

    public string? LastLocationNote { get; set; }

    public string SeenCount { get; set; } = null!;

    public string OverworldSeenCount { get; set; } = null!;

    public string Appearance { get; set; } = null!;

    public string PreviousNames { get; set; } = null!;

    public string PreviousWorlds { get; set; } = null!;

    public List<Tag> AssignedTags { get; set; } = [];

    public Dictionary<int, TagVisibility> TagVisibilities { get; set; } = [];

    public List<Tag> UnassignedTags { get; set; } = [];

    public int PrimaryGroupId { get; set; }

    public List<Group> AssignedGroups { get; set; } = [];

    public List<Group> UnassignedGroups { get; set; } = [];

    public List<GroupPillView> GroupPills { get; set; } = [];

    public string Notes { get; set; } = null!;

    public PlayerConfig PlayerConfig { get; set; } = null!;

    public List<PlayerEncounterView> Encounters { get; set; } = [];

    public List<PlayerEncounterView> FieldOpRaids { get; set; } = [];

    public List<IReadOnlyList<uint>> FieldOpVisitJobs { get; set; } = [];

    #endregion

    #region Update

    public void MarkGroupPlayerAdded(Group added_group)
    {
        var pillIndex = this.GroupPills.FindIndex(p => p.ShownGroup.Id == added_group.Id);
        if (pillIndex >= 0)
        {
            this.GroupPills[pillIndex] = this.GroupPills[pillIndex] with { IsPlayerAdded = true };
        }
        else
        {
            this.GroupPills.Add(new GroupPillView(added_group, true, string.Empty, true));
            this.AssignedGroups.Add(added_group);
            this.UnassignedGroups.RemoveAll(g => g.Id == added_group.Id);
        }
    }

    public void UnmarkGroupPlayerAdded(int group_id)
    {
        var pillIndex = this.GroupPills.FindIndex(p => p.ShownGroup.Id == group_id);
        if (pillIndex >= 0)
        {
            var groupPill = this.GroupPills[pillIndex];
            if (groupPill.IsInherited)
            {
                this.GroupPills[pillIndex] = groupPill with { IsPlayerAdded = false };
            }
            else
            {
                this.GroupPills.RemoveAt(pillIndex);
                this.AssignedGroups.RemoveAll(g => g.Id == group_id);
                this.UnassignedGroups.Add(groupPill.ShownGroup);
            }
        }
    }

    #endregion
}
