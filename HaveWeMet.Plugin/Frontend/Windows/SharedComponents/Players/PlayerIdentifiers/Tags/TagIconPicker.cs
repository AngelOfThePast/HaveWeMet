using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet;

public class TagIconPicker
{
    #region Fields

    private const float CellSize = 28f;
    private const int Columns = 10;
    private const float GridHeight = 320f;
    private const float HoverAlpha = 0.25f;
    private const float CellRounding = 4f;
    private const string EmptyIcon = "-";

    #endregion

    #region Properties

    private string PopupId { get; }

    private static List<TagIconChoice> JobChoices { get; } = DefaultTagCatalog.JobIcons().Select(i => new TagIconChoice(TagIconType.Game, i))
                                                                                         .ToList();

    private static List<TagIconChoice> DutyChoices { get; } = DefaultTagCatalog.DutyTypeIcons().Select(i => new TagIconChoice(TagIconType.Game, i))
                                                                                               .ToList();

    private bool OpenRequested { get; set; }

    #endregion

    #region Constructors

    public TagIconPicker(string popup_id)
    {
        this.PopupId = popup_id;
    }

    #endregion

    #region Drawing

    public static bool DrawButton(string control_id, TagIconChoice icon, uint? symbol_color = null)
    {
        var buttonSize = GlassControls.Height;
        var min = ImGui.GetCursorScreenPos();
        var isClicked = GlassControls.SquareButton(control_id, buttonSize);
        if (PickedIcon.Has(icon.Type))
        {
            PickedIcon.Draw(icon.Type, icon.Id, min, buttonSize, symbol_color);
        }
        else
        {
            ImGui.GetWindowDrawList().AddText(min + ((new Vector2(buttonSize, buttonSize) - ImGui.CalcTextSize(EmptyIcon)) / 2f), ImGui.GetColorU32(ImGuiCol.TextDisabled), EmptyIcon);
        }

        return isClicked;
    }

    public TagIconChoice? Draw()
    {
        if (this.OpenRequested)
        {
            ImGui.OpenPopup(this.PopupId);
            this.OpenRequested = false;
        }

        using var popup = CardPopup.Begin(this.PopupId);
        if (!popup.Success)
        {
            return null;
        }

        var chosen = GlassControls.Button(Language.NoIcon) ? new TagIconChoice(TagIconType.None, 0) : DrawGrids();
        if (chosen != null)
        {
            ImGui.CloseCurrentPopup();
        }

        return chosen;
    }

    private static TagIconChoice? DrawGrids()
    {
        var gridSize = new Vector2(GridWidth(), GridHeight * ImGuiHelpers.GlobalScale);
        using var grids = ImRaii.Child("##TagIconGrids", gridSize, false, ImGuiWindowFlags.NoBackground);
        if (!grids.Success)
        {
            return null;
        }

        return DrawGrid(Language.EnabledIcons, EnabledIconChoices()) ?? DrawGrid(Language.Jobs, JobChoices) ?? DrawGrid(Language.Duties, DutyChoices);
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
        var isHovered = ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem) && ImGui.IsMouseHoveringRect(min, max);
        if (isHovered)
        {
            var fill = Plugin.Glass.Look.Accent.WithAlpha(HoverAlpha).ToAbgr();
            ImGui.GetWindowDrawList().AddRectFilled(min, max, fill, CellRounding * ImGuiHelpers.GlobalScale);
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }

        PickedIcon.Draw(choice.Type, choice.Id, min, cellSize);
        return isHovered && ImGui.IsMouseClicked(ImGuiMouseButton.Left);
    }

    #endregion

    #region Layout

    private static float GridWidth()
    {
        return (Columns * ((CellSize * ImGuiHelpers.GlobalScale) + ImGui.GetStyle().ItemSpacing.X)) + ImGui.GetStyle().ScrollbarSize;
    }

    #endregion

    #region Actions

    public void Open() => this.OpenRequested = true;

    #endregion

    #region Loading

    private static List<TagIconChoice> EnabledIconChoices()
    {
        return ServiceContext.ConfigService.GetConfig().Icons.Select(i => new TagIconChoice(TagIconType.FontAwesome, (uint)i))
                                                             .ToList();
    }

    #endregion
}
