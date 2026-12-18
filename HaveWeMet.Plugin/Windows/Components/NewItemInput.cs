using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Glasswork.Backend;

namespace HaveWeMet;

public class NewItemInput(string id, string placeholder, string addTooltip, string hint, int maxLength)
{
    #region Fields

    public const float FieldWidth = 240f;
    private const float DefaultHintGap = 32f;
    private string Text = string.Empty;

    #endregion

    #region Methods

    public string? Draw(float? hintX = null)
    {
        ImGui.SetNextItemWidth(FieldWidth * ImGuiHelpers.GlobalScale);
        ImGui.PushID(id);
        GlassControls.TextField(ref this.Text, placeholder, maxLength);
        ImGui.PopID();
        var submitted = Helper.EnterPressedOnLastItem();
        var fieldTop = ImGui.GetItemRectMin().Y;
        var fieldHeight = ImGui.GetItemRectSize().Y;
        ImGui.SameLine();
        var clicked = GlassControls.IconButton(FontAwesomeIcon.Plus, ButtonStyle.Prominent, ButtonSize.Regular, addTooltip);
        this.DrawHint(hintX ?? ImGui.GetItemRectMax().X + (DefaultHintGap * ImGuiHelpers.GlobalScale), fieldTop, fieldHeight);
        if ((!submitted && !clicked) || string.IsNullOrWhiteSpace(this.Text))
        {
            return null;
        }

        var name = this.Text.Trim();
        this.Text = string.Empty;
        return name;
    }

    private void DrawHint(float hintX, float fieldTop, float fieldHeight)
    {
        var hintY = fieldTop + ((fieldHeight - ImGui.GetTextLineHeight()) / 2f);
        ImGui.GetWindowDrawList().AddText(new Vector2(hintX, hintY), ImGui.GetColorU32(ImGuiCol.TextDisabled), hint);
    }

    #endregion
}
