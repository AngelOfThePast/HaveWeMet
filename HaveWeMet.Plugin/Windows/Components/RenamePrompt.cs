using System;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Glasswork;
using Glasswork.Backend;

namespace HaveWeMet;

public class RenamePrompt
{
    #region Fields

    private readonly string PopupId;
    private readonly string Heading;
    private readonly int MaxLength;
    private const float PromptWidth = 320f;
    private const string SaveLabel = "Save";
    private const string CancelLabel = "Cancel";
    private string Text = string.Empty;
    private Action<string>? OnSave;
    private bool OpenRequested;

    #endregion

    #region Constructors

    public RenamePrompt(string popup_id, string heading, int max_length)
    {
        this.MaxLength = max_length;
        this.Heading = heading;
        this.PopupId = popup_id;
    }

    #endregion

    #region Methods

    public void Open(string current_name, Action<string> on_save)
    {
        this.Text = current_name;
        this.OnSave = on_save;
        this.OpenRequested = true;
    }

    public void Draw()
    {
        if (this.OpenRequested)
        {
            ImGui.OpenPopup(this.PopupId);
            this.OpenRequested = false;
        }

        Helper.CenterNextWindowOnScreen(PromptWidth);
        using var popup = ImRaii.PopupModal(this.PopupId, ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize);
        if (!popup.Success)
        {
            return;
        }

        Gw.TextWrapped(this.Heading, TextRole.Headline, null);
        if (ImGui.IsWindowAppearing())
        {
            ImGui.SetKeyboardFocusHere();
        }

        ImGui.SetNextItemWidth(ImGui.GetContentRegionAvail().X);
        ImGui.PushID("RenameText");
        GlassControls.TextField(ref this.Text, this.Heading, this.MaxLength);
        ImGui.PopID();
        var submitted = Helper.EnterPressedOnLastItem();
        ImGui.Separator();

        var save = GlassControls.Button(SaveLabel) ||
                   submitted;
        ImGui.SameLine();
        var cancel = GlassControls.Button(CancelLabel);

        if (save)
        {
            this.Save();
        }

        if (save ||
            cancel)
        {
            ImGui.CloseCurrentPopup();
        }
    }

    private void Save()
    {
        var name = this.Text.Trim();
        if (name.Length > 0)
        {
            this.OnSave?.Invoke(name);
        }
    }

    #endregion
}
