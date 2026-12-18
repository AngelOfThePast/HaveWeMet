using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Interface;
using HaveWeMet.Domain;
using HaveWeMet.Models;
using HaveWeMet.Resource;

namespace HaveWeMet.Windows.Components;

public static class PlayerAssignMenus
{
    #region Fields

    private const string AssignTagLabel = "Assign Tag";
    private const string GroupPopupId = "###AssignGroupMenu";
    private const string TagPopupId = "###AssignTagMenu";

    #endregion

    #region Methods

    public static void Draw(Player player)
    {
        DrawGroupMenu(player);
        DrawTagMenu(player);
    }

    public static List<Tag> CustomTags() =>
        ServiceContext.TagService.GetAllTags()
            .Where(tag => tag.Type == TagType.Custom)
            .OrderBy(tag => tag.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

    private static void DrawGroupMenu(Player player)
    {
        var groups = ServiceContext.CategoryService.GetCategories(false);
        if (groups.Count == 0)
        {
            return;
        }

        GlassMenu.Submenu(Language.AssignPlayerCategory, FontAwesomeIcon.Users, GroupPopupId);
        using var popup = GlassMenu.Begin(GroupPopupId);
        if (!popup.Success)
        {
            return;
        }

        var addedGroupIds = player.GroupLinks
            .Where(link => link.Source == GroupSource.Manual)
            .Select(link => link.CategoryId)
            .ToHashSet();
        foreach (var group in groups)
        {
            var isAdded = addedGroupIds.Contains(group.Id);
            if (!GlassMenu.CheckItem(group.Name, isAdded))
            {
                continue;
            }

            if (isAdded)
            {
                PlayerCategoryService.RemoveSourceFromPlayer(player.Id, group.Id, GroupSource.Manual);
            }
            else
            {
                PlayerCategoryService.AssignCategoryToPlayer(player.Id, group.Id, GroupSource.Manual);
            }
        }
    }

    private static void DrawTagMenu(Player player)
    {
        var tags = CustomTags();
        if (tags.Count == 0)
        {
            return;
        }

        GlassMenu.Submenu(AssignTagLabel, FontAwesomeIcon.Tag, TagPopupId);
        using var popup = GlassMenu.Begin(TagPopupId);
        if (!popup.Success)
        {
            return;
        }

        var assignedTagIds = player.AssignedTags.Select(tag => tag.Id).ToHashSet();
        foreach (var tag in tags)
        {
            var isAssigned = assignedTagIds.Contains(tag.Id);
            if (!GlassMenu.CheckItem(tag.Name, isAssigned))
            {
                continue;
            }

            if (isAssigned)
            {
                PlayerTagService.UnassignTagFromPlayer(player.Id, tag.Id);
            }
            else
            {
                PlayerTagService.AssignTag(player.Id, tag.Id);
            }
        }
    }

    #endregion
}
