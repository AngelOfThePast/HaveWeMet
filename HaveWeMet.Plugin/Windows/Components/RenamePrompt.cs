using System;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Glasswork;
using Glasswork.Backend;

namespace HaveWeMet.Windows.Components;

public class RenamePrompt(string popupId, string heading, int maxLength)
{
    private const float PromptWidth = 320f;
    private const string SaveLabel = "Save";
    private const string CancelLabel = "Cancel";

    private string Text = string.Empty;
    private Action<string>? OnSave;
    private bool OpenRequested;

    public void Open(string currentName, Action<string> onSave)
    {
        Text = currentName;
        OnSave = onSave;
        OpenRequested = true;
    }

    public void Draw()
    {
        if (OpenRequested)
        {
            ImGui.OpenPopup(popupId);
            OpenRequested = false;
        }

        Helper.CenterNextWindowOnScreen(PromptWidth);
        using var popup = ImRaii.PopupModal(popupId, ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize);
        if (!popup.Success)
            return;

        Gw.TextWrapped(heading, TextRole.Headline, null);
        if (ImGui.IsWindowAppearing())
            ImGui.SetKeyboardFocusHere();

        ImGui.SetNextItemWidth(ImGui.GetContentRegionAvail().X);
        ImGui.PushID("RenameText");
        Gw.TextField(ref Text, heading, default, maxLength);
        ImGui.PopID();
        var submitted = Helper.EnterPressedOnLastItem();
        ImGui.Separator();

        var save = Helper.GlassButton(SaveLabel) || submitted;
        ImGui.SameLine();
        var cancel = Helper.GlassButton(CancelLabel);

        if (save)
            Save();

        if (save || cancel)
            ImGui.CloseCurrentPopup();
    }

    private void Save()
    {
        var name = Text.Trim();
        if (name.Length > 0)
            OnSave?.Invoke(name);
    }
}
