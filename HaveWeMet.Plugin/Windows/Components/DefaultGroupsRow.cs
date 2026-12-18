using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet;

public class DefaultGroupsRow
{
    #region Fields

    private const string Label = "Default Groups";
    private const string RemoveAddedPlayersQuestion = "Would you like to remove all players added to these groups through this setting?";
    private const string RemoveAllLabel = "Remove All";
    private const string KeepGroupingLabel = "Keep Grouping";
    private const string CancelLabel = "Cancel";
    private readonly ConfirmPrompt RemoveAddedPlayersPrompt;

    #endregion

    #region Constructors

    public DefaultGroupsRow(string id = "")
    {
        this.RemoveAddedPlayersPrompt = new($"##RemoveDefaultGroupPlayers{id}");
    }

    #endregion

    #region Methods

    public void Draw(IReadOnlyList<Helper.CheckOption> group_options, List<int> default_group_ids, GroupSource source, string help, Action save, Func<IDisposable?>? before_field = null)
    {
        var previousGroupIds = default_group_ids.ToList();
        bool changed;
        using (ImRaii.Disabled(group_options.Count == 0))
        {
            changed = Helper.CheckCombo(Label, group_options, default_group_ids, help, before_field: before_field);
        }

        if (changed)
        {
            save();
            foreach (var uncheckedGroupId in previousGroupIds.Except(default_group_ids))
            {
                this.AskToRemoveAddedPlayers(uncheckedGroupId, source, default_group_ids, save);
            }
        }

        this.RemoveAddedPlayersPrompt.Draw();
    }

    private void AskToRemoveAddedPlayers(int group_id, GroupSource source, List<int> default_group_ids, Action save)
    {
        if (PlayerCategoryService.CountPlayersAddedBy(group_id, source) == 0)
        {
            return;
        }

        this.RemoveAddedPlayersPrompt.Ask(
            RemoveAddedPlayersQuestion,
            new PromptChoice(RemoveAllLabel, () => PlayerCategoryService.RemoveSourceFromAllPlayers(group_id, source)),
            new PromptChoice(KeepGroupingLabel, () => PlayerCategoryService.ConvertSourceToManual(group_id, source)),
            new PromptChoice(CancelLabel, () => RecheckGroup(group_id, default_group_ids, save)));
    }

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
