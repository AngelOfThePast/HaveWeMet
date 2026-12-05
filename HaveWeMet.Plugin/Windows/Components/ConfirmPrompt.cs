using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Glasswork;
using Glasswork.Backend;

namespace HaveWeMet.Windows.Components;

public readonly record struct PromptChoice(string Label, Action OnChosen);

public class ConfirmPrompt(string popupId)
{
    private const float PromptWidth = 380f;
    private const float AutoFitHeight = 0f;

    private string Question = string.Empty;
    private IReadOnlyList<PromptChoice> Choices = [];
    private bool OpenRequested;

    public void Ask(string question, params PromptChoice[] choices)
    {
        Question = question;
        Choices = choices;
        OpenRequested = true;
    }

    public void Draw()
    {
        if (OpenRequested)
        {
            ImGui.OpenPopup(popupId);
            OpenRequested = false;
        }

        PlaceAtScreenCenter();
        using var popup = ImRaii.PopupModal(popupId, ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize);
        if (!popup.Success)
            return;

        Gw.TextWrapped(Question, TextRole.Headline, null);
        ImGui.Separator();
        DrawChoices();
    }

    private void DrawChoices()
    {
        for (var i = 0; i < Choices.Count; i++)
        {
            if (i > 0)
                ImGui.SameLine();

            if (!Helper.GlassButton(Choices[i].Label))
                continue;

            Choices[i].OnChosen();
            ImGui.CloseCurrentPopup();
        }
    }

    private static void PlaceAtScreenCenter()
    {
        var viewport = ImGui.GetMainViewport();
        var center = viewport.Pos + (viewport.Size * 0.5f);
        ImGui.SetNextWindowPos(center, ImGuiCond.Appearing, new Vector2(0.5f, 0.5f));
        ImGui.SetNextWindowSize(new Vector2(PromptWidth * ImGuiHelpers.GlobalScale, AutoFitHeight));
    }
}
