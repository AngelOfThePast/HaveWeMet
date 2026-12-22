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

    public int PrimaryCategoryId { get; set; }

    public List<Category> AssignedCategories { get; set; } = [];

    public List<Category> UnassignedCategories { get; set; } = [];

    public List<GroupPillView> GroupPills { get; set; } = [];

    public string Notes { get; set; } = null!;

    public PlayerConfig PlayerConfig { get; set; } = null!;

    public List<PlayerEncounterView> Encounters { get; set; } = [];

    public List<PlayerEncounterView> FieldOpRaids { get; set; } = [];

    public List<IReadOnlyList<uint>> FieldOpVisitJobs { get; set; } = [];

    public List<PlayerNameWorldHistoryView> PlayerNameWorldHistories { get; set; } = [];

    public List<PlayerCustomizeHistoryView> PlayerCustomizeHistories { get; set; } = [];

    #endregion

    #region Methods

    public void MarkGroupPlayerAdded(Category added_group)
    {
        var pillIndex = this.GroupPills.FindIndex(pill => pill.Category.Id == added_group.Id);
        if (pillIndex >= 0)
        {
            this.GroupPills[pillIndex] = this.GroupPills[pillIndex] with { IsPlayerAdded = true };
            return;
        }

        this.GroupPills.Add(new GroupPillView(added_group, true, string.Empty, true));
        this.AssignedCategories.Add(added_group);
        this.UnassignedCategories.RemoveAll(unassigned => unassigned.Id == added_group.Id);
    }

    public void UnmarkGroupPlayerAdded(int category_id)
    {
        var pillIndex = this.GroupPills.FindIndex(pill => pill.Category.Id == category_id);
        if (pillIndex < 0)
        {
            return;
        }

        var pill = this.GroupPills[pillIndex];
        if (pill.IsInherited)
        {
            this.GroupPills[pillIndex] = pill with { IsPlayerAdded = false };
            return;
        }

        this.GroupPills.RemoveAt(pillIndex);
        this.AssignedCategories.RemoveAll(assigned => assigned.Id == category_id);
        this.UnassignedCategories.Add(pill.Category);
    }

    #endregion
}
