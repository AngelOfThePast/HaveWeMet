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

namespace HaveWeMet;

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

    private DataActionType SelectedAction => (DataActionType)this.SelectedActionIndex;

    #endregion

    #region Methods

    public void ShowDeleteRecords(DataActionType action)
    {
        this.Tabs.Select(DeleteTabIndex);
        this.SelectedActionIndex = (int)action;
        this.MarkOptionsChanged();
    }

    public override void Draw()
    {
        this.DrawControls();
    }

    private void DrawControls()
    {
        this.Tabs.Draw(
        [
            new PillTab(DeleteTabLabel, this.DrawPurge),
            new PillTab(Language.SQLExecutor, this.DrawSqlExecutor),
            new PillTab(BackupsTabLabel, () => this.DrawBackupsTab?.Invoke()),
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
                this.DrawSelectAction();
                this.DrawActionOptions();
            }
        }

        this.DrawDeleteFooter();
        this.DrawRun();
    }

    private void DrawSqlExecutor()
    {
        ImGuiHelpers.ScaledDummy(1f);

        var query = this.SqlQuery;
        if (ImGui.InputTextMultiline("###SQLInput", ref query, 1000, ImGuiHelpers.ScaledVector2(-1, 90), ImGuiInputTextFlags.None))
        {
            this.SqlQuery = query;
        }

        ImGuiHelpers.ScaledDummy(1f);

        using (var child = ImRaii.Child("##SQLResultChild", ImGuiHelpers.ScaledVector2(-1, 90), true, ImGuiWindowFlags.None))
        {
            if (child.Success)
            {
                ImGui.TextUnformatted(this.SqlResultDisplay);
            }
        }

        ImGuiHelpers.ScaledDummy(1f);
        if (GlassControls.Button(Language.Execute))
        {
            this.ExecuteSql();
        }

        ImGui.SameLine();

        if (GlassControls.Button(Language.CopyToClipboard))
        {
            ImGui.SetClipboardText(this.SqlResult);
        }
    }

    private void ExecuteSql()
    {
        this.SqlResult = string.Empty;
        this.SqlResultDisplay = string.Empty;
        if (string.IsNullOrEmpty(this.SqlQuery))
        {
            return;
        }

        this.SqlResult = RepositoryContext.ExecuteSqlQuery(this.SqlQuery);
        this.SqlResultDisplay = this.SqlResult.Length > 1000 ? this.SqlResult[..1000] : this.SqlResult;
    }

    private void DrawSelectAction()
    {
        var actions = Enum.GetNames<DataActionType>().Select(Utils.GetLoc);
        if (Helper.Combo(SelectDeleteLabel, ref this.SelectedActionIndex, actions, ActionPickerWidth))
        {
            this.MarkOptionsChanged();
        }

        ImGui.Spacing();
    }

    private void MarkOptionsChanged()
    {
        this.IsDirty = true;
        this.StatusMessage = string.Empty;
    }

    private void DrawRun()
    {
        using var popup = ImRaii.Popup(Language.Confirmation);
        if (!popup.Success)
        {
            return;
        }

        ImGui.TextUnformatted(this.DeleteRecordsTooltip());
        ImGui.TextUnformatted(Language.ConfirmationQuestion);
        ImGui.Separator();
        if (GlassControls.Button(Language.Yes))
        {
            ImGui.CloseCurrentPopup();
            this.StartDelete(this.SelectedAction);
        }

        ImGui.SameLine();

        if (GlassControls.Button(Language.No))
        {
            ImGui.CloseCurrentPopup();
        }
    }

    private void StartDelete(DataActionType action)
    {
        this.StatusMessage = Language.DeleteRecordsInProgress;
        this.StatusColor = ImGuiColors.DalamudYellow;
        var groupIds = this.SelectedGroupIds.ToList();
        this.DeleteTask = Task.Run(() =>
            {
                RunDelete(action, groupIds);
                this.HandleTaskSuccess();
            })
            .ContinueWith(_ => this.HandlePostTaskSuccess());
    }

    private static void RunDelete(DataActionType action, IReadOnlyCollection<int> group_ids)
    {
        switch (action)
        {
            case DataActionType.DeletePlayers:
                ServiceContext.PlayerDataService.DeletePlayers(group_ids);
                break;
            case DataActionType.DeletePlayerSettings:
                ServiceContext.PlayerDataService.DeletePlayerConfigs(group_ids);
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
        this.StatusMessage = Language.DeleteRecordsSuccess;
        this.StatusColor = ImGuiColors.HealerGreen;
    }

    private void HandlePostTaskSuccess()
    {
        this.DeleteTask = null;
        this.ItemsToDeleteCount = 0;
        this.TotalItemsCount = 0;
        this.IsDirty = true;
    }

    private void DrawDeleteFooter()
    {
        if (!string.IsNullOrEmpty(this.StatusMessage))
        {
            ImGui.AlignTextToFramePadding();
            Helper.TextColored(this.StatusColor, this.StatusMessage);
            ImGui.SameLine();
        }

        var isDisabled = this.DeleteTask != null ||
                         this.ItemsToDeleteCount == 0 ||
                         !string.IsNullOrEmpty(this.StatusMessage);
        if (Helper.FooterButton(DeleteLabel, this.DeleteRecordsTooltip(), !isDisabled))
        {
            ImGui.OpenPopup(Language.Confirmation);
        }
    }

    private string DeleteRecordsTooltip()
    {
        if (this.ItemsToDeleteCount == 0 ||
            this.TotalItemsCount == 0)
        {
            return Language.NoRecordsToDelete;
        }

        var noun = this.SelectedAction switch
        {
            DataActionType.DeletePlayers => "player records",
            DataActionType.DeletePlayerSettings => "player setting records",
            DataActionType.DeleteEncounters => "encounter records",
            _ => "records",
        };

        var players = this.PlayersToDeleteCount > 0 ? string.Format(CultureInfo.CurrentCulture, " and {0:N0} players", this.PlayersToDeleteCount) : string.Empty;
        return string.Format(CultureInfo.CurrentCulture, "You will delete {0:N0}/{1:N0} {2}{3}", this.ItemsToDeleteCount, this.TotalItemsCount, noun, players);
    }

    private void RefreshCounts()
    {
        (this.ItemsToDeleteCount, this.TotalItemsCount) = this.SelectedAction switch
        {
            DataActionType.DeletePlayers => (ServiceContext.PlayerCacheService.GetPlayersForDeletionCount(this.SelectedGroupIds), ServiceContext.PlayerCacheService.GetAllPlayersCount()),
            DataActionType.DeletePlayerSettings => (ServiceContext.PlayerCacheService.GetPlayerConfigsForDeletionCount(this.SelectedGroupIds), ServiceContext.PlayerCacheService.GetPlayerConfigCount()),
            DataActionType.DeleteEncounters => (ServiceContext.EncounterService.GetEncountersForDeletionCount(), EncounterService.GetEncountersCount()),
            _ => throw new ArgumentOutOfRangeException(),
        };
        this.PlayersToDeleteCount = this.SelectedAction == DataActionType.DeleteEncounters ? ServiceContext.EncounterService.GetPlayersForDeletionCount() : 0;
    }

    private void DrawActionOptions()
    {
        if (this.IsDirty)
        {
            this.IsDirty = false;
            this.RefreshCounts();
        }

        switch (this.SelectedAction)
        {
            case DataActionType.DeletePlayers:
                this.DrawGroupFilter(PlayersGroupFilterHelp);
                this.DrawKeepOptions(Language.KeepPlayers, this.Config.PlayerDataActionOptions, nameof(PlayerDataActionOptions.KeepPlayersWithCategories));
                break;
            case DataActionType.DeletePlayerSettings:
                this.DrawGroupFilter(SettingsGroupFilterHelp);
                this.DrawKeepOptions(Language.KeepPlayerSettings, this.Config.PlayerSettingsDataActionOptions, nameof(PlayerSettingsDataActionOptions.KeepSettingsForPlayersWithCategories));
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
        var options = this.Config.EncounterDataActionOptions;
        var choices = DutyCategories.All.Select(c => new Helper.CheckOption((int)c, DutyCategories.Name(c), DutyCategories.Icon(c)))
                                        .ToList();
        var selected = options.DeleteCategories.Select(c => (int)c)
                                               .ToList();
        if (Helper.CheckCombo(DeleteCategoriesLabel, choices, selected, DeleteCategoriesHelp, NoCategoriesText))
        {
            options.DeleteCategories = selected.Select(i => (DutyCategory)i)
                                               .ToList();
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
        ServiceContext.ConfigService.SaveConfig(this.Config);
        this.MarkOptionsChanged();
    }

    private void DrawKeepOptions(string heading, object options, string? group_keep_option)
    {
        using var section = SettingsSection.Begin(heading);
        foreach (var property in options.GetType().GetProperties())
        {
            var currentValue = (bool)(property.GetValue(options) ?? true);
            bool changed;
            using (ImRaii.Disabled(property.Name == group_keep_option &&
                                   this.SelectedGroupIds.Count > 0))
            {
                changed = Helper.Checkbox(Utils.GetLoc(property.Name), ref currentValue);
            }

            if (!changed)
            {
                continue;
            }

            property.SetValue(options, currentValue);
            ServiceContext.ConfigService.SaveConfig(this.Config);
            this.MarkOptionsChanged();
        }
    }

    private void DrawGroupFilter(string help)
    {
        var groupOptions = ServiceContext.CategoryService.GetCategories()
            .Select(g => new Helper.CheckOption(g.Id, g.Name))
            .ToList();
        if (this.SelectedGroupIds.RemoveAll(id => groupOptions.All(o => o.Id != id)) > 0)
        {
            this.MarkOptionsChanged();
        }

        bool changed;
        using (ImRaii.Disabled(groupOptions.Count == 0))
        {
            changed = Helper.CheckCombo(GroupFilterLabel, groupOptions, this.SelectedGroupIds, help, AllGroupsText);
        }

        if (changed)
        {
            this.MarkOptionsChanged();
        }

        ImGui.Spacing();
    }

    #endregion
}
