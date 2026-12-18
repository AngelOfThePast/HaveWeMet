using System;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Glasswork;
using Glasswork.Backend;

namespace HaveWeMet;

public class RenamePrompt(string popupId, string heading, int maxLength)
{
    #region Fields

    private const float PromptWidth = 320f;
    private const string SaveLabel = "Save";
    private const string CancelLabel = "Cancel";
    private string Text = string.Empty;
    private Action<string>? OnSave;
    private bool OpenRequested;

    #endregion

    #region Methods

    public void Open(string currentName, Action<string> onSave)
    {
        this.Text = currentName;
        this.OnSave = onSave;
        this.OpenRequested = true;
    }

    public void Draw()
    {
        if (this.OpenRequested)
        {
            ImGui.OpenPopup(popupId);
            this.OpenRequested = false;
        }

        Helper.CenterNextWindowOnScreen(PromptWidth);
        using var popup = ImRaii.PopupModal(popupId, ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize);
        if (!popup.Success)
        {
            return;
        }

        Gw.TextWrapped(heading, TextRole.Headline, null);
        if (ImGui.IsWindowAppearing())
        {
            ImGui.SetKeyboardFocusHere();
        }

        ImGui.SetNextItemWidth(ImGui.GetContentRegionAvail().X);
        ImGui.PushID("RenameText");
        GlassControls.TextField(ref this.Text, heading, maxLength);
        ImGui.PopID();
        var submitted = Helper.EnterPressedOnLastItem();
        ImGui.Separator();

        var save = GlassControls.Button(SaveLabel) || submitted;
        ImGui.SameLine();
        var cancel = GlassControls.Button(CancelLabel);

        if (save)
        {
            this.Save();
        }

        if (save || cancel)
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
