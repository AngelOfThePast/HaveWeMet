using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Interface;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend;
using HaveWeMet.Domain;
using HaveWeMet.Enums;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;
using HaveWeMet.Resource;
using HaveWeMet.Windows.Components;

namespace HaveWeMet.Windows.Config.Components;

public class DataComponent : ConfigViewComponent
{
    #region Fields

    private int SelectedActionIndex;
    private int ItemsToDeleteCount;
    private int TotalItemsCount;
    private int PlayersToDeleteCount;
    private Task? DeleteTask;
    private string StatusMessage = string.Empty;
    private Vector4 StatusColor = Vector4.Zero;
    private bool IsDirty = true;
    private string SqlQuery = string.Empty;
    private string SqlResult = string.Empty;
    private string SqlResultDisplay = string.Empty;
    private const string BackupsTabLabel = "Backups";
    private const string DeleteTabLabel = "Delete Records";
    private const string SelectDeleteLabel = "Select what you want to delete";
    private const string DeleteLabel = "Delete";
    private const string BackupWarning = "You may want to create a backup before deleting. You can do that in the Backups tab.";
    private const string GroupFilterLabel = "Only players in groups";
    private const string AllGroupsText = "Any player";
    private const string PlayersGroupFilterHelp = "Pick groups to delete only players in them. While groups are picked, \"keep players with groups\" is ignored.";
    private const string SettingsGroupFilterHelp = "Pick groups to delete only the settings of players in them. While groups are picked, \"keep settings for players with groups\" is ignored.";
    private const int ActionPickerWidth = 180;
    private const string DeleteCategoriesLabel = "Delete encounters of content type";
    private const string DeleteCategoriesHelp = "Pick the kinds of encounters to delete. Nothing is deleted until you pick at least one.";
    private const string NoCategoriesText = "None";
    private const string DeletePlayersLabel = "Delete players who no longer have any other encounters";
    private const string DeletePlayersHelp = "After the encounters go, also deletes the players who were in them and have no encounters left. Players with notes, custom tags, groups or settings are kept.";
    private readonly List<int> SelectedGroupIds = [];
    private readonly PillTabs Tabs = new("DataTabs");
    private const int DeleteTabIndex = 0;

    #endregion

    #region Properties

    public Action? DrawBackupsTab { get; set; }

    private DataActionType SelectedAction => (DataActionType)SelectedActionIndex;

    #endregion

    #region Methods

    public void ShowDeleteRecords(DataActionType action)
    {
        Tabs.Select(DeleteTabIndex);
        SelectedActionIndex = (int)action;
        MarkOptionsChanged();
    }

    public override void Draw() => DrawControls();

    private void DrawControls()
    {
        Tabs.Draw(
        [
            new PillTab(DeleteTabLabel, DrawPurge),
            new PillTab(Language.SQLExecutor, DrawSqlExecutor),
            new PillTab(BackupsTabLabel, () => DrawBackupsTab?.Invoke()),
        ]);
    }

    private void DrawPurge()
    {
        Helper.TextColored(ImGuiColors.DalamudYellow, BackupWarning);
        ImGui.Spacing();

        using (var content = ImRaii.Child("###DeleteContent", new Vector2(-1, -Helper.FooterHeight * ImGuiHelpers.GlobalScale), false))
        {
            if (content.Success)
            {
                DrawSelectAction();
                DrawActionOptions();
            }
        }

        DrawDeleteFooter();
        DrawRun();
    }

    private void DrawSqlExecutor()
    {
        ImGuiHelpers.ScaledDummy(1f);

        var query = SqlQuery;
        if (ImGui.InputTextMultiline("###SQLInput", ref query, 1000, ImGuiHelpers.ScaledVector2(-1, 90), ImGuiInputTextFlags.None))
        {
            SqlQuery = query;
        }

        ImGuiHelpers.ScaledDummy(1f);

        using (var child = ImRaii.Child("##SQLResultChild", ImGuiHelpers.ScaledVector2(-1, 90), true, ImGuiWindowFlags.None))
        {
            if (child.Success)
            {
                ImGui.TextUnformatted(SqlResultDisplay);
            }
        }

        ImGuiHelpers.ScaledDummy(1f);
        if (GlassControls.Button(Language.Execute))
        {
            ExecuteSql();
        }

        ImGui.SameLine();

        if (GlassControls.Button(Language.CopyToClipboard))
        {
            ImGui.SetClipboardText(SqlResult);
        }
    }

    private void ExecuteSql()
    {
        SqlResult = string.Empty;
        SqlResultDisplay = string.Empty;
        if (string.IsNullOrEmpty(SqlQuery))
        {
            return;
        }

        SqlResult = RepositoryContext.ExecuteSqlQuery(SqlQuery);
        SqlResultDisplay = SqlResult.Length > 1000 ? SqlResult[..1000] : SqlResult;
    }

    private void DrawSelectAction()
    {
        var actions = Enum.GetNames<DataActionType>().Select(Utils.GetLoc);
        if (Helper.Combo(SelectDeleteLabel, ref SelectedActionIndex, actions, ActionPickerWidth))
        {
            MarkOptionsChanged();
        }

        ImGui.Spacing();
    }

    private void MarkOptionsChanged()
    {
        IsDirty = true;
        StatusMessage = string.Empty;
    }

    private void DrawRun()
    {
        using var popup = ImRaii.Popup(Language.Confirmation);
        if (!popup.Success)
        {
            return;
        }

        ImGui.TextUnformatted(DeleteRecordsTooltip());
        ImGui.TextUnformatted(Language.ConfirmationQuestion);
        ImGui.Separator();
        if (GlassControls.Button(Language.Yes))
        {
            ImGui.CloseCurrentPopup();
            StartDelete(SelectedAction);
        }

        ImGui.SameLine();

        if (GlassControls.Button(Language.No))
        {
            ImGui.CloseCurrentPopup();
        }
    }

    private void StartDelete(DataActionType action)
    {
        StatusMessage = Language.DeleteRecordsInProgress;
        StatusColor = ImGuiColors.DalamudYellow;
        var groupIds = SelectedGroupIds.ToList();
        DeleteTask = Task.Run(() =>
            {
                RunDelete(action, groupIds);
                HandleTaskSuccess();
            })
            .ContinueWith(_ => HandlePostTaskSuccess());
    }

    private static void RunDelete(DataActionType action, IReadOnlyCollection<int> groupIds)
    {
        switch (action)
        {
            case DataActionType.DeletePlayers:
                ServiceContext.PlayerDataService.DeletePlayers(groupIds);
                break;
            case DataActionType.DeletePlayerSettings:
                ServiceContext.PlayerDataService.DeletePlayerConfigs(groupIds);
                break;
            case DataActionType.DeleteEncounters:
                ServiceContext.EncounterService.DeleteEncounters();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(action));
        }
    }

    private void HandleTaskSuccess()
    {
        StatusMessage = Language.DeleteRecordsSuccess;
        StatusColor = ImGuiColors.HealerGreen;
    }

    private void HandlePostTaskSuccess()
    {
        DeleteTask = null;
        ItemsToDeleteCount = 0;
        TotalItemsCount = 0;
        IsDirty = true;
    }

    private void DrawDeleteFooter()
    {
        if (!string.IsNullOrEmpty(StatusMessage))
        {
            ImGui.AlignTextToFramePadding();
            Helper.TextColored(StatusColor, StatusMessage);
            ImGui.SameLine();
        }

        var isDisabled = DeleteTask != null || ItemsToDeleteCount == 0 || !string.IsNullOrEmpty(StatusMessage);
        if (Helper.FooterButton(DeleteLabel, DeleteRecordsTooltip(), !isDisabled))
        {
            ImGui.OpenPopup(Language.Confirmation);
        }
    }

    private string DeleteRecordsTooltip()
    {
        if (ItemsToDeleteCount == 0 || TotalItemsCount == 0)
        {
            return Language.NoRecordsToDelete;
        }

        var noun = SelectedAction switch
        {
            DataActionType.DeletePlayers => "player records",
            DataActionType.DeletePlayerSettings => "player setting records",
            DataActionType.DeleteEncounters => "encounter records",
            _ => "records",
        };

        var players = PlayersToDeleteCount > 0 ? string.Format(CultureInfo.CurrentCulture, " and {0:N0} players", PlayersToDeleteCount) : string.Empty;
        return string.Format(CultureInfo.CurrentCulture, "You will delete {0:N0}/{1:N0} {2}{3}", ItemsToDeleteCount, TotalItemsCount, noun, players);
    }

    private void RefreshCounts()
    {
        (ItemsToDeleteCount, TotalItemsCount) = SelectedAction switch
        {
            DataActionType.DeletePlayers => (ServiceContext.PlayerCacheService.GetPlayersForDeletionCount(SelectedGroupIds), ServiceContext.PlayerCacheService.GetAllPlayersCount()),
            DataActionType.DeletePlayerSettings => (ServiceContext.PlayerCacheService.GetPlayerConfigsForDeletionCount(SelectedGroupIds), ServiceContext.PlayerCacheService.GetPlayerConfigCount()),
            DataActionType.DeleteEncounters => (ServiceContext.EncounterService.GetEncountersForDeletionCount(), EncounterService.GetEncountersCount()),
            _ => throw new ArgumentOutOfRangeException(),
        };
        PlayersToDeleteCount = SelectedAction == DataActionType.DeleteEncounters ? ServiceContext.EncounterService.GetPlayersForDeletionCount() : 0;
    }

    private void DrawActionOptions()
    {
        if (IsDirty)
        {
            IsDirty = false;
            RefreshCounts();
        }

        switch (SelectedAction)
        {
            case DataActionType.DeletePlayers:
                DrawGroupFilter(PlayersGroupFilterHelp);
                DrawKeepOptions(Language.KeepPlayers, Config.PlayerDataActionOptions, nameof(PlayerDataActionOptions.KeepPlayersWithCategories));
                break;
            case DataActionType.DeletePlayerSettings:
                DrawGroupFilter(SettingsGroupFilterHelp);
                DrawKeepOptions(Language.KeepPlayerSettings, Config.PlayerSettingsDataActionOptions, nameof(PlayerSettingsDataActionOptions.KeepSettingsForPlayersWithCategories));
                break;
            case DataActionType.DeleteEncounters:
                this.DrawEncounterOptions();
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }

        ImGui.Spacing();
    }

    private void DrawEncounterOptions()
    {
        var options = Config.EncounterDataActionOptions;
        var choices = DutyCategories.All.Select(c => new Helper.CheckOption((int)c, DutyCategories.Name(c), DutyCategories.Icon(c))).ToList();
        var selected = options.DeleteCategories.Select(c => (int)c).ToList();
        if (Helper.CheckCombo(DeleteCategoriesLabel, choices, selected, DeleteCategoriesHelp, NoCategoriesText))
        {
            options.DeleteCategories = selected.Select(i => (DutyCategory)i).ToList();
            this.SaveEncounterOptions();
        }

        ImGui.Spacing();
        var keepRecent = options.KeepEncountersFromLast90Days;
        if (Helper.Checkbox(Utils.GetLoc(nameof(EncounterDataActionOptions.KeepEncountersFromLast90Days)), ref keepRecent))
        {
            options.KeepEncountersFromLast90Days = keepRecent;
            this.SaveEncounterOptions();
        }

        var deletePlayers = options.DeletePlayersLeftWithoutEncounters;
        if (Helper.Checkbox(DeletePlayersLabel, "Data", ref deletePlayers, help: DeletePlayersHelp))
        {
            options.DeletePlayersLeftWithoutEncounters = deletePlayers;
            this.SaveEncounterOptions();
        }
    }

    private void SaveEncounterOptions()
    {
        ServiceContext.ConfigService.SaveConfig(Config);
        this.MarkOptionsChanged();
    }

    private void DrawKeepOptions(string heading, object options, string? groupKeepOption)
    {
        using var section = SettingsSection.Begin(heading);
        foreach (var property in options.GetType().GetProperties())
        {
            var currentValue = (bool)(property.GetValue(options) ?? true);
            bool changed;
            using (ImRaii.Disabled(property.Name == groupKeepOption && SelectedGroupIds.Count > 0))
            {
                changed = Helper.Checkbox(Utils.GetLoc(property.Name), ref currentValue);
            }

            if (!changed)
            {
                continue;
            }

            property.SetValue(options, currentValue);
            ServiceContext.ConfigService.SaveConfig(Config);
            MarkOptionsChanged();
        }
    }

    private void DrawGroupFilter(string help)
    {
        var groupOptions = ServiceContext.CategoryService.GetCategories()
            .Select(group => new Helper.CheckOption(group.Id, group.Name))
            .ToList();
        if (SelectedGroupIds.RemoveAll(id => groupOptions.All(option => option.Id != id)) > 0)
        {
            MarkOptionsChanged();
        }

        bool changed;
        using (ImRaii.Disabled(groupOptions.Count == 0))
        {
            changed = Helper.CheckCombo(GroupFilterLabel, groupOptions, SelectedGroupIds, help, AllGroupsText);
        }

        if (changed)
        {
            MarkOptionsChanged();
        }

        ImGui.Spacing();
    }

    #endregion
}
