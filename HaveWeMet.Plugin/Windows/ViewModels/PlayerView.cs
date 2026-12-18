using System.Collections.Generic;
using HaveWeMet.Models;

namespace HaveWeMet.Windows.ViewModels;

public class PlayerView
{
    #region Properties

    public int Id { get; set; }

    public bool IsYourCharacter { get; init; }

    public string Name { get; set; } = null!;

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

    public void MarkGroupPlayerAdded(Category category)
    {
        var pillIndex = GroupPills.FindIndex(pill => pill.Category.Id == category.Id);
        if (pillIndex >= 0)
        {
            GroupPills[pillIndex] = GroupPills[pillIndex] with { IsPlayerAdded = true };
            return;
        }

        GroupPills.Add(new GroupPillView(category, true, string.Empty, true));
        AssignedCategories.Add(category);
        UnassignedCategories.RemoveAll(unassigned => unassigned.Id == category.Id);
    }

    public void UnmarkGroupPlayerAdded(int categoryId)
    {
        var pillIndex = GroupPills.FindIndex(pill => pill.Category.Id == categoryId);
        if (pillIndex < 0)
        {
            return;
        }

        var pill = GroupPills[pillIndex];
        if (pill.IsInherited)
        {
            GroupPills[pillIndex] = pill with { IsPlayerAdded = false };
            return;
        }

        GroupPills.RemoveAt(pillIndex);
        AssignedCategories.RemoveAll(assigned => assigned.Id == categoryId);
        UnassignedCategories.Add(pill.Category);
    }

    #endregion
}
