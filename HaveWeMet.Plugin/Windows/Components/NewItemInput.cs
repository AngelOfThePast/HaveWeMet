using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Glasswork.Backend;

namespace HaveWeMet;

public class NewItemInput(string id, string placeholder, string add_tooltip, string hint, int max_length)
{
    #region Fields

    public const float FieldWidth = 240f;
    private const float DefaultHintGap = 32f;
    private string Text = string.Empty;

    #endregion

    #region Methods

    public string? Draw(float? hint_x = null)
    {
        ImGui.SetNextItemWidth(FieldWidth * ImGuiHelpers.GlobalScale);
        ImGui.PushID(id);
        GlassControls.TextField(ref this.Text, placeholder, max_length);
        ImGui.PopID();
        var submitted = Helper.EnterPressedOnLastItem();
        var fieldTop = ImGui.GetItemRectMin().Y;
        var fieldHeight = ImGui.GetItemRectSize().Y;
        ImGui.SameLine();
        var clicked = GlassControls.IconButton(FontAwesomeIcon.Plus, ButtonStyle.Prominent, ButtonSize.Regular, add_tooltip);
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
        ImGui.GetWindowDrawList().AddText(new Vector2(hint_x, hintY), ImGui.GetColorU32(ImGuiCol.TextDisabled), hint);
    }

    #endregion
}
