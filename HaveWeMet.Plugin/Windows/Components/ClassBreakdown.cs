using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace HaveWeMet;

public static class ClassBreakdown
{
    #region Fields

    private const float ColumnGap = 16f;

    #endregion

    #region Methods

    public static int MeetingCount(IEnumerable<PlayerEncounterView> encounters)
    {
        return encounters.Select(e => e.MeetingId)
                         .Distinct()
                         .Count();
    }

    public static IEnumerable<uint> JobsPerMeeting(IEnumerable<PlayerEncounterView> encounters)
    {
        return encounters.GroupBy(e => e.MeetingId)
                         .SelectMany(r => r.SelectMany(run => run.AllJobIds)
                                           .Distinct());
    }

    public static void Draw(IEnumerable<uint> class_job_ids)
    {
        var columns = BuildColumns(class_job_ids);
        if (columns.Count == 0)
        {
            return;
        }

        PanelText.SectionBreak();
        var columnStarts = ColumnStarts(columns);
        DrawHeadings(columns, columnStarts);
        DrawEntries(columns, columnStarts);
    }

    private static List<RoleColumn> BuildColumns(IEnumerable<uint> class_job_ids)
    {
        var jobIdsByRole = class_job_ids
            .Select(JobRoleData.ResolveJob)
            .Where(j => JobRoleData.RoleOf(j) != null)
            .GroupBy(j => JobRoleData.RoleOf(j)!.Value)
            .ToDictionary(g => g.Key, g => g.ToList());

        return JobRoleData.DisplayOrder
            .Where(jobIdsByRole.ContainsKey)
            .Select(r => new RoleColumn(r, CountJobs(jobIdsByRole[r])))
            .ToList();
    }

    private static List<JobCount> CountJobs(List<uint> job_ids)
    {
        return job_ids
        .GroupBy(j => j)
        .OrderByDescending(g => g.Count())
        .ThenBy(g => g.Key)
        .Select(g => new JobCount(g.Key, g.Count()))
        .ToList();
    }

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
        return column.Entries.Select(EntryWidth)
                             .Prepend(headingWidth)
                             .Max();
    }

    private static float EntryWidth(JobCount entry)
    {
        return DefaultTagLabel.JobWidth(entry.JobId) + ImGui.GetStyle().ItemSpacing.X + DefaultTagLabel.TextWidth(entry.Count.ToString());
    }

    private static void DrawHeadings(List<RoleColumn> columns, List<float> column_starts)
    {
        for (var index = 0; index < columns.Count; index++)
        {
            MoveToColumn(index, column_starts);
            PanelText.Heading(JobRoleData.NameOf(columns[index].Role));
        }
    }

    private static void DrawEntries(List<RoleColumn> columns, List<float> column_starts)
    {
        var rowCount = columns.Max(c => c.Entries.Count);
        for (var row = 0; row < rowCount; row++)
        {
            for (var index = 0; index < columns.Count; index++)
            {
                MoveToColumn(index, column_starts);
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

    private static void MoveToColumn(int index, List<float> column_starts)
    {
        if (index > 0)
        {
            ImGui.SameLine(column_starts[index]);
        }
    }

    #endregion

    #region Nested Classes

    private sealed record JobCount(uint JobId, int Count);

    private sealed record RoleColumn(JobRole Role, List<JobCount> Entries);

    #endregion
}
