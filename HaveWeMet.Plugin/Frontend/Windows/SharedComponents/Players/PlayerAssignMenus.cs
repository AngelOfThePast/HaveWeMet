using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Interface;

namespace HaveWeMet;

public static class PlayerAssignMenus
{
    #region Fields

    private const string GroupPopupId = "###AssignGroupMenu";
    private const string TagPopupId = "###AssignTagMenu";

    #endregion

    #region Drawing

    public static void Draw(Player clicked_player)
    {
        DrawGroupMenu(clicked_player);
        DrawTagMenu(clicked_player);
    }

    private static void DrawGroupMenu(Player clicked_player)
    {
        var groups = ServiceContext.GroupService.GetGroups(false);
        if (groups.Count == 0)
        {
            return;
        }

        GlassMenu.Submenu(Language.AssignPlayerGroup, FontAwesomeIcon.Users, GroupPopupId);
        using var popup = GlassMenu.Begin(GroupPopupId);
        if (!popup.Success)
        {
            return;
        }

        var addedGroupIds = clicked_player.GroupLinks.Where(l => l.Source == GroupSource.Manual)
                                                     .Select(l => l.GroupId)
                                                     .ToHashSet();
        foreach (var group in groups)
        {
            var isAdded = addedGroupIds.Contains(group.Id);
            var isClicked = GlassMenu.CheckItem(group.Name, isAdded);
            if (isClicked && isAdded)
            {
                PlayerGroupService.RemoveSourceFromPlayer(clicked_player.Id, group.Id, GroupSource.Manual);
            }
            else if (isClicked)
            {
                PlayerGroupService.AssignGroupToPlayer(clicked_player.Id, group.Id, GroupSource.Manual);
            }
        }
    }

    private static void DrawTagMenu(Player clicked_player)
    {
        var tags = CustomTags();
        if (tags.Count == 0)
        {
            return;
        }

        GlassMenu.Submenu(Language.AssignTag, FontAwesomeIcon.Tag, TagPopupId);
        using var popup = GlassMenu.Begin(TagPopupId);
        if (!popup.Success)
        {
            return;
        }

        var assignedTagIds = clicked_player.AssignedTags.Select(t => t.Id)
                                                        .ToHashSet();
        foreach (var customTag in tags)
        {
            var isAssigned = assignedTagIds.Contains(customTag.Id);
            var isClicked = GlassMenu.CheckItem(customTag.Name, isAssigned);
            if (isClicked && isAssigned)
            {
                PlayerTagService.UnassignTagFromPlayer(clicked_player.Id, customTag.Id);
            }
            else if (isClicked)
            {
                PlayerTagService.AssignTag(clicked_player.Id, customTag.Id);
            }
        }
    }

    #endregion

    #region Answers

    public static List<Tag> CustomTags()
    {
        return ServiceContext.TagService.GetAllTags()
                                        .Where(t => t.Type == TagType.Custom)
                                        .OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase)
                                        .ToList();
    }

    #endregion
}
