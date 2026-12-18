using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using HaveWeMet.Windows.ViewModels;

namespace HaveWeMet.Windows.Components;

public static class ClassBreakdown
{
    #region Fields

    private const float ColumnGap = 16f;

    #endregion

    #region Methods

    public static int MeetingCount(IEnumerable<PlayerEncounterView> encounters) =>
        encounters.Select(encounter => encounter.MeetingId).Distinct().Count();

    public static IEnumerable<uint> JobsPerMeeting(IEnumerable<PlayerEncounterView> encounters) =>
        encounters.GroupBy(encounter => encounter.MeetingId).SelectMany(runs => runs.SelectMany(run => run.AllJobIds).Distinct());

    public static void Draw(IEnumerable<uint> classJobIds)
    {
        var columns = BuildColumns(classJobIds);
        if (columns.Count == 0)
        {
            return;
        }

        PanelText.SectionBreak();
        var columnStarts = ColumnStarts(columns);
        DrawHeadings(columns, columnStarts);
        DrawEntries(columns, columnStarts);
    }

    private static List<RoleColumn> BuildColumns(IEnumerable<uint> classJobIds)
    {
        var jobIdsByRole = classJobIds
            .Select(JobRoleData.ResolveJob)
            .Where(jobId => JobRoleData.RoleOf(jobId) != null)
            .GroupBy(jobId => JobRoleData.RoleOf(jobId)!.Value)
            .ToDictionary(group => group.Key, group => group.ToList());

        return JobRoleData.DisplayOrder
            .Where(jobIdsByRole.ContainsKey)
            .Select(role => new RoleColumn(role, CountJobs(jobIdsByRole[role])))
            .ToList();
    }

    private static List<JobCount> CountJobs(List<uint> jobIds) => jobIds
        .GroupBy(jobId => jobId)
        .OrderByDescending(group => group.Count())
        .ThenBy(group => group.Key)
        .Select(group => new JobCount(group.Key, group.Count()))
        .ToList();

    private static List<float> ColumnStarts(List<RoleColumn> columns)
    {
        var lineStart = ImGui.GetCursorPosX();
        var starts = new List<float>();
        var next = lineStart;
        foreach (var column in columns)
        {
            starts.Add(next);
            next += ColumnWidth(column) + (ColumnGap * ImGuiHelpers.GlobalScale);
        }

        return starts;
    }

    private static float ColumnWidth(RoleColumn column)
    {
        var headingWidth = ImGui.CalcTextSize(JobRoleData.NameOf(column.Role)).X;
        return column.Entries.Select(EntryWidth).Prepend(headingWidth).Max();
    }

    private static float EntryWidth(JobCount entry) =>
        DefaultTagLabel.JobWidth(entry.JobId) + ImGui.GetStyle().ItemSpacing.X + DefaultTagLabel.TextWidth(entry.Count.ToString());

    private static void DrawHeadings(List<RoleColumn> columns, List<float> columnStarts)
    {
        for (var index = 0; index < columns.Count; index++)
        {
            MoveToColumn(index, columnStarts);
            PanelText.Heading(JobRoleData.NameOf(columns[index].Role));
        }
    }

    private static void DrawEntries(List<RoleColumn> columns, List<float> columnStarts)
    {
        var rowCount = columns.Max(column => column.Entries.Count);
        for (var row = 0; row < rowCount; row++)
        {
            for (var index = 0; index < columns.Count; index++)
            {
                MoveToColumn(index, columnStarts);
                DrawEntryOrPlaceholder(columns[index].Entries, row);
            }
        }
    }

    private static void DrawEntryOrPlaceholder(List<JobCount> entries, int row)
    {
        if (row >= entries.Count)
        {
            DefaultTagLabel.Text(string.Empty);
            return;
        }

        DefaultTagLabel.Job(entries[row].JobId);
        ImGui.SameLine();
        DefaultTagLabel.Text(entries[row].Count.ToString());
    }

    private static void MoveToColumn(int index, List<float> columnStarts)
    {
        if (index > 0)
        {
            ImGui.SameLine(columnStarts[index]);
        }
    }

    #endregion

    #region Nested Classes

    private sealed record JobCount(uint JobId, int Count);

    private sealed record RoleColumn(JobRole Role, List<JobCount> Entries);

    #endregion
}
