using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend;

namespace HaveWeMet;

public readonly struct InheritChoice : IDisposable
{
    #region Properties

    private string? InheritedLabel { get; }
    private float LabelX { get; }

    #endregion

    #region Constructors

    private InheritChoice(string inherited_label, float label_x)
    {
        this.InheritedLabel = inherited_label;
        this.LabelX = label_x;
    }

    #endregion

    #region Drawing

    public static InheritChoice Begin(string key, bool is_inheriting, string source_label, out bool reset_clicked)
    {
        reset_clicked = false;
        if (is_inheriting)
        {
            var labelX = ImGui.GetCursorScreenPos().X;
            ImGui.Dummy(new Vector2(ImGui.CalcTextSize(source_label).X, 0f));
            ImGui.SameLine();
            return new InheritChoice(source_label, labelX);
        }

        reset_clicked = GlassControls.Button($"{Language.UseDefault}###{key}_UseDefault");
        Gw.TooltipFor(ImGui.IsItemHovered(), string.Format(Language.UseDefaultTooltip, source_label));
        ImGui.SameLine();
        return default;
    }

    public void Dispose()
    {
        if (this.InheritedLabel != null)
        {
            var labelY = (ImGui.GetItemRectMin().Y + ImGui.GetItemRectMax().Y - ImGui.GetTextLineHeight()) / 2f;
            ImGui.GetWindowDrawList().AddText(new Vector2(this.LabelX, labelY), ImGui.GetColorU32(ImGuiCol.TextDisabled), this.InheritedLabel);
        }
    }

    #endregion

    #region Answers

    public static string SourceLabel(string? source_name)
    {
        return source_name == null ? Language.Default : string.Format(Language.DefaultFrom, source_name);
    }

    #endregion
}
