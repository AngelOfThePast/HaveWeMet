using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Glasswork.Backend;

namespace HaveWeMet;

public class NewItemInput
{
    #region Fields

    private readonly string Id;
    private readonly string Placeholder;
    private readonly string AddTooltip;
    private readonly string Hint;
    private readonly int MaxLength;
    public const float FieldWidth = 240f;
    private const float DefaultHintGap = 32f;
    private string Text = string.Empty;

    #endregion

    #region Constructors

    public NewItemInput(string id, string placeholder, string add_tooltip, string hint, int max_length)
    {
        this.MaxLength = max_length;
        this.Hint = hint;
        this.AddTooltip = add_tooltip;
        this.Placeholder = placeholder;
        this.Id = id;
    }

    #endregion

    #region Methods

    public string? Draw(float? hint_x = null)
    {
        ImGui.SetNextItemWidth(FieldWidth * ImGuiHelpers.GlobalScale);
        ImGui.PushID(this.Id);
        GlassControls.TextField(ref this.Text, this.Placeholder, this.MaxLength);
        ImGui.PopID();
        var submitted = Helper.EnterPressedOnLastItem();
        var fieldTop = ImGui.GetItemRectMin().Y;
        var fieldHeight = ImGui.GetItemRectSize().Y;
        ImGui.SameLine();
        var clicked = GlassControls.IconButton(FontAwesomeIcon.Plus, ButtonStyle.Prominent, ButtonSize.Regular, this.AddTooltip);
        this.DrawHint(hint_x ?? ImGui.GetItemRectMax().X + (DefaultHintGap * ImGuiHelpers.GlobalScale), fieldTop, fieldHeight);
        if ((!submitted &&
             !clicked) ||
            string.IsNullOrWhiteSpace(this.Text))
        {
            return null;
        }

        var name = this.Text.Trim();
        this.Text = string.Empty;
        return name;
    }

    private void DrawHint(float hint_x, float field_top, float field_height)
    {
        var hintY = field_top + ((field_height - ImGui.GetTextLineHeight()) / 2f);
        ImGui.GetWindowDrawList().AddText(new Vector2(hint_x, hintY), ImGui.GetColorU32(ImGuiCol.TextDisabled), this.Hint);
    }

    #endregion
}
