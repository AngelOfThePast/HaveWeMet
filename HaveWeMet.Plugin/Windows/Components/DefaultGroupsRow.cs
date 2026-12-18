using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Interface.Utility.Raii;
using HaveWeMet.Domain;
using HaveWeMet.Models;

namespace HaveWeMet.Windows.Components;

public class DefaultGroupsRow(string id = "")
{
    #region Fields

    private const string Label = "Default Groups";
    private const string RemoveAddedPlayersQuestion = "Would you like to remove all players added to these groups through this setting?";
    private const string RemoveAllLabel = "Remove All";
    private const string KeepGroupingLabel = "Keep Grouping";
    private const string CancelLabel = "Cancel";
    private readonly ConfirmPrompt RemoveAddedPlayersPrompt = new($"##RemoveDefaultGroupPlayers{id}");

    #endregion

    #region Methods

    public void Draw(IReadOnlyList<Helper.CheckOption> groupOptions, List<int> defaultGroupIds, GroupSource source, string help, Action save, Func<IDisposable?>? beforeField = null)
    {
        var previousGroupIds = defaultGroupIds.ToList();
        bool changed;
        using (ImRaii.Disabled(groupOptions.Count == 0))
        {
            changed = Helper.CheckCombo(Label, groupOptions, defaultGroupIds, help, beforeField: beforeField);
        }

        if (changed)
        {
            save();
            foreach (var uncheckedGroupId in previousGroupIds.Except(defaultGroupIds))
            {
                AskToRemoveAddedPlayers(uncheckedGroupId, source, defaultGroupIds, save);
            }
        }

        RemoveAddedPlayersPrompt.Draw();
    }

    private void AskToRemoveAddedPlayers(int groupId, GroupSource source, List<int> defaultGroupIds, Action save)
    {
        if (PlayerCategoryService.CountPlayersAddedBy(groupId, source) == 0)
        {
            return;
        }

        RemoveAddedPlayersPrompt.Ask(
            RemoveAddedPlayersQuestion,
            new PromptChoice(RemoveAllLabel, () => PlayerCategoryService.RemoveSourceFromAllPlayers(groupId, source)),
            new PromptChoice(KeepGroupingLabel, () => PlayerCategoryService.ConvertSourceToManual(groupId, source)),
            new PromptChoice(CancelLabel, () => RecheckGroup(groupId, defaultGroupIds, save)));
    }

    private static void RecheckGroup(int groupId, List<int> defaultGroupIds, Action save)
    {
        if (!defaultGroupIds.Contains(groupId))
        {
            defaultGroupIds.Add(groupId);
        }

        save();
    }

    #endregion
}
