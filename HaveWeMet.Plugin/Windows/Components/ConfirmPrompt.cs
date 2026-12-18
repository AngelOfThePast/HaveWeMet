using System;
using System.Collections.Generic;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Glasswork;
using Glasswork.Backend;
using HaveWeMet.Resource;

namespace HaveWeMet.Windows.Components;

public readonly record struct PromptChoice(string Label, Action OnChosen, int DelaySeconds = 0);

public class ConfirmPrompt(string popupId)
{
    #region Fields

    public const string PlayersName = "players";
    public const string EncountersName = "encounters";
    private const float PromptWidth = 380f;
    private const int MillisecondsPerSecond = 1000;
    private const int DefaultDeleteDelaySeconds = 3;
    private const string BatchDeleteLabel = "Batch Delete";
    private const string BatchDeleteNote = "You can delete multiple {0} at once in Batch Delete. Click the button to go there.";
    private string Question = string.Empty;
    private string Note = string.Empty;
    private IReadOnlyList<PromptChoice> Choices = [];
    private bool OpenRequested;
    private long OpenedAt;

    #endregion

    #region Methods

    public void Ask(string question, params PromptChoice[] choices) => AskWithNote(question, string.Empty, choices);

    public void AskWithNote(string question, string note, params PromptChoice[] choices)
    {
        Question = question;
        Note = note;
        Choices = choices;
        OpenRequested = true;
    }

    public void AskToDelete(string question, Action onDelete, int delaySeconds = DefaultDeleteDelaySeconds) =>
        AskToConfirm(question, Language.Delete, onDelete, delaySeconds);

    public void AskToConfirm(string question, string confirmLabel, Action onConfirm, int delaySeconds = DefaultDeleteDelaySeconds) =>
        Ask(question, new PromptChoice(confirmLabel, onConfirm, delaySeconds), new PromptChoice(Language.Cancel, () => { }));

    public void AskToDeleteOrBatch(string question, string itemsName, Action onDelete, Action openBatchDelete) =>
        AskWithNote(
            question,
            string.Format(BatchDeleteNote, itemsName),
            new PromptChoice(Language.Delete, onDelete, DefaultDeleteDelaySeconds),
            new PromptChoice(BatchDeleteLabel, openBatchDelete),
            new PromptChoice(Language.Cancel, () => { }));

    public void Draw()
    {
        if (OpenRequested)
        {
            ImGui.OpenPopup(popupId);
            OpenedAt = Environment.TickCount64;
            OpenRequested = false;
        }

        Helper.CenterNextWindowOnScreen(PromptWidth);
        using var popup = ImRaii.PopupModal(popupId, ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize);
        if (!popup.Success)
        {
            return;
        }

        Gw.TextWrapped(Question, TextRole.Title2, null);
        if (Note.Length > 0)
        {
            Gw.TextWrapped(Note, TextRole.Body, null);
        }

        ImGui.Separator();
        DrawChoices();
    }

    private void DrawChoices()
    {
        for (var i = 0; i < Choices.Count; i++)
        {
            if (i > 0)
            {
                ImGui.SameLine();
            }

            if (!DrawChoice(i, Choices[i]))
            {
                continue;
            }

            ImGui.CloseCurrentPopup();
            Choices[i].OnChosen();
            return;
        }
    }

    private bool DrawChoice(int index, PromptChoice choice)
    {
        var secondsLeft = SecondsLeft(choice);
        var label = secondsLeft > 0 ? $"{choice.Label} ({secondsLeft})" : choice.Label;
        using var disabled = ImRaii.Disabled(secondsLeft > 0);
        return GlassControls.Button($"{label}###PromptChoice{index}") && secondsLeft == 0;
    }

    private int SecondsLeft(PromptChoice choice)
    {
        var remaining = (choice.DelaySeconds * MillisecondsPerSecond) - (Environment.TickCount64 - OpenedAt);
        return remaining > 0 ? (int)Math.Ceiling(remaining / (double)MillisecondsPerSecond) : 0;
    }

    #endregion
}
