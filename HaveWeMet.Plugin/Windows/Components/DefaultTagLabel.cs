using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using Glasswork;
using HaveWeMet.Domain;
using HaveWeMet.Models;

namespace HaveWeMet.Windows.Components;

public static class DefaultTagLabel
{
    #region Fields

    private const string GivenWhileRoleFormat = "{0} Given to them while they were a {1}.";
    public const int ClassPillsPerRow = 4;

    #endregion

    #region Properties

    public static float RowHeight => Pill.Height;

    #endregion

    #region Methods

    public static float JobWidth(uint jobId) => Width(VisibleTag(TagType.Job, jobId), JobRoleData.CodeOf(jobId));

    public static void Job(uint jobId) => Draw(VisibleTag(TagType.Job, jobId), JobRoleData.CodeOf(jobId));

    public static void YourJobs(IReadOnlyList<uint> jobIds, IReadOnlyList<JobPair> jobPairs)
    {
        var pillCount = ClassPillCount(jobIds, jobPairs);
        if (pillCount == 0)
        {
            return;
        }

        PanelText.LabelCenteredOn(PanelLabels.YourJobs(pillCount), RowHeight);
        Classes(jobIds, jobPairs);
    }

    public static int ClassRowCount(IReadOnlyList<uint> jobIds, IReadOnlyList<JobPair> jobPairs) =>
        Math.Max(1, (ClassPillCount(jobIds, jobPairs) + ClassPillsPerRow - 1) / ClassPillsPerRow);

    public static float RowsHeight(int rowCount) =>
        (RowHeight * rowCount) + (ImGui.GetStyle().ItemSpacing.Y * (rowCount - 1));

    public static int ClassPillCount(IReadOnlyList<uint> jobIds, IReadOnlyList<JobPair> jobPairs) =>
        jobPairs.Count + UnpairedJobs(jobIds, jobPairs).Count();

    public static void Classes(IReadOnlyList<uint> jobIds, IReadOnlyList<JobPair> jobPairs)
    {
        var pills = jobPairs.Select(pair => (Action)(() => JobPairPill(pair)))
            .Concat(UnpairedJobs(jobIds, jobPairs).Select(jobId => (Action)(() => Job(jobId))))
            .ToList();
        var startX = ImGui.GetCursorPosX();
        var firstTop = ImGui.GetCursorPosY();
        for (var index = 0; index < pills.Count; index++)
        {
            var top = firstTop + (RowsHeight(index / ClassPillsPerRow + 1) - RowHeight);
            if (index % ClassPillsPerRow == 0 && index > 0)
            {
                ImGui.SetCursorPos(new Vector2(startX, top));
            }
            else if (index > 0)
            {
                ImGui.SameLine();
                ImGui.SetCursorPosY(top);
            }

            pills[index]();
        }
    }

    private static IEnumerable<uint> UnpairedJobs(IReadOnlyList<uint> jobIds, IReadOnlyList<JobPair> jobPairs) =>
        jobIds.Where(jobId => jobPairs.All(pair => pair.JobId != jobId));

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

    public static void Jobs(IReadOnlyList<uint> jobIds)
    {
        var top = ImGui.GetCursorPosY();
        for (var index = 0; index < jobIds.Count; index++)
        {
            if (index > 0)
            {
                ImGui.SameLine();
                ImGui.SetCursorPosY(top);
            }

            Job(jobIds[index]);
        }
    }

    public static float JobsWidth(IReadOnlyList<uint> jobIds) =>
        jobIds.Sum(JobWidth) + (ImGui.GetStyle().ItemSpacing.X * Math.Max(jobIds.Count - 1, 0));

    public static float DutyWidth(uint territoryId, string fallbackName) => DeepDungeonSets.RunName(territoryId) is { } runName
        ? LabelledWidth(VisibleTag(TagType.Duty, territoryId), runName)
        : Width(VisibleTag(TagType.Duty, territoryId), fallbackName);

    public static void Area(uint territoryId, string label) => Draw(VisibleTag(TagType.Area, territoryId), label, label);

    public static bool ClickableArea(string id, uint territoryId, string label, string tooltip)
    {
        if (VisibleTag(TagType.Area, territoryId) is not { } tag)
        {
            return GlassControls.Button(label);
        }

        return Pill.DrawClickable(id, label, PillStyle.FromUiColor(tag.Color), tooltip, TagPill.Icon(tag));
    }

    public static float AreaWidth(uint territoryId, string label) => LabelledWidth(VisibleTag(TagType.Area, territoryId), label);

    public static void AreaHeading(uint territoryId, string label) => CenteredHeading(VisibleTag(TagType.Area, territoryId), label, label);

    public static void Duty(uint territoryId, string fallbackName) => Draw(VisibleTag(TagType.Duty, territoryId), fallbackName, DeepDungeonSets.RunName(territoryId));

    public static bool HasVisibleMarkers(IReadOnlyList<uint> markerIds) => VisibleMarkers(markerIds).Any();

    public static float MarkerWidth(uint markerId) => Width(VisibleTag(TagType.Marker, markerId), string.Empty);

    public static void Marker(uint markerId, uint jobId = 0) => Draw(InClassColor(VisibleTag(TagType.Marker, markerId), jobId), string.Empty);

    public static void YourMarkers(IReadOnlyList<uint> markerIds)
    {
        var markerCount = VisibleMarkers(markerIds).Count();
        if (markerCount == 0)
        {
            return;
        }

        PanelText.LabelCenteredOn(PanelLabels.YourMarkers(markerCount), RowHeight);
        Markers(markerIds);
    }

    public static void Markers(IReadOnlyList<uint> markerIds, IReadOnlyList<uint>? jobIds = null)
    {
        var jobId = jobIds?.LastOrDefault() ?? 0;
        var top = ImGui.GetCursorPosY();
        var isFirst = true;
        foreach (var tag in VisibleMarkers(markerIds))
        {
            if (!isFirst)
            {
                ImGui.SameLine();
                ImGui.SetCursorPosY(top);
            }

            TagPill.DrawStatic(InClassColor(tag, jobId)!);
            isFirst = false;
        }
    }

    private static Tag? InClassColor(Tag? tag, uint jobId)
    {
        if (tag is not { GameId: (uint)EncounterMarker.StarPlayer } || ServiceContext.TagService.GetDefaultTag(TagType.Job, jobId) is not { } jobTag)
        {
            return tag;
        }

        var colored = tag.Clone();
        colored.Color = jobTag.Color;
        if (JobRoleData.RoleOf(jobId) is { } role)
        {
            colored.Description = string.Format(GivenWhileRoleFormat, tag.Description, JobRoleData.NameOf(role)).Trim();
        }

        return colored;
    }

    private static IEnumerable<Tag> VisibleMarkers(IReadOnlyList<uint> markerIds) =>
        markerIds.Select(markerId => VisibleTag(TagType.Marker, markerId)).OfType<Tag>();

    public static void Default(TagType type, uint gameId, string fallbackName) => Draw(VisibleTag(type, gameId), fallbackName);

    public static float MapWidth(uint territoryId, string mapName, bool isRanked) => LabelledWidth(VisibleTag(TagType.Duty, territoryId), MapLabel(territoryId, mapName, isRanked));

    public static void Map(uint territoryId, string mapName, bool isRanked)
    {
        var label = MapLabel(territoryId, mapName, isRanked);
        Draw(VisibleTag(TagType.Duty, territoryId), label, label);
    }

    public static void MapHeading(uint territoryId, string mapName, bool isRanked)
    {
        var label = MapLabel(territoryId, mapName, isRanked);
        CenteredHeading(VisibleTag(TagType.Duty, territoryId), label, label);
    }

    private static string MapLabel(uint territoryId, string mapName, bool isRanked) =>
        PvpModes.WithRanked(VisibleTag(TagType.Duty, territoryId)?.Name ?? mapName, isRanked);

    public static void PvpMode(uint territoryId, string modeName) => Draw(VisibleTag(TagType.Duty, territoryId), modeName, modeName);

    public static void PvpModeHeading(uint territoryId, string modeName) => CenteredHeading(VisibleTag(TagType.Duty, territoryId), modeName, modeName);

    public static void DutyHeading(uint territoryId, string fallbackName) => CenteredHeading(VisibleTag(TagType.Duty, territoryId), fallbackName, DeepDungeonSets.RunName(territoryId));

    public static float EventWidth(EncounterEvent encounterEvent, string fallbackName) =>
        FieldOpEvents.TagTypeOf(encounterEvent.Type) is { } tagType ? Width(VisibleTag(tagType, encounterEvent.GameId), fallbackName) : TextWidth(fallbackName);

    public static void Event(EncounterEvent encounterEvent, string fallbackName)
    {
        if (FieldOpEvents.TagTypeOf(encounterEvent.Type) is { } tagType)
        {
            Default(tagType, encounterEvent.GameId, fallbackName);
        }
        else
        {
            Text(fallbackName);
        }
    }

    public static void EventHeading(EncounterEvent encounterEvent, string fallbackName)
    {
        var tag = FieldOpEvents.TagTypeOf(encounterEvent.Type) is { } tagType ? VisibleTag(tagType, encounterEvent.GameId) : null;
        CenteredHeading(tag, fallbackName);
    }

    public static bool ClickableDuty(string id, uint territoryId, string fallbackName, string prefix)
    {
        var tag = VisibleTag(TagType.Duty, territoryId);
        return tag == null ? GlassControls.Button($"{prefix}{fallbackName}") : TagPill.DrawClickable(id, tag, $"{prefix}{DeepDungeonSets.RunName(territoryId) ?? tag.Name}");
    }

    public static void Heading(TagType type, uint gameId, string fallbackName) => CenteredHeading(VisibleTag(type, gameId), fallbackName);

    public static void TagHeading(Tag tag) => CenteredHeading(tag, tag.Name);

    private static void CenteredHeading(Tag? tag, string fallbackName, string? label = null)
    {
        var heading = label ?? fallbackName;
        var width = tag == null ? PanelText.HeadingWidth(heading) : TagPill.Width(tag, PillSize.Heading, label);
        CenterHeading(width);

        if (tag == null)
        {
            PanelText.Heading(heading);
        }
        else
        {
            TagPill.DrawStatic(tag, PillSize.Heading, label);
        }
    }

    public static void CenterHeading(float width)
    {
        var left = ImGui.GetCursorPosX();
        var centered = left + Math.Max(0f, (ScrollCanvas.VisibleWidth() - left - width) / 2f);
        ImGui.SetCursorPosX(ScrollCanvas.StickyLeft(centered, width));
        ScrollCanvas.RequireFrom(left, width);
    }

    public static bool Row(string id, bool isSelected = false)
    {
        var rowStartX = ImGui.GetCursorPosX();
        var clicked = ImGui.Selectable(id, isSelected, ImGuiSelectableFlags.None, new Vector2(0, RowHeight));
        ImGui.SameLine(rowStartX);
        return clicked;
    }

    public static void Text(string text, Vector4? color = null) => Text(text, color, RowHeight);

    public static void Text(string text, Vector4? color, float rowHeight)
    {
        using var font = Plugin.Fonts.RowText.Push();
        DrawAt(text, color, TextCentering.TopForCentredCapitals(rowHeight), rowHeight);
    }

    public static void Icon(string iconText, Vector4 color)
    {
        using var font = ImRaii.PushFont(UiBuilder.IconFont);
        DrawAt(iconText, color, (RowHeight - ImGui.CalcTextSize(iconText).Y) / 2f, RowHeight);
    }

    public static void TextCenteredUnder(string heading, string text)
    {
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + ((PanelText.HeadingWidth(heading) - TextWidth(text)) / 2f));
        Text(text);
    }

    public static float TextWidth(string text)
    {
        using var font = Plugin.Fonts.RowText.Push();
        return ImGui.CalcTextSize(text).X;
    }

    private static void DrawAt(string text, Vector4? color, float top, float rowHeight)
    {
        var min = ImGui.GetCursorScreenPos();
        var textColor = color.HasValue ? ImGui.GetColorU32(color.Value) : ImGui.GetColorU32(ImGuiCol.Text);
        ImGui.GetWindowDrawList().AddText(min + new Vector2(0, top), textColor, text);
        ImGui.Dummy(new Vector2(ImGui.CalcTextSize(text).X, rowHeight));
    }

    private static Tag? VisibleTag(TagType type, uint gameId)
    {
        var tag = ServiceContext.TagService.GetDefaultTag(type, gameId);
        return tag is { IsHidden: false } ? tag : null;
    }

    private static float LabelledWidth(Tag? tag, string label) =>
        tag == null ? TextWidth(label) : TagPill.Width(tag, PillSize.Normal, label);

    private static float Width(Tag? tag, string fallback) =>
        tag == null ? TextWidth(fallback) : TagPill.Width(tag);

    private static void Draw(Tag? tag, string fallback, string? label = null)
    {
        if (tag == null)
        {
            Text(label ?? fallback);
        }
        else
        {
            TagPill.DrawStatic(tag, PillSize.Normal, label);
        }
    }

    #endregion
}
