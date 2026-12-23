using System;
using Dalamud.Bindings.ImGui;
using Glasswork;
using Glasswork.Backend;

namespace HaveWeMet;

public class RenamePrompt
{
    #region Fields

    private const float PromptWidth = 320f;
    private string TypedName = string.Empty;

    #endregion

    #region Properties

    private string PopupId { get; }
    private string Heading { get; }
    private int MaxLength { get; }
    private Action<string>? OnSave { get; set; }
    private bool IsOpenRequested { get; set; }

    #endregion

    #region Constructors

    public RenamePrompt(string popup_id, string heading, int max_length)
    {
        this.MaxLength = max_length;
        this.Heading = heading;
        this.PopupId = popup_id;
    }

    #endregion

    #region Drawing

    public void Open(string current_name, Action<string> on_save)
    {
        this.TypedName = current_name;
        this.OnSave = on_save;
        this.IsOpenRequested = true;
    }

    public void Draw()
    {
        if (this.IsOpenRequested)
        {
            ImGui.OpenPopup(this.PopupId);
            this.IsOpenRequested = false;
        }

        using var popup = CenteredPopup.Begin(this.PopupId, PromptWidth);
        if (popup.Success)
        {
            this.DrawNameField();
        }
    }

    private void DrawNameField()
    {
        Gw.TextWrapped(this.Heading, TextRole.Headline, null);
        if (ImGui.IsWindowAppearing())
        {
            ImGui.SetKeyboardFocusHere();
        }

        ImGui.SetNextItemWidth(ImGui.GetContentRegionAvail().X);
        GlassControls.SearchField("RenameText", this.Heading, ref this.TypedName, this.MaxLength);
        var isEntered = GlassControls.IsEnterPressedOnLastItem();
        ImGui.Separator();
        var isSaved = GlassControls.Button(Language.Save) || isEntered;
        ImGui.SameLine();
        var isCancelled = GlassControls.Button(Language.Cancel);
        var typedName = this.TypedName.Trim();
        if (isSaved && typedName.Length > 0)
        {
            this.OnSave?.Invoke(typedName);
        }

        if (isSaved || isCancelled)
        {
            ImGui.CloseCurrentPopup();
        }
    }

    #endregion
}
