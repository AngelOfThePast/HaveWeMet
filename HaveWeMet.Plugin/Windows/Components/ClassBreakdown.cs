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
        return encounters.GroupBy(m => m.MeetingId)
                         .SelectMany(r => r.SelectMany(e => e.AllJobIds)
                                           .Distinct());
    }

    public static void Draw(IEnumerable<uint> class_job_ids)
    {
        var jobIdsByRole = class_job_ids
            .Select(JobRoleLookup.ResolveJob)
            .Where(j => JobRoleLookup.RoleOf(j) != null)
            .GroupBy(j => JobRoleLookup.RoleOf(j)!.Value)
            .ToDictionary(g => g.Key, g => g.ToList());

        var columns = JobRoleLookup.DisplayOrder
            .Where(jobIdsByRole.ContainsKey)
            .Select(r => new RoleColumn(r, CountJobs(jobIdsByRole[r])))
            .ToList();

        if (columns.Count == 0)
        {
            return;
        }

        PanelText.SectionBreak();

        var lineStart = ImGui.GetCursorPosX();
        var starts = new List<float>();
        var next = lineStart;
        foreach (var column in columns)
        {
            starts.Add(next);
            next += ColumnWidth(column) + (ColumnGap * ImGuiHelpers.GlobalScale);
        }

        var columnStarts = starts;

        for (var index = 0; index < columns.Count; index++)
        {
            MoveToColumn(index, columnStarts);
            PanelText.Heading(JobRoleLookup.NameOf(columns[index].Role));
        }

        DrawEntries(columns, columnStarts);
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

    private static float ColumnWidth(RoleColumn column)
    {
        var headingWidth = ImGui.CalcTextSize(JobRoleLookup.NameOf(column.Role)).X;
        return column.Entries.Select(EntryWidth)
                             .Prepend(headingWidth)
                             .Max();
    }

    private static float EntryWidth(JobCount job_count)
    {
        return DefaultTagLabel.JobWidth(job_count.JobId) + ImGui.GetStyle().ItemSpacing.X + DefaultTagLabel.TextWidth(job_count.Count.ToString());
    }

    private static void DrawEntries(List<RoleColumn> columns, List<float> column_starts)
    {
        var rowCount = columns.Max(c => c.Entries.Count);
        for (var rowIndex = 0; rowIndex < rowCount; rowIndex++)
        {
            for (var index = 0; index < columns.Count; index++)
            {
                MoveToColumn(index, column_starts);
                DrawEntryOrPlaceholder(columns[index].Entries, rowIndex);
            }
        }
    }

    private static void DrawEntryOrPlaceholder(List<JobCount> entries, int row_index)
    {
        if (row_index >= entries.Count)
        {
            DefaultTagLabel.Text(string.Empty);
            return;
        }

        DefaultTagLabel.Job(entries[row_index].JobId);
        ImGui.SameLine();
        DefaultTagLabel.Text(entries[row_index].Count.ToString());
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
