using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet;

public static class DefaultTagLabel
{
    #region Fields

    public const int ClassPillsPerRow = 4;

    #endregion

    #region Properties

    public static float RowHeight => Pill.Height;

    #endregion

    #region Drawing

    public static void DutyHeading(uint territory_id, string fallback_name)
    {
        CenteredHeading(VisibleTag(TagType.Duty, territory_id), fallback_name, DeepDungeonSets.RunName(territory_id));
    }

    public static void AreaHeading(uint territory_id, string label) => CenteredHeading(VisibleTag(TagType.Area, territory_id), label, label);

    public static void MapHeading(uint territory_id, string map_name, bool is_ranked)
    {
        var label = MapLabel(territory_id, map_name, is_ranked);
        CenteredHeading(VisibleTag(TagType.Duty, territory_id), label, label);
    }

    public static void PvpModeHeading(uint territory_id, string mode_name) => CenteredHeading(VisibleTag(TagType.Duty, territory_id), mode_name, mode_name);

    public static void EventHeading(EncounterEvent encounter_event, string fallback_name) => CenteredHeading(EventTag(encounter_event), fallback_name);

    public static void Heading(TagType type, uint game_id, string fallback_name) => CenteredHeading(VisibleTag(type, game_id), fallback_name);

    public static void TagHeading(Tag shown_tag) => CenteredHeading(shown_tag, shown_tag.Name);

    private static void CenteredHeading(Tag? shown_tag, string fallback_name, string? label = null)
    {
        var heading = label ?? fallback_name;
        var headingWidth = shown_tag == null ? PanelText.HeadingWidth(heading) : TagPill.Width(shown_tag, PillSize.Heading, label);
        CenterHeading(headingWidth);
        if (shown_tag == null)
        {
            PanelText.Heading(heading);
        }
        else
        {
            TagPill.DrawStatic(shown_tag, PillSize.Heading, label);
        }
    }

    public static void Duty(uint territory_id, string fallback_name)
    {
        Draw(VisibleTag(TagType.Duty, territory_id), fallback_name, DeepDungeonSets.RunName(territory_id));
    }

    public static bool ClickableDuty(string control_id, uint territory_id, string fallback_name, string prefix)
    {
        var dutyTag = VisibleTag(TagType.Duty, territory_id);
        return dutyTag == null
            ? GlassControls.Button($"{prefix}{fallback_name}")
            : TagPill.DrawClickable(control_id, dutyTag, $"{prefix}{DeepDungeonSets.RunName(territory_id) ?? dutyTag.Name}");
    }

    public static void Area(uint territory_id, string label) => Draw(VisibleTag(TagType.Area, territory_id), label, label);

    public static bool ClickableArea(string control_id, uint territory_id, string label, string tooltip)
    {
        var areaTag = VisibleTag(TagType.Area, territory_id);
        return areaTag == null ? GlassControls.Button(label) : Pill.DrawClickable(control_id, label, PillStyle.FromUiColor(areaTag.Color), tooltip, TagPill.Icon(areaTag));
    }

    public static void Map(uint territory_id, string map_name, bool is_ranked)
    {
        var label = MapLabel(territory_id, map_name, is_ranked);
        Draw(VisibleTag(TagType.Duty, territory_id), label, label);
    }

    public static void PvpMode(uint territory_id, string mode_name) => Draw(VisibleTag(TagType.Duty, territory_id), mode_name, mode_name);

    public static void Event(EncounterEvent encounter_event, string fallback_name) => Draw(EventTag(encounter_event), fallback_name);

    public static void Default(TagType type, uint game_id, string fallback_name) => Draw(VisibleTag(type, game_id), fallback_name);

    public static void YourJobs(IReadOnlyList<uint> job_ids, IReadOnlyList<JobPair> job_pairs)
    {
        var pillCount = ClassPillCount(job_ids, job_pairs);
        if (pillCount > 0)
        {
            PanelText.LabelCenteredOn(PanelLabels.YourJobs(pillCount), RowHeight);
            Classes(job_ids, job_pairs);
        }
    }

    public static void Classes(IReadOnlyList<uint> job_ids, IReadOnlyList<JobPair> job_pairs)
    {
        var start = ImGui.GetCursorPos();
        for (var index = 0; index < job_pairs.Count; index++)
        {
            MoveToClassPill(index, start);
            JobPairPill(job_pairs[index]);
        }

        var unpairedJobs = UnpairedJobs(job_ids, job_pairs).ToList();
        for (var index = 0; index < unpairedJobs.Count; index++)
        {
            MoveToClassPill(job_pairs.Count + index, start);
            Job(unpairedJobs[index]);
        }
    }

    private static IEnumerable<uint> UnpairedJobs(IReadOnlyList<uint> job_ids, IReadOnlyList<JobPair> job_pairs)
    {
        return job_ids.Where(j => job_pairs.All(p => p.JobId != j));
    }

    private static void JobPairPill(JobPair pair)
    {
        var jobTag = VisibleTag(TagType.Job, pair.JobId);
        var phantomTag = VisibleTag(TagType.PhantomJob, pair.PhantomJobId);
        if (jobTag != null && phantomTag != null)
        {
            TagPill.DrawPair(jobTag, phantomTag);
        }
        else if (jobTag == null && phantomTag != null)
        {
            Draw(phantomTag, PhantomJobs.Code(pair.PhantomJobId));
        }
        else
        {
            Job(pair.JobId);
        }
    }

    public static void Jobs(IReadOnlyList<uint> job_ids)
    {
        var top = ImGui.GetCursorPosY();
        for (var index = 0; index < job_ids.Count; index++)
        {
            if (index > 0)
            {
                ImGui.SameLine();
                ImGui.SetCursorPosY(top);
            }

            Job(job_ids[index]);
        }
    }

    public static void Job(uint job_id) => Draw(VisibleTag(TagType.Job, job_id), JobRoleLookup.CodeOf(job_id));

    public static void YourMarkers(IReadOnlyList<uint> marker_ids)
    {
        var markerCount = VisibleMarkers(marker_ids).Count();
        if (markerCount > 0)
        {
            PanelText.LabelCenteredOn(PanelLabels.YourMarkers(markerCount), RowHeight);
            Markers(marker_ids);
        }
    }

    public static void Markers(IReadOnlyList<uint> marker_ids, IReadOnlyList<uint>? job_ids = null)
    {
        var jobId = job_ids?.LastOrDefault() ?? 0;
        var top = ImGui.GetCursorPosY();
        var markerTags = VisibleMarkers(marker_ids).ToList();
        for (var index = 0; index < markerTags.Count; index++)
        {
            if (index > 0)
            {
                ImGui.SameLine();
                ImGui.SetCursorPosY(top);
            }

            TagPill.DrawStatic(InClassColor(markerTags[index], jobId)!);
        }
    }

    public static void Marker(uint marker_id, uint job_id = 0) => Draw(InClassColor(VisibleTag(TagType.Marker, marker_id), job_id), string.Empty);

    private static Tag? InClassColor(Tag? marker_tag, uint job_id)
    {
        var jobTag = marker_tag?.GameId == (uint)EncounterMarker.StarPlayer ? ServiceContext.TagService.GetDefaultTag(TagType.Job, job_id) : null;
        if (marker_tag == null || jobTag == null)
        {
            return marker_tag;
        }

        var colored = marker_tag.Clone();
        var role = JobRoleLookup.RoleOf(job_id);
        colored.Color = jobTag.Color;
        if (role != null)
        {
            colored.Description = string.Format(Language.StarPlayerRole, marker_tag.Description, JobRoleLookup.NameOf(role.Value)).Trim();
        }

        return colored;
    }

    private static void Draw(Tag? shown_tag, string fallback, string? label = null)
    {
        if (shown_tag == null)
        {
            Text(label ?? fallback);
        }
        else
        {
            TagPill.DrawStatic(shown_tag, PillSize.Normal, label);
        }
    }

    public static bool ClickableRow(string control_id, bool is_selected = false)
    {
        var rowStartX = ImGui.GetCursorPosX();
        var isClicked = ImGui.Selectable(control_id, is_selected, ImGuiSelectableFlags.None, new Vector2(0, RowHeight));
        ImGui.SameLine(rowStartX);
        return isClicked;
    }

    public static void TextCenteredUnder(string heading, string text)
    {
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + ((PanelText.HeadingWidth(heading) - TextWidth(text)) / 2f));
        Text(text);
    }

    public static void Text(string text, Vector4? color = null) => Text(text, color, RowHeight);

    public static void Text(string text, Vector4? color, float row_height)
    {
        using var font = Plugin.Fonts.RowText.Push();
        DrawAt(text, color, TextCentering.TopForCentredCapitals(row_height), row_height);
    }

    public static void Icon(string icon_text, Vector4 color)
    {
        using var font = ImRaii.PushFont(UiBuilder.IconFont);
        DrawAt(icon_text, color, (RowHeight - ImGui.CalcTextSize(icon_text).Y) / 2f, RowHeight);
    }

    private static void DrawAt(string text, Vector4? color, float top, float row_height)
    {
        var min = ImGui.GetCursorScreenPos();
        var textColor = color == null ? ImGui.GetColorU32(ImGuiCol.Text) : ImGui.GetColorU32(color.Value);
        ImGui.GetWindowDrawList().AddText(min + new Vector2(0, top), textColor, text);
        ImGui.Dummy(new Vector2(ImGui.CalcTextSize(text).X, row_height));
    }

    #endregion

    #region Layout

    public static void CenterHeading(float heading_width)
    {
        var left = ImGui.GetCursorPosX();
        var centered = left + Math.Max(0f, (ScrollCanvas.VisibleWidth() - left - heading_width) / 2f);
        ImGui.SetCursorPosX(ScrollCanvas.StickyLeft(centered, heading_width));
        ScrollCanvas.RequireFrom(left, heading_width);
    }

    private static void MoveToClassPill(int pill_index, Vector2 start)
    {
        var top = start.Y + (RowsHeight((pill_index / ClassPillsPerRow) + 1) - RowHeight);
        var isFirstInRow = pill_index % ClassPillsPerRow == 0;
        if (isFirstInRow && pill_index > 0)
        {
            ImGui.SetCursorPos(new Vector2(start.X, top));
        }
        else if (!isFirstInRow)
        {
            ImGui.SameLine();
            ImGui.SetCursorPosY(top);
        }
    }

    public static float RowsHeight(int row_count)
    {
        return (RowHeight * row_count) + (ImGui.GetStyle().ItemSpacing.Y * (row_count - 1));
    }

    public static float DutyWidth(uint territory_id, string fallback_name)
    {
        var dutyTag = VisibleTag(TagType.Duty, territory_id);
        var runName = DeepDungeonSets.RunName(territory_id);
        return runName == null ? Width(dutyTag, fallback_name) : LabelledWidth(dutyTag, runName);
    }

    public static float AreaWidth(uint territory_id, string label) => LabelledWidth(VisibleTag(TagType.Area, territory_id), label);

    public static float MapWidth(uint territory_id, string map_name, bool is_ranked)
    {
        return LabelledWidth(VisibleTag(TagType.Duty, territory_id), MapLabel(territory_id, map_name, is_ranked));
    }

    public static float EventWidth(EncounterEvent encounter_event, string fallback_name) => Width(EventTag(encounter_event), fallback_name);

    public static float JobsWidth(IReadOnlyList<uint> job_ids)
    {
        return job_ids.Sum(JobWidth) + (ImGui.GetStyle().ItemSpacing.X * Math.Max(job_ids.Count - 1, 0));
    }

    public static float JobWidth(uint job_id) => Width(VisibleTag(TagType.Job, job_id), JobRoleLookup.CodeOf(job_id));

    public static float MarkerWidth(uint marker_id) => Width(VisibleTag(TagType.Marker, marker_id), string.Empty);

    private static float LabelledWidth(Tag? shown_tag, string label)
    {
        return shown_tag == null ? TextWidth(label) : TagPill.Width(shown_tag, PillSize.Normal, label);
    }

    private static float Width(Tag? shown_tag, string fallback)
    {
        return shown_tag == null ? TextWidth(fallback) : TagPill.Width(shown_tag);
    }

    public static float TextWidth(string text)
    {
        using var font = Plugin.Fonts.RowText.Push();
        return ImGui.CalcTextSize(text).X;
    }

    #endregion

    #region Answers

    public static bool HasVisibleMarkers(IReadOnlyList<uint> marker_ids) => VisibleMarkers(marker_ids).Any();

    public static int ClassRowCount(IReadOnlyList<uint> job_ids, IReadOnlyList<JobPair> job_pairs)
    {
        return Math.Max(1, (ClassPillCount(job_ids, job_pairs) + ClassPillsPerRow - 1) / ClassPillsPerRow);
    }

    public static int ClassPillCount(IReadOnlyList<uint> job_ids, IReadOnlyList<JobPair> job_pairs)
    {
        return job_pairs.Count + UnpairedJobs(job_ids, job_pairs).Count();
    }

    #endregion

    #region Helpers

    private static IEnumerable<Tag> VisibleMarkers(IReadOnlyList<uint> marker_ids)
    {
        return marker_ids.Select(m => VisibleTag(TagType.Marker, m))
                         .OfType<Tag>();
    }

    private static Tag? EventTag(EncounterEvent encounter_event)
    {
        var eventTagType = FieldOpEvents.TagTypeOf(encounter_event.Type);
        return eventTagType == null ? null : VisibleTag(eventTagType.Value, encounter_event.GameId);
    }

    private static string MapLabel(uint territory_id, string map_name, bool is_ranked)
    {
        return PvpModes.WithRanked(VisibleTag(TagType.Duty, territory_id)?.Name ?? map_name, is_ranked);
    }

    public static Tag? VisibleTag(TagType type, uint game_id)
    {
        var foundTag = ServiceContext.TagService.GetDefaultTag(type, game_id);
        return foundTag == null || foundTag.IsHidden ? null : foundTag;
    }

    #endregion
}
