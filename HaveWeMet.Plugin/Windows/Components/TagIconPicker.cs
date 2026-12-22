using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet;

public class TagIconPicker
{
    #region Fields

    private readonly string PopupId;
    private const float CellSize = 28f;
    private const int Columns = 10;
    private const float GridHeight = 320f;
    private const float HoverAlpha = 0.25f;
    private const float CellRounding = 4f;
    private const string NoIconLabel = "No Icon";
    private const string NoIconText = "-";
    private const string EnabledIconsHeading = "Icons (enable more on the Icons page)";
    private const string JobsHeading = "Jobs";
    private const string DutiesHeading = "Duties";
    private static List<TagIconChoice>? JobChoices;
    private static List<TagIconChoice>? DutyChoices;
    private bool OpenRequested;

    #endregion

    #region Constructors

    public TagIconPicker(string popup_id)
    {
        this.PopupId = popup_id;
    }

    #endregion

    #region Methods

    public void Open()
    {
        this.OpenRequested = true;
    }

    public static bool DrawButton(string control_id, TagIconChoice icon, uint? symbol_color = null)
    {
        var buttonSize = Helper.ControlHeight;
        var min = ImGui.GetCursorScreenPos();
        var clicked = GlassControls.SquareButton(control_id, buttonSize);
        if (TagIcon.Has(icon.Type))
        {
            TagIcon.Draw(icon.Type, icon.Id, min, buttonSize, symbol_color);
        }
        else
        {
            ImGui.GetWindowDrawList().AddText(min + ((new Vector2(buttonSize, buttonSize) - ImGui.CalcTextSize(NoIconText)) / 2f), ImGui.GetColorU32(ImGuiCol.TextDisabled), NoIconText);
        }

        return clicked;
    }

    public TagIconChoice? Draw()
    {
        if (this.OpenRequested)
        {
            ImGui.OpenPopup(this.PopupId);
            this.OpenRequested = false;
        }

        using var popup = Helper.BeginCardPopup(this.PopupId);
        if (!popup.Success)
        {
            return null;
        }

        var chosen = GlassControls.Button(NoIconLabel) ? new TagIconChoice(TagIconType.None, 0) : DrawGrids();
        if (chosen != null)
        {
            ImGui.CloseCurrentPopup();
        }

        return chosen;
    }

    private static float GridWidth()
    {
        return (Columns * ((CellSize * ImGuiHelpers.GlobalScale) + ImGui.GetStyle().ItemSpacing.X)) + ImGui.GetStyle().ScrollbarSize;
    }

    private static TagIconChoice? DrawGrids()
    {
        JobChoices ??= DefaultTagCatalog.JobIcons().Select(i => new TagIconChoice(TagIconType.Game, i))
                                                   .ToList();
        DutyChoices ??= DefaultTagCatalog.DutyTypeIcons().Select(i => new TagIconChoice(TagIconType.Game, i))
                                                         .ToList();

        var gridSize = new Vector2(GridWidth(), GridHeight * ImGuiHelpers.GlobalScale);
        using var grids = ImRaii.Child("##TagIconGrids", gridSize, false, ImGuiWindowFlags.NoBackground);
        if (!grids.Success)
        {
            return null;
        }

        return DrawGrid(EnabledIconsHeading, EnabledIconChoices()) ?? DrawGrid(JobsHeading, JobChoices) ?? DrawGrid(DutiesHeading, DutyChoices);
    }

    private static List<TagIconChoice> EnabledIconChoices()
    {
        return ServiceContext.ConfigService.GetConfig().Icons
            .Select(i => new TagIconChoice(TagIconType.FontAwesome, (uint)i))
            .ToList();
    }

    private static TagIconChoice? DrawGrid(string heading, IReadOnlyList<TagIconChoice> choices)
    {
        ImGui.TextDisabled(heading);
        TagIconChoice? chosen = null;
        for (var i = 0; i < choices.Count; i++)
        {
            if (i % Columns != 0)
            {
                ImGui.SameLine();
            }

            if (DrawCell(choices[i]))
            {
                chosen = choices[i];
            }
        }

        return chosen;
    }

    private static bool DrawCell(TagIconChoice choice)
    {
        var cellSize = CellSize * ImGuiHelpers.GlobalScale;
        var min = ImGui.GetCursorScreenPos();
        var max = min + new Vector2(cellSize, cellSize);
        ImGui.Dummy(new Vector2(cellSize, cellSize));

        var isHovered = ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem) &&
                        ImGui.IsMouseHoveringRect(min, max);
        if (isHovered)
        {
            var fill = Plugin.Glass.Look.Accent.WithAlpha(HoverAlpha).ToAbgr();
            ImGui.GetWindowDrawList().AddRectFilled(min, max, fill, CellRounding * ImGuiHelpers.GlobalScale);
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }

        TagIcon.Draw(choice.Type, choice.Id, min, cellSize);
        return isHovered &&
               ImGui.IsMouseClicked(ImGuiMouseButton.Left);
    }

    #endregion
}
