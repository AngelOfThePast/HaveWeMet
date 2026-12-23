using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet;

public class DefaultGroupsRow
{
    #region Properties

    private ConfirmPrompt RemoveAddedPlayersPrompt { get; }

    #endregion

    #region Constructors

    public DefaultGroupsRow(string prompt_id = "")
    {
        this.RemoveAddedPlayersPrompt = new($"##RemoveDefaultGroupPlayers{prompt_id}");
    }

    #endregion

    #region Drawing

    public void Draw(IReadOnlyList<DropdownOption> group_options, List<int> default_group_ids, GroupSource source, string help, Action save, Func<IDisposable?>? before_field = null)
    {
        var previousGroupIds = default_group_ids.ToList();
        bool isChanged;
        using (ImRaii.Disabled(group_options.Count == 0))
        {
            isChanged = Dropdown.DrawCheckRow(Language.DefaultGroups, group_options, default_group_ids, help, before_field: before_field);
        }

        if (isChanged)
        {
            save();
            var uncheckedGroupIds = previousGroupIds.Except(default_group_ids)
                                                    .Where(g => PlayerGroupService.CountPlayersAddedBy(g, source) != 0);
            foreach (var uncheckedGroupId in uncheckedGroupIds)
            {
                this.RemoveAddedPlayersPrompt.Ask(Language.RemoveAddedPlayersQuestion,
                    new PromptChoice(Language.RemoveAll, () => PlayerGroupService.RemoveSourceFromAllPlayers(uncheckedGroupId, source)),
                    new PromptChoice(Language.KeepGrouping, () => PlayerGroupService.ConvertSourceToManual(uncheckedGroupId, source)),
                    new PromptChoice(Language.Cancel, () => RecheckGroup(uncheckedGroupId, default_group_ids, save)));
            }
        }

        this.RemoveAddedPlayersPrompt.Draw();
    }

    #endregion

    #region Actions

    private static void RecheckGroup(int group_id, List<int> default_group_ids, Action save)
    {
        if (!default_group_ids.Contains(group_id))
        {
            default_group_ids.Add(group_id);
        }

        save();
    }

    #endregion
}
