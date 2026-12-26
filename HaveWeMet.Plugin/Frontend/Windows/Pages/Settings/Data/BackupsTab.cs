using System;
using System.Collections.Generic;
using Dalamud.Interface;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend;

namespace HaveWeMet;

public class BackupsTab : SettingsScreenBase
{
    #region Fields

    private const long ReloadIntervalMs = 1000;
    private const double BytesPerKilobyte = 1024;

    #endregion

    #region Properties

    private List<Backup> Backups { get; set; } = [];
    private long LoadedAt { get; set; }
    private ConfirmPrompt DeletePrompt { get; } = new("##BackupDeletePrompt");
    private bool HasDeleteFailed { get; set; }
    private bool HasBackupFailed { get; set; }

    private static (string Heading, float Padding)[] Columns =>
    [
        (Language.Type, 70f), (Language.Name, 175f), (Language.Created, 50f), (Language.Size, 50f), (Language.Delete, 20f),
    ];

    #endregion

    #region Drawing

    public override void Draw()
    {
        if (Environment.TickCount64 - this.LoadedAt >= ReloadIntervalMs)
        {
            this.LoadBackups();
        }

        using var child = ImRaii.Child("Backup");
        if (!child.Success)
        {
            return;
        }

        if (this.HasDeleteFailed)
        {
            PanelText.Colored(ImGuiColors.DalamudRed, Language.BackupErrorMessage);
        }

        if (this.HasBackupFailed)
        {
            PanelText.Colored(ImGuiColors.DalamudRed, Language.BackupFailed);
        }

        if (this.Backups.Count == 0)
        {
            PanelText.Colored(ImGuiColors.DalamudYellow, Language.NoBackupsMessage);
        }
        else
        {
            this.DrawBackupList();
        }

        ImGuiHelpers.ScaledDummy(5f);
        if (GlassControls.Button(Language.RunBackup))
        {
            this.RunBackup();
        }

        ImGui.SameLine();
        if (GlassControls.Button(Language.RunBackupCleanup))
        {
            ServiceContext.BackupService.AutoDeleteBackups();
            this.LoadBackups();
        }

        this.DeletePrompt.Draw();
    }

    private void DrawBackupList()
    {
        var columns = Columns;
        using var table = ImRaii.Table("BackupTable", columns.Length, ImGuiTableFlags.None);
        if (!table.Success)
        {
            return;
        }

        foreach (var (heading, padding) in columns)
        {
            ImGui.TableSetupColumn($"###Backup_{heading}", ImGuiTableColumnFlags.WidthFixed, ImGui.CalcTextSize(heading).X + (padding * ImGuiHelpers.GlobalScale));
        }

        foreach (var (heading, _) in columns)
        {
            ImGui.TableNextColumn();
            PanelText.Heading(heading);
        }

        foreach (var listedBackup in this.Backups)
        {
            DrawCell(LanguageLookup.TextOf(listedBackup.BackupType.ToString()));
            DrawCell(listedBackup.DisplayName);
            DrawCell(listedBackup.Created.ToTimeAgo());
            DrawCell(FormatFileSize(listedBackup.Size));
            ImGui.TableNextColumn();
            this.DrawDeleteButton(listedBackup);
        }
    }

    private void DrawDeleteButton(Backup listed_backup)
    {
        using var backupId = ImRaii.PushId(listed_backup.Id);
        if (GlassControls.IconButton(FontAwesomeIcon.Trash, ButtonStyle.Plain, ButtonSize.Small, Language.DeleteBackup))
        {
            var question = string.Format(Language.DeleteBackupQuestion, EncounterFormat.LocalTime(listed_backup.Created));
            this.DeletePrompt.AskToDelete(question, () => this.Delete(listed_backup));
        }
    }

    private static void DrawCell(string text)
    {
        ImGui.TableNextColumn();
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(text);
    }

    private static string FormatFileSize(long byte_count)
    {
        string[] sizes = [Language.Byte, Language.Kilobyte, Language.Megabyte, Language.Gigabyte, Language.Terabyte];
        var size = (double)byte_count;
        var order = 0;
        while (size >= BytesPerKilobyte && order < sizes.Length - 1)
        {
            order++;
            size /= BytesPerKilobyte;
        }

        return $"{size:0.##} {sizes[order]}";
    }

    #endregion

    #region Actions

    private void RunBackup()
    {
        this.HasBackupFailed = !SafeAction.Run(() => ServiceContext.BackupService.RunBackup(BackupType.Manual), "Failed to back up the database.");
        this.LoadBackups();
    }

    private void Delete(Backup chosen_backup)
    {
        this.HasDeleteFailed = !ServiceContext.BackupService.DeleteBackup(chosen_backup);
        this.LoadBackups();
    }

    #endregion

    #region Loading

    private void LoadBackups()
    {
        this.Backups = BackupService.GetBackups();
        this.LoadedAt = Environment.TickCount64;
    }

    #endregion
}
