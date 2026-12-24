using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;

namespace HaveWeMet;

public class DataSettingsPage : SettingsScreenBase
{
    #region Fields

    private const int ActionPickerWidth = 180;
    private const int DeleteTabIndex = 0;
    private int SelectedActionIndex;

    #endregion

    #region Properties

    private int ItemsToDeleteCount { get; set; }
    private int TotalItemsCount { get; set; }
    private int PlayersToDeleteCount { get; set; }
    private bool IsDeleting { get; set; }
    private string StatusMessage { get; set; } = string.Empty;
    private Vector4 StatusColor { get; set; } = Vector4.Zero;
    private bool IsDirty { get; set; } = true;
    private string SqlQuery { get; set; } = string.Empty;
    private string SqlResult { get; set; } = string.Empty;
    private string SqlResultDisplay { get; set; } = string.Empty;
    private List<int> SelectedGroupIds { get; } = [];
    private TabSelector Tabs { get; } = new("DataTabs");
    private BackupsTab BackupList { get; } = new();

    private DeletionType SelectedDeletion => (DeletionType)this.SelectedActionIndex;

    #endregion

    #region Drawing

    public override void Draw()
    {
        this.Tabs.Draw(
        [
            new TabOption(Language.DeleteRecords, this.DrawDeleteTab),
            new TabOption(Language.SQLExecutor, this.DrawSqlExecutor),
            new TabOption(Language.Backups, this.BackupList.Draw),
        ]);
    }

    private void DrawDeleteTab()
    {
        PanelText.Colored(ImGuiColors.DalamudYellow, Language.BackupBeforeDeleting);
        ImGui.Spacing();
        using (var content = ImRaii.Child("###DeleteContent", new Vector2(-1, -FooterButton.FooterHeight * ImGuiHelpers.GlobalScale), false))
        {
            if (content.Success)
            {
                this.DrawDeleteOptions();
            }
        }

        if (!string.IsNullOrEmpty(this.StatusMessage))
        {
            ImGui.AlignTextToFramePadding();
            PanelText.Colored(this.StatusColor, this.StatusMessage);
            ImGui.SameLine();
        }

        var canDelete = !this.IsDeleting && this.ItemsToDeleteCount > 0 && string.IsNullOrEmpty(this.StatusMessage);
        if (FooterButton.DrawRight(Language.Delete, this.DeleteSummary(), canDelete))
        {
            ImGui.OpenPopup(Language.Confirmation);
        }

        this.DrawConfirmation();
    }

    private void DrawDeleteOptions()
    {
        var actions = Enum.GetNames<DeletionType>().Select(LanguageLookup.TextOf);
        if (Dropdown.DrawRow(Language.SelectDelete, ref this.SelectedActionIndex, actions, ActionPickerWidth))
        {
            this.MarkOptionsChanged();
        }

        ImGui.Spacing();
        if (this.IsDirty)
        {
            this.CountRecords();
        }

        switch (this.SelectedDeletion)
        {
            case DeletionType.DeletePlayers:
                this.DrawGroupFilter(Language.DeletePlayersInGroupsHelp);
                this.DrawKeepOptions(Language.KeepPlayers, this.Config.PlayerDataActionOptions, nameof(PlayerDeletionOptions.KeepPlayersWithCategories));
                break;
            case DeletionType.DeletePlayerSettings:
                this.DrawGroupFilter(Language.DeleteSettingsInGroupsHelp);
                this.DrawKeepOptions(Language.KeepPlayerSettings, this.Config.PlayerSettingsDataActionOptions, nameof(PlayerSettingsDeletionOptions.KeepSettingsForPlayersWithCategories));
                break;
            case DeletionType.DeleteEncounters:
                this.DrawEncounterOptions();
                break;
        }

        ImGui.Spacing();
    }

    private void DrawConfirmation()
    {
        using var popup = ImRaii.Popup(Language.Confirmation);
        if (!popup.Success)
        {
            return;
        }

        ImGui.TextUnformatted(this.DeleteSummary());
        ImGui.TextUnformatted(Language.ConfirmationQuestion);
        ImGui.Separator();
        if (GlassControls.Button(Language.Yes))
        {
            ImGui.CloseCurrentPopup();
            this.StartDeleting();
        }

        ImGui.SameLine();
        if (GlassControls.Button(Language.No))
        {
            ImGui.CloseCurrentPopup();
        }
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
            this.SqlResult = string.Empty;
            this.SqlResultDisplay = string.Empty;
            if (!string.IsNullOrEmpty(this.SqlQuery))
            {
                this.SqlResult = RepositoryContext.ExecuteSqlQuery(this.SqlQuery);
                this.SqlResultDisplay = this.SqlResult.Length > 1000 ? this.SqlResult[..1000] : this.SqlResult;
            }
        }

        ImGui.SameLine();
        if (GlassControls.Button(Language.CopyToClipboard))
        {
            ImGui.SetClipboardText(this.SqlResult);
        }
    }

    private string DeleteSummary()
    {
        if (this.ItemsToDeleteCount == 0 || this.TotalItemsCount == 0)
        {
            return Language.NoRecordsToDelete;
        }

        if (this.PlayersToDeleteCount > 0)
        {
            return string.Format(Language.DeleteEncountersAndPlayersCount, this.ItemsToDeleteCount, this.TotalItemsCount, this.PlayersToDeleteCount);
        }

        var summary = this.SelectedDeletion switch
        {
            DeletionType.DeletePlayers => Language.DeletePlayersCount,
            DeletionType.DeletePlayerSettings => Language.DeletePlayerSettingsCount,
            _ => Language.DeleteEncountersCount,
        };
        return string.Format(summary, this.ItemsToDeleteCount, this.TotalItemsCount);
    }

    private void DrawEncounterOptions()
    {
        var options = this.Config.EncounterDataActionOptions;
        var choices = DutyCategories.All.Select(c => new DropdownOption((int)c, DutyCategories.Name(c), DutyCategories.Icon(c)))
                                        .ToList();
        var selected = options.DeleteCategories.Select(c => (int)c)
                                               .ToList();
        if (Dropdown.DrawCheckRow(Language.DeleteDutyTypes, choices, selected, Language.DeleteDutyTypesHelp, Language.None))
        {
            options.DeleteCategories = selected.Select(i => (DutyCategory)i)
                                               .ToList();
            this.SaveOptions();
        }

        ImGui.Spacing();
        var keepRecent = options.KeepEncountersFromLast90Days;
        if (SettingControls.ToggleRow(LanguageLookup.TextOf(nameof(EncounterDeletionOptions.KeepEncountersFromLast90Days)), ref keepRecent))
        {
            options.KeepEncountersFromLast90Days = keepRecent;
            this.SaveOptions();
        }

        var deletePlayers = options.DeletePlayersLeftWithoutEncounters;
        if (SettingControls.ToggleRow(Language.DeletePlayersLeftWithoutEncounters, ref deletePlayers, "Data", Language.DeletePlayersLeftWithoutEncountersHelp))
        {
            options.DeletePlayersLeftWithoutEncounters = deletePlayers;
            this.SaveOptions();
        }
    }

    private void DrawKeepOptions(string heading, object options, string? group_keep_option)
    {
        using var section = SettingsSection.Begin(heading);
        foreach (var property in options.GetType().GetProperties())
        {
            var currentValue = (bool)(property.GetValue(options) ?? true);
            bool changed;
            using (ImRaii.Disabled(property.Name == group_keep_option && this.SelectedGroupIds.Count > 0))
            {
                changed = SettingControls.ToggleRow(LanguageLookup.TextOf(property.Name), ref currentValue);
            }

            if (changed)
            {
                property.SetValue(options, currentValue);
                this.SaveOptions();
            }
        }
    }

    private void DrawGroupFilter(string help)
    {
        var groupOptions = ServiceContext.GroupService.GetGroups()
                                                      .Select(g => new DropdownOption(g.Id, g.Name))
                                                      .ToList();
        if (this.SelectedGroupIds.RemoveAll(i => groupOptions.All(o => o.Id != i)) > 0)
        {
            this.MarkOptionsChanged();
        }

        bool changed;
        using (ImRaii.Disabled(groupOptions.Count == 0))
        {
            changed = Dropdown.DrawCheckRow(Language.OnlyPlayersInGroups, groupOptions, this.SelectedGroupIds, help, Language.AnyPlayer);
        }

        if (changed)
        {
            this.MarkOptionsChanged();
        }

        ImGui.Spacing();
    }

    #endregion

    #region Actions

    public void ShowDeleteRecords(DeletionType wanted_deletion)
    {
        this.Tabs.Select(DeleteTabIndex);
        this.SelectedActionIndex = (int)wanted_deletion;
        this.MarkOptionsChanged();
    }

    private void StartDeleting()
    {
        var wantedDeletion = this.SelectedDeletion;
        var groupIds = this.SelectedGroupIds.ToList();
        this.StatusMessage = Language.DeleteRecordsInProgress;
        this.StatusColor = ImGuiColors.DalamudYellow;
        this.IsDeleting = true;
        Task.Run(() => this.DeleteRecords(wantedDeletion, groupIds));
    }

    private void DeleteRecords(DeletionType wanted_deletion, List<int> group_ids)
    {
        var areDeleted = false;
        SafeAction.Run(() => areDeleted = AreDeleted(wanted_deletion, group_ids), "Failed to delete records.");
        this.AfterDeleting(areDeleted);
    }

    private static bool AreDeleted(DeletionType wanted_deletion, List<int> group_ids)
    {
        return wanted_deletion switch
        {
            DeletionType.DeletePlayers => ServiceContext.PlayerDataService.DeletePlayers(group_ids),
            DeletionType.DeletePlayerSettings => ServiceContext.PlayerDataService.DeletePlayerConfigs(group_ids),
            _ => ServiceContext.EncounterService.DeleteEncounters(),
        };
    }

    private void AfterDeleting(bool are_deleted)
    {
        this.StatusMessage = are_deleted ? Language.DeleteRecordsSuccess : Language.DeleteRecordsFailed;
        this.StatusColor = are_deleted ? ImGuiColors.HealerGreen : ImGuiColors.DalamudRed;
        this.IsDeleting = false;
        this.ItemsToDeleteCount = 0;
        this.TotalItemsCount = 0;
        this.IsDirty = true;
    }

    private void SaveOptions()
    {
        ServiceContext.ConfigService.SaveConfig(this.Config);
        this.MarkOptionsChanged();
    }

    private void MarkOptionsChanged()
    {
        this.IsDirty = true;
        this.StatusMessage = string.Empty;
    }

    #endregion

    #region Loading

    private void CountRecords()
    {
        this.IsDirty = false;
        this.PlayersToDeleteCount = 0;
        switch (this.SelectedDeletion)
        {
            case DeletionType.DeletePlayers:
                this.ItemsToDeleteCount = ServiceContext.PlayerCacheService.GetPlayersForDeletionCount(this.SelectedGroupIds);
                this.TotalItemsCount = ServiceContext.PlayerCacheService.GetAllPlayersCount();
                break;
            case DeletionType.DeletePlayerSettings:
                this.ItemsToDeleteCount = ServiceContext.PlayerCacheService.GetPlayerConfigsForDeletionCount(this.SelectedGroupIds);
                this.TotalItemsCount = ServiceContext.PlayerCacheService.GetPlayerConfigCount();
                break;
            case DeletionType.DeleteEncounters:
                this.ItemsToDeleteCount = ServiceContext.EncounterService.GetEncountersForDeletionCount();
                this.TotalItemsCount = EncounterService.GetEncountersCount();
                this.PlayersToDeleteCount = ServiceContext.EncounterService.GetPlayersForDeletionCount();
                break;
        }
    }

    #endregion
}
