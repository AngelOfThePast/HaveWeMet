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

    public bool Draw(string label, string control_id, ref int minimum, string help)
    {
        using var rowScope = Helper.BeginSettingRow(label, $"###{control_id}_SeenMinimumRow", help);
        return this.DrawNumber(control_id, ref minimum, PlayerListHiding.NoMinimum);
    }

    public void DrawContentRows(IEnumerable<ContentRow> content_minimums, Func<DutyCategory, int> minimum_of, Action<DutyCategory, int> apply)
    {
        this.WidestName = 0f;
        foreach (var contentMinimum in content_minimums)
        {
            var minimum = minimum_of(contentMinimum.Category);

            var start = ImGui.GetCursorScreenPos();
            var rowWidth = ImGui.GetContentRegionAvail().X;
            var iconSize = ImGui.GetFrameHeight() * IconShare;
            var spacing = ImGui.GetStyle().ItemSpacing.X;
            var iconLeft = start.X + (NameIndent * ImGuiHelpers.GlobalScale);
            var nameLeft = iconLeft + iconSize + spacing;

            ImGui.SetCursorScreenPos(new Vector2(nameLeft + this.NameColumnWidth + spacing, start.Y));
            var changed = this.DrawNumber(contentMinimum.Category.ToString(), ref minimum, PlayerListHiding.UsesDefault);
            var boxMin = ImGui.GetItemRectMin();
            var boxMax = ImGui.GetItemRectMax();
            var centerY = (boxMin.Y + boxMax.Y) / 2f;

            TagIcon.Draw(contentMinimum.Icon.Type, contentMinimum.Icon.Id, new Vector2(iconLeft, centerY - (iconSize / 2f)), iconSize, ImGui.GetColorU32(ImGuiCol.Text));

            var nameHeight = this.NameHeight > 0f ? this.NameHeight : ImGui.GetTextLineHeight();
            ImGui.SetCursorScreenPos(new Vector2(nameLeft, centerY - (nameHeight / 2f)));
            Gw.Text(contentMinimum.Name, TextRole.Body, null);
            var buttonSize = ImGui.GetItemRectSize();
            this.NameHeight = buttonSize.Y;
            this.WidestName = Math.Max(this.WidestName, buttonSize.X);

            ImGui.SetCursorScreenPos(start);
            ImGui.Dummy(new Vector2(boxMax.X - start.X, boxMax.Y - start.Y));
            var isHovered = ImGui.IsWindowHovered() &&
                            ImGui.IsMouseHoveringRect(start, new Vector2(start.X + rowWidth, ImGui.GetCursorScreenPos().Y));
            Gw.TooltipFor(isHovered, ContentRowHelp);
            if (changed)
            {
                apply(contentMinimum.Category, minimum);
            }
        }

        this.NameColumnWidth = this.WidestName;
    }

    private bool DrawNumber(string control_id, ref int minimum, int lowest)
    {
        using var pushedId = ImRaii.PushId($"{control_id}_SeenMinimumNumber");
        var saved = minimum.ToString(CultureInfo.InvariantCulture);
        var typedText = ImGui.IsAnyItemActive() ? this.TypedNumbers.GetValueOrDefault(control_id, saved) : saved;
        ImGui.SetNextItemWidth(NumberWidth * ImGuiHelpers.GlobalScale);
        var changed = GlassControls.TextField(ref typedText, string.Empty, MaxDigits);
        this.TypedNumbers[control_id] = typedText = new string(typedText.Where(char.IsAsciiDigit)
                                                                        .ToArray());
        var typedMinimum = int.TryParse(typedText, CultureInfo.InvariantCulture, out var typed) ? Math.Max(typed, lowest) : lowest;
        if (!changed || typedMinimum == minimum)
        {
            return false;
        }

        minimum = typedMinimum;
        return true;
    }

    #endregion

    #region Nested Classes

    public readonly record struct ContentRow(DutyCategory Category, string Name, TagIconChoice Icon);

    #endregion
}
