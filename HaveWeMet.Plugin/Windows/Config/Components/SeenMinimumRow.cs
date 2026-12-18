using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Glasswork;
using Glasswork.Backend;

namespace HaveWeMet;

public class SeenMinimumRow
{
    #region Fields

    private const int MaxDigits = 4;
    private const float NumberWidth = 60f;
    private const float NameIndent = 24f;
    private const float IconShare = 0.8f;
    private const string ContentRowHelp = "0 uses the default above. 1 shows everyone you have seen in this content. Anything higher is how many times you need to have seen someone in this content.";
    private readonly Dictionary<string, string> TypedNumbers = [];
    private float NameHeight;
    private float NameColumnWidth;
    private float WidestName;

    #endregion

    #region Methods

    public bool Draw(string label, string id, ref int minimum, string help)
    {
        using var row = Helper.BeginSettingRow(label, $"###{id}_SeenMinimumRow", help);
        return this.DrawNumber(id, ref minimum, PlayerListHiding.NoMinimum);
    }

    public void DrawContentRows(IEnumerable<ContentRow> rows, Func<DutyCategory, int> minimum_of, Action<DutyCategory, int> apply)
    {
        this.WidestName = 0f;
        foreach (var row in rows)
        {
            var minimum = minimum_of(row.Category);
            if (this.DrawContentRow(row, ref minimum))
            {
                apply(row.Category, minimum);
            }
        }

        this.NameColumnWidth = this.WidestName;
    }

    private bool DrawContentRow(ContentRow row, ref int minimum)
    {
        var start = ImGui.GetCursorScreenPos();
        var rowWidth = ImGui.GetContentRegionAvail().X;
        var iconSize = ImGui.GetFrameHeight() * IconShare;
        var spacing = ImGui.GetStyle().ItemSpacing.X;
        var iconLeft = start.X + (NameIndent * ImGuiHelpers.GlobalScale);
        var nameLeft = iconLeft + iconSize + spacing;

        ImGui.SetCursorScreenPos(new Vector2(nameLeft + this.NameColumnWidth + spacing, start.Y));
        var changed = this.DrawNumber(row.Category.ToString(), ref minimum, PlayerListHiding.UsesDefault);
        var boxMin = ImGui.GetItemRectMin();
        var boxMax = ImGui.GetItemRectMax();
        var centerY = (boxMin.Y + boxMax.Y) / 2f;

        TagIcon.Draw(row.Icon.Type, row.Icon.Id, new Vector2(iconLeft, centerY - (iconSize / 2f)), iconSize, ImGui.GetColorU32(ImGuiCol.Text));
        this.DrawName(row.Name, nameLeft, centerY);

        ImGui.SetCursorScreenPos(start);
        ImGui.Dummy(new Vector2(boxMax.X - start.X, boxMax.Y - start.Y));
        var isHovered = ImGui.IsWindowHovered() &&
                        ImGui.IsMouseHoveringRect(start, new Vector2(start.X + rowWidth, ImGui.GetCursorScreenPos().Y));
        Gw.TooltipFor(isHovered, ContentRowHelp);
        return changed;
    }

    private void DrawName(string name, float left, float center_y)
    {
        var nameHeight = this.NameHeight > 0f ? this.NameHeight : ImGui.GetTextLineHeight();
        ImGui.SetCursorScreenPos(new Vector2(left, center_y - (nameHeight / 2f)));
        Gw.Text(name, TextRole.Body, null);
        var size = ImGui.GetItemRectSize();
        this.NameHeight = size.Y;
        this.WidestName = Math.Max(this.WidestName, size.X);
    }

    private bool DrawNumber(string id, ref int minimum, int lowest)
    {
        using var pushedId = ImRaii.PushId($"{id}_SeenMinimumNumber");
        var saved = minimum.ToString(CultureInfo.InvariantCulture);
        var text = ImGui.IsAnyItemActive() ? this.TypedNumbers.GetValueOrDefault(id, saved) : saved;
        ImGui.SetNextItemWidth(NumberWidth * ImGuiHelpers.GlobalScale);
        var changed = GlassControls.TextField(ref text, string.Empty, MaxDigits);
        this.TypedNumbers[id] = text = new string(text.Where(char.IsAsciiDigit)
                                                      .ToArray());
        var number = int.TryParse(text, CultureInfo.InvariantCulture, out var typed) ? Math.Max(typed, lowest) : lowest;
        if (!changed ||
            number == minimum)
        {
            return false;
        }

        minimum = number;
        return true;
    }

    #endregion

    #region Nested Classes

    public readonly record struct ContentRow(DutyCategory Category, string Name, TagIconChoice Icon);

    #endregion
}
