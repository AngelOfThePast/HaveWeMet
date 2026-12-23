using System;
using System.Collections.Generic;
using Dalamud.Interface;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;

namespace HaveWeMet;

public class BackupComponent : ConfigComponentBase
{
    #region Fields

    private readonly List<float> ColumnWidths = [];
    private List<Backup> Backups = null!;
    private Tuple<ConfirmationState, Backup>? BackupToDelete;
    private bool ShowError;

    #endregion

    #region Properties

    private string[] ColumnsHeaderKeys =>
    [
        Language.Type, Language.Name, Language.Created, Language.Size, Language.Delete
    ];

    #endregion

    #region Methods

    public override void Draw()
    {
        this.Backups = BackupService.GetBackups();

        using var child = ImRaii.Child("Backup");
        if (!child.Success)
        {
            return;
        }

        if (this.ShowError)
        {
            Helper.TextColored(ImGuiColors.DalamudRed, Language.BackupErrorMessage);
        }
        else if (this.Backups.Count == 0)
        {
            Helper.TextColored(ImGuiColors.DalamudYellow, Language.NoBackupsMessage);
        }
        else
        {
            this.DrawBackupList();
        }

        ImGuiHelpers.ScaledDummy(5f);
        if (GlassControls.Button(Language.RunBackup))
        {
            ServiceContext.BackupService.RunBackup(BackupType.Manual);
        }

        ImGui.SameLine();

        if (GlassControls.Button(Language.RunBackupCleanup))
        {
            ServiceContext.BackupService.AutoDeleteBackups();
        }
    }

    public void CalcSize()
    {
        var headers = this.ColumnsHeaderKeys;

        this.ColumnWidths.Clear();
        var columnPaddings = new[]
        {
            70f * ImGuiHelpers.GlobalScale, // Type
            175f * ImGuiHelpers.GlobalScale, // Name
            50f * ImGuiHelpers.GlobalScale, // Created
            50f * ImGuiHelpers.GlobalScale, // Size
            150f * ImGuiHelpers.GlobalScale // Delete
        };

        for (var i = 0; i < headers.Length; i++)
        {
            var computedWidth = ImGui.CalcTextSize(headers[i]).X + columnPaddings[i];
            this.ColumnWidths.Add(computedWidth);
        }
    }

    private void DrawBackupList()
    {
        var headers = this.ColumnsHeaderKeys;
        if (this.ColumnWidths.Count == 0)
        {
            this.CalcSize();
        }

        using var table = ImRaii.Table("BackupTable", headers.Length, ImGuiTableFlags.None);
        if (table.Success)
        {
            for (var i = 0; i < headers.Length; i++)
            {
                ImGui.TableSetupColumn($"Backup_Table_Col_{i + 1}", ImGuiTableColumnFlags.WidthFixed, this.ColumnWidths[i] * ImGuiHelpers.GlobalScale);
            }

            foreach (var header in headers)
            {
                ImGui.TableNextColumn();
                PanelText.Heading(header);
            }

            ImGui.TableNextRow();
            ImGui.TableNextColumn();

            foreach (var listedBackup in this.Backups)
            {
                ImGui.TextUnformatted(LanguageLookup.TextOf(listedBackup.BackupType.ToString()));
                ImGui.TableNextColumn();
                ImGui.TextUnformatted(listedBackup.DisplayName);
                ImGui.TableNextColumn();
                ImGui.TextUnformatted(listedBackup.Created.ToTimeSpan());
                ImGui.TableNextColumn();
                ImGui.TextUnformatted(FormatFileSize(listedBackup.Size));
                ImGui.TableNextColumn();

                Helper.Confirm(listedBackup, FontAwesomeIcon.Trash, Language.ConfirmDelete, ref this.BackupToDelete);
                if (this.BackupToDelete?.Item1 == ConfirmationState.Confirmed)
                {
                    this.DeleteBackup();
                }
                else if (this.BackupToDelete?.Item1 == ConfirmationState.None)
                {
                    this.BackupToDelete = null;
                }

                ImGui.TableNextColumn();
            }
        }
    }

    private void DeleteBackup()
    {
        var backupToDelete = this.BackupToDelete?.Item2;
        if (backupToDelete == null || !ServiceContext.BackupService.DeleteBackup(backupToDelete))
        {
            this.ShowError = true;
        }

        this.BackupToDelete = null;
    }

    private static string FormatFileSize(long byte_count)
    {
        string[] sizes =
        [
            Language.Byte, Language.Kilobyte,
            Language.Megabyte, Language.Gigabyte,
            Language.Terabyte
        ];

        var order = 0;
        while (byte_count >= 1024 &&
               order < sizes.Length - 1)
        {
            order++;
            byte_count /= 1024;
        }

        return $"{byte_count:0.##} {sizes[order]}";
    }

    #endregion
}
