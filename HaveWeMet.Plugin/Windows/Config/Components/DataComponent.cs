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
    private int SelectedActionIndex;
    private int ItemsToDeleteCount;
    private int TotalItemsCount;
    private Task? DeleteTask;
    private string StatusMessage = string.Empty;
    private Vector4 StatusColor = Vector4.Zero;
    private bool IsDirty = true;
    private string SqlQuery = string.Empty;
    private string SqlResult = string.Empty;
    private string SqlResultDisplay = string.Empty;
    private const string BackupsTabLabel = "Backups";
    private const string DeleteTabLabel = "Delete Records";
    private const float FooterHeight = 44f;
    private const string SelectDeleteLabel = "Select what you want to delete";
    private const string DeleteLabel = "Delete";
    private const string BackupWarning = "You may want to create a backup before deleting. You can do that in the Backups tab.";
    private readonly PillTabs Tabs = new("DataTabs");

    public Action? DrawBackupsTab { get; set; }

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

        using (var content = ImRaii.Child("###DeleteContent", new Vector2(-1, -FooterHeight * ImGuiHelpers.GlobalScale), false))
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
            SqlQuery = query;

        ImGuiHelpers.ScaledDummy(1f);

        using (var child = ImRaii.Child("##SQLResultChild", ImGuiHelpers.ScaledVector2(-1, 90), true, ImGuiWindowFlags.None))
        {
            if (child.Success)
                ImGui.TextUnformatted(SqlResultDisplay);
        }

        ImGuiHelpers.ScaledDummy(1f);
        if (Helper.GlassButton(Language.Execute))
            ExecuteSql();

        ImGui.SameLine();

        if (Helper.GlassButton(Language.CopyToClipboard))
            ImGui.SetClipboardText(SqlResult);
    }

    private void ExecuteSql()
    {
        SqlResult = string.Empty;
        SqlResultDisplay = string.Empty;
        if (string.IsNullOrEmpty(SqlQuery))
            return;

        SqlResult = RepositoryContext.ExecuteSqlQuery(SqlQuery);
        SqlResultDisplay = SqlResult.Length > 1000 ? SqlResult[..1000] : SqlResult;
    }

    private void DrawSelectAction()
    {
        var actions = Enum.GetNames<DataActionType>();
        if (Helper.Combo(SelectDeleteLabel, ref SelectedActionIndex, actions, 180))
            IsDirty = true;

        ImGui.Spacing();
    }

    private void DrawRun()
    {
        using var popup = ImRaii.Popup(Language.Confirmation);
        if (!popup.Success)
            return;

        ImGui.TextUnformatted(Language.ConfirmationQuestion);
        ImGui.Separator();
        if (Helper.GlassButton(Language.Yes))
        {
            ImGui.CloseCurrentPopup();

            StatusMessage = Language.DeleteRecordsInProgress;
            StatusColor = ImGuiColors.DalamudYellow;
            DeleteTask = (DataActionType)SelectedActionIndex switch
            {
                DataActionType.DeletePlayers => Task.Run(() =>
                    {
                        ServiceContext.PlayerDataService.DeletePlayers();
                        HandleTaskSuccess();
                    })
                    .ContinueWith(_ =>
                    {
                        HandlePostTaskSuccess();
                        ItemsToDeleteCount = ServiceContext.PlayerCacheService.GetPlayersForDeletionCount();
                        TotalItemsCount = ServiceContext.PlayerCacheService.GetAllPlayersCount();
                    }),
                DataActionType.DeletePlayerSettings => Task.Run(() =>
                    {
                        ServiceContext.PlayerDataService.DeletePlayerConfigs();
                        HandleTaskSuccess();
                    })
                    .ContinueWith(_ =>
                    {
                        HandlePostTaskSuccess();
                        ItemsToDeleteCount = ServiceContext.PlayerCacheService.GetPlayerConfigsForDeletionCount();
                        TotalItemsCount = ServiceContext.PlayerCacheService.GetPlayerConfigCount();
                    }),
                DataActionType.DeleteEncounters => Task.Run(() =>
                    {
                        ServiceContext.EncounterService.DeleteEncounters();
                        HandleTaskSuccess();
                    })
                    .ContinueWith(_ =>
                    {
                        HandlePostTaskSuccess();
                        ItemsToDeleteCount = ServiceContext.EncounterService.GetEncountersForDeletionCount();
                        TotalItemsCount = EncounterService.GetEncountersCount();
                    }),
                _ => throw new ArgumentOutOfRangeException(),
            };
        }

        ImGui.SameLine();

        if (Helper.GlassButton(Language.No))
            ImGui.CloseCurrentPopup();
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
            ImGui.OpenPopup(Language.Confirmation);
    }

    private string DeleteRecordsTooltip()
    {
        if (ItemsToDeleteCount == 0 || TotalItemsCount == 0)
            return Language.NoRecordsToDelete;

        var noun = (DataActionType)SelectedActionIndex switch
        {
            DataActionType.DeletePlayers => "player records",
            DataActionType.DeletePlayerSettings => "player setting records",
            DataActionType.DeleteEncounters => "encounter records",
            _ => "records",
        };

        return string.Format(CultureInfo.CurrentCulture, "You will delete {0:N0}/{1:N0} {2}", ItemsToDeleteCount, TotalItemsCount, noun);
    }

    private void DrawActionOptions()
    {
        switch ((DataActionType)SelectedActionIndex)
        {
            case DataActionType.DeletePlayers:
                if (IsDirty)
                {
                    IsDirty = false;
                    ItemsToDeleteCount = ServiceContext.PlayerCacheService.GetPlayersForDeletionCount();
                    TotalItemsCount = ServiceContext.PlayerCacheService.GetAllPlayersCount();
                }

                Helper.TextColored(ImGuiColors.DalamudViolet, Language.KeepPlayers);
                using (ImRaii.PushIndent(10f))
                {
                    foreach (var property in Config.PlayerDataActionOptions.GetType().GetProperties())
                    {
                        var currentValue = (bool)(property.GetValue(Config.PlayerDataActionOptions) ?? true);
                        if (Helper.Checkbox(Utils.GetLoc(property.Name), ref currentValue))
                        {
                            property.SetValue(Config.PlayerDataActionOptions, currentValue);
                            ServiceContext.ConfigService.SaveConfig(Config);
                            IsDirty = true;
                            StatusMessage = string.Empty;
                        }
                    }
                }
                break;
            case DataActionType.DeletePlayerSettings:
                if (IsDirty)
                {
                    IsDirty = false;
                    ItemsToDeleteCount = ServiceContext.PlayerCacheService.GetPlayerConfigsForDeletionCount();
                    TotalItemsCount = ServiceContext.PlayerCacheService.GetPlayerConfigCount();
                }

                Helper.TextColored(ImGuiColors.DalamudViolet, Language.KeepPlayerSettings);
                using (ImRaii.PushIndent(10f))
                {
                    foreach (var property in Config.PlayerSettingsDataActionOptions.GetType().GetProperties())
                    {
                        var currentValue = (bool)(property.GetValue(Config.PlayerSettingsDataActionOptions) ?? true);
                        if (Helper.Checkbox(Utils.GetLoc(property.Name), ref currentValue))
                        {
                            property.SetValue(Config.PlayerSettingsDataActionOptions, currentValue);
                            ServiceContext.ConfigService.SaveConfig(Config);
                            IsDirty = true;
                            StatusMessage = string.Empty;
                        }
                    }
                }
                break;
            case DataActionType.DeleteEncounters:
                if (IsDirty)
                {
                    IsDirty = false;
                    ItemsToDeleteCount = ServiceContext.EncounterService.GetEncountersForDeletionCount();
                    TotalItemsCount = EncounterService.GetEncountersCount();
                }

                Helper.TextColored(ImGuiColors.DalamudViolet, Language.KeepEncounters);
                using (ImRaii.PushIndent(10f))
                {
                    foreach (var property in Config.EncounterDataActionOptions.GetType().GetProperties())
                    {
                        var currentValue = (bool)(property.GetValue(Config.EncounterDataActionOptions) ?? true);
                        if (Helper.Checkbox(Utils.GetLoc(property.Name), ref currentValue))
                        {
                            property.SetValue(Config.EncounterDataActionOptions, currentValue);
                            ServiceContext.ConfigService.SaveConfig(Config);
                            IsDirty = true;
                            StatusMessage = string.Empty;
                        }
                    }
                }
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }

        ImGui.Spacing();
    }
}
