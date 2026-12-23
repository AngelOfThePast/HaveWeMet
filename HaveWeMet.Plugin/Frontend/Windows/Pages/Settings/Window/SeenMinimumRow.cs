using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Glasswork;
using Glasswork.Backend;

namespace HaveWeMet;

public class SeenMinimumRow
{
    #region Fields

    private const float NumberWidth = 60f;
    private const float NameIndent = 24f;
    private const float IconShare = 0.8f;

    #endregion

    #region Properties

    private NumberBox MinimumBox { get; } = new(NumberWidth);
    private float NameHeight { get; set; }
    private float NameColumnWidth { get; set; }
    private float WidestName { get; set; }

    #endregion

    #region Drawing

    public bool Draw(string label, string control_id, ref int minimum, string help)
    {
        using var rowScope = SettingRow.Begin(label, $"###{control_id}_SeenMinimumRow", help);
        return this.MinimumBox.Draw(control_id, ref minimum, SeenMinimum.NoMinimum);
    }

    public ContentMinimum? DrawContentRows(IEnumerable<ContentMinimum> content_minimums)
    {
        ContentMinimum? changedMinimum = null;
        this.WidestName = 0f;
        foreach (var shownMinimum in content_minimums)
        {
            var minimum = shownMinimum.Minimum;
            var start = ImGui.GetCursorScreenPos();
            var rowWidth = ImGui.GetContentRegionAvail().X;
            var iconSize = ImGui.GetFrameHeight() * IconShare;
            var spacing = ImGui.GetStyle().ItemSpacing.X;
            var iconLeft = start.X + (NameIndent * ImGuiHelpers.GlobalScale);
            var nameLeft = iconLeft + iconSize + spacing;

            ImGui.SetCursorScreenPos(new Vector2(nameLeft + this.NameColumnWidth + spacing, start.Y));
            var isChanged = this.MinimumBox.Draw(shownMinimum.Category.ToString(), ref minimum, SeenMinimum.UsesDefault);
            var boxMin = ImGui.GetItemRectMin();
            var boxMax = ImGui.GetItemRectMax();
            var centerY = (boxMin.Y + boxMax.Y) / 2f;

            PickedIcon.Draw(shownMinimum.Icon.Type, shownMinimum.Icon.Id, new Vector2(iconLeft, centerY - (iconSize / 2f)), iconSize, ImGui.GetColorU32(ImGuiCol.Text));

            var nameHeight = this.NameHeight > 0f ? this.NameHeight : ImGui.GetTextLineHeight();
            ImGui.SetCursorScreenPos(new Vector2(nameLeft, centerY - (nameHeight / 2f)));
            Gw.Text(shownMinimum.Name, TextRole.Body, null);
            var nameSize = ImGui.GetItemRectSize();
            this.NameHeight = nameSize.Y;
            this.WidestName = Math.Max(this.WidestName, nameSize.X);

            ImGui.SetCursorScreenPos(start);
            ImGui.Dummy(new Vector2(boxMax.X - start.X, boxMax.Y - start.Y));
            var isHovered = ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(start, new Vector2(start.X + rowWidth, ImGui.GetCursorScreenPos().Y));
            Gw.TooltipFor(isHovered, Language.ContentSeenMinimumHelp);
            if (isChanged)
            {
                changedMinimum = shownMinimum with { Minimum = minimum };
            }
        }

        this.NameColumnWidth = this.WidestName;
        return changedMinimum;
    }

    #endregion

    #region Nested Classes

    public readonly record struct ContentMinimum(DutyCategory Category, string Name, TagIconChoice Icon, int Minimum);

    #endregion
}
