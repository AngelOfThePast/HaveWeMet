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

    #region Drawing

    public static void Draw(IEnumerable<uint> class_job_ids)
    {
        var jobIdsByRole = class_job_ids.Select(JobRoleLookup.ResolveJob)
                                        .Where(j => JobRoleLookup.RoleOf(j) != null)
                                        .ToLookup(j => JobRoleLookup.RoleOf(j)!.Value);
        var columns = JobRoleLookup.DisplayOrder.Where(jobIdsByRole.Contains)
                                                .Select(r => new RoleColumn(r, CountJobs(jobIdsByRole[r])))
                                                .ToList();
        if (columns.Count == 0)
        {
            return;
        }

        PanelText.SectionBreak();
        var columnStarts = new List<float>();
        var nextStart = ImGui.GetCursorPosX();
        foreach (var column in columns)
        {
            columnStarts.Add(nextStart);
            nextStart += ColumnWidth(column) + (ColumnGap * ImGuiHelpers.GlobalScale);
        }

        for (var index = 0; index < columns.Count; index++)
        {
            MoveToColumn(index, columnStarts);
            PanelText.Heading(JobRoleLookup.NameOf(columns[index].Role));
        }

        for (var entryIndex = 0; entryIndex < columns.Max(c => c.Entries.Count); entryIndex++)
        {
            for (var index = 0; index < columns.Count; index++)
            {
                MoveToColumn(index, columnStarts);
                DrawEntryOrPlaceholder(columns[index].Entries, entryIndex);
            }
        }
    }

    private static void DrawEntryOrPlaceholder(List<JobCount> entries, int entry_index)
    {
        if (entry_index < entries.Count)
        {
            DefaultTagLabel.Job(entries[entry_index].JobId);
            ImGui.SameLine();
            DefaultTagLabel.Text(entries[entry_index].Count.ToString());
        }
        else
        {
            DefaultTagLabel.Text(string.Empty);
        }
    }

    #endregion

    #region Layout

    private static float ColumnWidth(RoleColumn column)
    {
        return column.Entries.Select(EntryWidth)
                             .Prepend(ImGui.CalcTextSize(JobRoleLookup.NameOf(column.Role)).X)
                             .Max();
    }

    private static float EntryWidth(JobCount job_count)
    {
        return DefaultTagLabel.JobWidth(job_count.JobId) + ImGui.GetStyle().ItemSpacing.X + DefaultTagLabel.TextWidth(job_count.Count.ToString());
    }

    private static void MoveToColumn(int index, List<float> column_starts)
    {
        if (index > 0)
        {
            ImGui.SameLine(column_starts[index]);
        }
    }

    #endregion

    #region Loading

    private static List<JobCount> CountJobs(IEnumerable<uint> job_ids)
    {
        return job_ids.GroupBy(j => j)
                      .Select(g => new JobCount(g.Key, g.Count()))
                      .OrderByDescending(c => c.Count)
                      .ThenBy(c => c.JobId)
                      .ToList();
    }

    public static IEnumerable<uint> JobsPerMeeting(IEnumerable<PlayerEncounterView> encounters)
    {
        return encounters.GroupBy(e => e.MeetingId)
                         .SelectMany(g => g.SelectMany(e => e.AllJobIds)
                                           .Distinct());
    }

    public static int MeetingCount(IEnumerable<PlayerEncounterView> encounters)
    {
        return encounters.Select(e => e.MeetingId)
                         .Distinct()
                         .Count();
    }

    #endregion

    #region Nested Classes

    private sealed record JobCount(uint JobId, int Count);

    private sealed record RoleColumn(JobRole Role, List<JobCount> Entries);

    #endregion
}
