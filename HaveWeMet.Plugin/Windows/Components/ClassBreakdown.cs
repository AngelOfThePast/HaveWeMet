using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace HaveWeMet.Windows.Components;

public static class ClassBreakdown
{
    private const float ColumnWidth = 95f;

    private sealed record RoleColumn(JobRole Role, List<string> Entries);

    public static void Draw(IEnumerable<uint> classJobIds)
    {
        var columns = BuildColumns(classJobIds);
        if (columns.Count == 0)
            return;

        PanelText.SectionBreak();
        DrawHeadings(columns);
        DrawEntries(columns);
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
            .Select(role => new RoleColumn(role, FormatEntries(jobIdsByRole[role])))
            .ToList();
    }

    private static List<string> FormatEntries(List<uint> jobIds) => jobIds
        .GroupBy(jobId => jobId)
        .OrderByDescending(group => group.Count())
        .ThenBy(group => group.Key)
        .Select(group => $"{JobRoleData.CodeOf(group.Key)}  {group.Count()}")
        .ToList();

    private static void DrawHeadings(List<RoleColumn> columns)
    {
        for (var index = 0; index < columns.Count; index++)
        {
            MoveToColumn(index);
            PanelText.Heading(JobRoleData.NameOf(columns[index].Role));
        }
    }

    private static void DrawEntries(List<RoleColumn> columns)
    {
        var rowCount = columns.Max(column => column.Entries.Count);
        for (var row = 0; row < rowCount; row++)
        {
            for (var index = 0; index < columns.Count; index++)
            {
                MoveToColumn(index);
                DrawEntryOrPlaceholder(columns[index].Entries, row);
            }
        }
    }

    private static void DrawEntryOrPlaceholder(List<string> entries, int row) =>
        ImGui.TextUnformatted(row < entries.Count ? entries[row] : string.Empty);

    private static void MoveToColumn(int index)
    {
        if (index > 0)
            ImGuiHelpers.ScaledRelativeSameLine(index * ColumnWidth);
    }
}
