using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using HaveWeMet.Domain;
using HaveWeMet.Models;

namespace HaveWeMet.Windows.Components;

public readonly record struct TagIconChoice(TagIconType Type, uint Id);

public class TagIconPicker(string popupId)
{
    private const float CellSize = 28f;
    private const int Columns = 10;
    private const float PickerHeight = 320f;
    private const float PickerPadding = 12f;
    private const float PickerChromeHeight = 70f;
    private const float HoverAlpha = 0.25f;
    private const float CellRounding = 4f;
    private const string NoIconLabel = "No Icon";
    private const string EnabledIconsHeading = "Icons (enable more on the Icons page)";
    private const string JobsHeading = "Jobs";
    private const string DutiesHeading = "Duties";

    private static List<TagIconChoice>? JobChoices;
    private static List<TagIconChoice>? DutyChoices;

    private bool OpenRequested;
    private Vector2 AnchorBottomRight;
    private float GridHeight;

    public void Open(Vector2 anchorBottomRight)
    {
        AnchorBottomRight = anchorBottomRight;
        OpenRequested = true;
    }

    public TagIconChoice? Draw(Vector2 boundsMin, Vector2 boundsMax)
    {
        if (OpenRequested)
        {
            PlacePicker(boundsMin, boundsMax);
            ImGui.OpenPopup(popupId);
            OpenRequested = false;
        }

        using var popup = Helper.BeginCardPopup(popupId);
        if (!popup.Success)
            return null;

        var chosen = Helper.GlassButton(NoIconLabel) ? new TagIconChoice(TagIconType.None, 0) : DrawGrids();
        if (chosen != null)
            ImGui.CloseCurrentPopup();

        return chosen;
    }

    private static float GridWidth() =>
        (Columns * ((CellSize * ImGuiHelpers.GlobalScale) + ImGui.GetStyle().ItemSpacing.X)) + ImGui.GetStyle().ScrollbarSize;

    private void PlacePicker(Vector2 boundsMin, Vector2 boundsMax)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var chrome = PickerChromeHeight * scale;
        GridHeight = Math.Max(CellSize * scale, Math.Min(PickerHeight * scale, boundsMax.Y - boundsMin.Y - chrome));
        var size = new Vector2(GridWidth() + (PickerPadding * 2f * scale), GridHeight + chrome);
        var x = Math.Clamp(AnchorBottomRight.X - size.X, boundsMin.X, Math.Max(boundsMin.X, boundsMax.X - size.X));
        var y = Math.Clamp(AnchorBottomRight.Y, boundsMin.Y, Math.Max(boundsMin.Y, boundsMax.Y - size.Y));
        ImGui.SetNextWindowPos(new Vector2(x, y));
    }

    private TagIconChoice? DrawGrids()
    {
        JobChoices ??= DefaultTagCatalog.JobIcons().Select(id => new TagIconChoice(TagIconType.Game, id)).ToList();
        DutyChoices ??= DefaultTagCatalog.DutyTypeIcons().Select(id => new TagIconChoice(TagIconType.Game, id)).ToList();

        using var grids = ImRaii.Child("##TagIconGrids", new Vector2(GridWidth(), GridHeight), false, ImGuiWindowFlags.NoBackground);
        if (!grids.Success)
            return null;

        return DrawGrid(EnabledIconsHeading, EnabledIconChoices()) ?? DrawGrid(JobsHeading, JobChoices) ?? DrawGrid(DutiesHeading, DutyChoices);
    }

    private static List<TagIconChoice> EnabledIconChoices() =>
        ServiceContext.ConfigService.GetConfig().Icons
            .Select(icon => new TagIconChoice(TagIconType.FontAwesome, (uint)icon))
            .ToList();

    private static TagIconChoice? DrawGrid(string heading, IReadOnlyList<TagIconChoice> choices)
    {
        ImGui.TextDisabled(heading);
        TagIconChoice? chosen = null;
        for (var i = 0; i < choices.Count; i++)
        {
            if (i % Columns != 0)
                ImGui.SameLine();

            if (DrawCell(choices[i]))
                chosen = choices[i];
        }

        return chosen;
    }

    private static bool DrawCell(TagIconChoice choice)
    {
        var size = CellSize * ImGuiHelpers.GlobalScale;
        var min = ImGui.GetCursorScreenPos();
        var max = min + new Vector2(size, size);
        ImGui.Dummy(new Vector2(size, size));

        var isHovered = ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem) && ImGui.IsMouseHoveringRect(min, max);
        if (isHovered)
        {
            var fill = Plugin.Glass.Look.Accent.WithAlpha(HoverAlpha).ToAbgr();
            ImGui.GetWindowDrawList().AddRectFilled(min, max, fill, CellRounding * ImGuiHelpers.GlobalScale);
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }

        TagIcon.Draw(choice.Type, choice.Id, min, size);
        return isHovered && ImGui.IsMouseClicked(ImGuiMouseButton.Left);
    }
}
