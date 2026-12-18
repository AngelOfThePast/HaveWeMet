using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend;

namespace HaveWeMet;

public readonly struct InheritChoice : IDisposable
{
    #region Fields

    public const string DefaultLabel = "Default";
    private const string UseDefaultLabel = "Use default";
    private const string UseDefaultTooltip = "Go back to {0}.";
    private readonly string? InheritedLabel;
    private readonly float LabelX;

    #endregion

    #region Constructors

    private InheritChoice(string inheritedLabel, float labelX)
    {
        this.InheritedLabel = inheritedLabel;
        this.LabelX = labelX;
    }

    #endregion

    #region Methods

    public static string SourceLabel(string? sourceName) =>
        sourceName == null ? DefaultLabel : $"{DefaultLabel} ({sourceName})";

    public static InheritChoice Begin(string key, bool isInheriting, string sourceLabel, out bool resetClicked)
    {
        resetClicked = false;
        if (isInheriting)
        {
            var labelX = ImGui.GetCursorScreenPos().X;
            ImGui.Dummy(new Vector2(ImGui.CalcTextSize(sourceLabel).X, 0f));
            ImGui.SameLine();
            return new InheritChoice(sourceLabel, labelX);
        }

        resetClicked = GlassControls.Button($"{UseDefaultLabel}###{key}_UseDefault");
        Gw.TooltipFor(ImGui.IsItemHovered(), string.Format(UseDefaultTooltip, sourceLabel));
        ImGui.SameLine();
        return default;
    }

    public void Dispose()
    {
        if (this.InheritedLabel == null)
        {
            return;
        }

        var controlMin = ImGui.GetItemRectMin();
        var controlMax = ImGui.GetItemRectMax();
        var labelY = ((controlMin.Y + controlMax.Y) - ImGui.GetTextLineHeight()) / 2f;
        ImGui.GetWindowDrawList().AddText(new Vector2(this.LabelX, labelY), ImGui.GetColorU32(ImGuiCol.TextDisabled), this.InheritedLabel);
    }

    #endregion
}
