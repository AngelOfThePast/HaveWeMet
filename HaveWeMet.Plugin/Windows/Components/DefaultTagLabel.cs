using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using HaveWeMet.Domain;
using HaveWeMet.Models;

namespace HaveWeMet.Windows.Components;

public static class DefaultTagLabel
{
    public static float RowHeight => Pill.Height;

    public static float JobWidth(uint jobId) => Width(VisibleTag(TagType.Job, jobId), JobRoleData.CodeOf(jobId));

    public static void Job(uint jobId) => Draw(VisibleTag(TagType.Job, jobId), JobRoleData.CodeOf(jobId));

    public static void Duty(uint territoryId, string fallbackName) => Draw(VisibleTag(TagType.Duty, territoryId), fallbackName);

    public static bool HasVisibleMarkers(IReadOnlyList<uint> markerIds) => VisibleMarkers(markerIds).Any();

    public static void Markers(IReadOnlyList<uint> markerIds)
    {
        var isFirst = true;
        foreach (var tag in VisibleMarkers(markerIds))
        {
            if (!isFirst)
                ImGui.SameLine();

            TagPill.DrawStatic(tag);
            isFirst = false;
        }
    }

    private static IEnumerable<Tag> VisibleMarkers(IReadOnlyList<uint> markerIds) =>
        markerIds.Select(markerId => VisibleTag(TagType.Marker, markerId)).OfType<Tag>();

    public static void DutyHeading(uint territoryId, string fallbackName)
    {
        var tag = VisibleTag(TagType.Duty, territoryId);
        var width = tag == null ? PanelText.HeadingWidth(fallbackName) : TagPill.Width(tag, PillSize.Heading);
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + ((ImGui.GetContentRegionAvail().X - width) / 2f));

        if (tag == null)
            PanelText.Heading(fallbackName);
        else
            TagPill.DrawStatic(tag, PillSize.Heading);
    }

    public static bool Row(string id, bool isSelected = false)
    {
        var rowStartX = ImGui.GetCursorPosX();
        var clicked = ImGui.Selectable(id, isSelected, ImGuiSelectableFlags.None, new Vector2(0, RowHeight));
        ImGui.SameLine(rowStartX);
        return clicked;
    }

    public static void Text(string text, Vector4? color = null)
    {
        using var font = Plugin.Fonts.RowText.Push();
        DrawAt(text, color, TextCentering.TopForCentredCapitals(RowHeight));
    }

    public static void Icon(string iconText, Vector4 color)
    {
        using var font = ImRaii.PushFont(UiBuilder.IconFont);
        DrawAt(iconText, color, (RowHeight - ImGui.CalcTextSize(iconText).Y) / 2f);
    }

    public static float TextWidth(string text)
    {
        using var font = Plugin.Fonts.RowText.Push();
        return ImGui.CalcTextSize(text).X;
    }

    private static void DrawAt(string text, Vector4? color, float top)
    {
        var min = ImGui.GetCursorScreenPos();
        var textColor = color.HasValue ? ImGui.GetColorU32(color.Value) : ImGui.GetColorU32(ImGuiCol.Text);
        ImGui.GetWindowDrawList().AddText(min + new Vector2(0, top), textColor, text);
        ImGui.Dummy(new Vector2(ImGui.CalcTextSize(text).X, RowHeight));
    }

    private static Tag? VisibleTag(TagType type, uint gameId)
    {
        var tag = ServiceContext.TagService.GetDefaultTag(type, gameId);
        return tag is { IsHidden: false } ? tag : null;
    }

    private static float Width(Tag? tag, string fallback) =>
        tag == null ? TextWidth(fallback) : TagPill.Width(tag);

    private static void Draw(Tag? tag, string fallback)
    {
        if (tag == null)
            Text(fallback);
        else
            TagPill.DrawStatic(tag);
    }
}
