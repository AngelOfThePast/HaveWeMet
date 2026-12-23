using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Glasswork.Backend;

namespace HaveWeMet;

public class NewItemInput
{
    #region Fields

    public const float FieldWidth = 240f;
    private const float DefaultHintGap = 32f;
    private string TypedText = string.Empty;

    #endregion

    #region Properties

    private string ControlId { get; }
    private string Placeholder { get; }
    private string AddTooltip { get; }
    private string Hint { get; }
    private int MaxLength { get; }

    #endregion

    #region Constructors

    public NewItemInput(string control_id, string placeholder, string add_tooltip, string hint, int max_length)
    {
        this.ControlId = control_id;
        this.Placeholder = placeholder;
        this.AddTooltip = add_tooltip;
        this.Hint = hint;
        this.MaxLength = max_length;
    }

    #endregion

    #region Drawing

    public string? Draw(float? hint_x = null)
    {
        ImGui.SetNextItemWidth(FieldWidth * ImGuiHelpers.GlobalScale);
        GlassControls.SearchField(this.ControlId, this.Placeholder, ref this.TypedText, this.MaxLength);
        var isEntered = GlassControls.IsEnterPressedOnLastItem();
        var fieldTop = ImGui.GetItemRectMin().Y;
        var fieldHeight = ImGui.GetItemRectSize().Y;
        ImGui.SameLine();
        var isClicked = GlassControls.IconButton(FontAwesomeIcon.Plus, ButtonStyle.Prominent, ButtonSize.Regular, this.AddTooltip);
        var hintX = hint_x ?? ImGui.GetItemRectMax().X + (DefaultHintGap * ImGuiHelpers.GlobalScale);
        var hintY = fieldTop + ((fieldHeight - ImGui.GetTextLineHeight()) / 2f);
        ImGui.GetWindowDrawList().AddText(new Vector2(hintX, hintY), ImGui.GetColorU32(ImGuiCol.TextDisabled), this.Hint);
        if ((!isEntered && !isClicked) || string.IsNullOrWhiteSpace(this.TypedText))
        {
            return null;
        }

        var typedName = this.TypedText.Trim();
        this.TypedText = string.Empty;
        return typedName;
    }

    #endregion
}
