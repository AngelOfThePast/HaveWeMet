using System;
using System.Collections.Generic;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Glasswork;
using Glasswork.Backend;

namespace HaveWeMet;

public class ConfirmPrompt
{
    #region Fields

    private const float PromptWidth = 380f;
    private const int MillisecondsPerSecond = 1000;
    private const int DefaultDeleteDelaySeconds = 3;

    #endregion

    #region Properties

    private string PopupId { get; }
    private string Question { get; set; } = string.Empty;
    private string Note { get; set; } = string.Empty;
    private IReadOnlyList<PromptChoice> Choices { get; set; } = [];
    private bool IsOpenRequested { get; set; }
    private long OpenedAt { get; set; }

    #endregion

    #region Constructors

    public ConfirmPrompt(string popup_id)
    {
        this.PopupId = popup_id;
    }

    #endregion

    #region Drawing

    public void AskToDelete(string question, Action on_delete, int delay_seconds = DefaultDeleteDelaySeconds)
    {
        this.AskToConfirm(question, Language.Delete, on_delete, delay_seconds);
    }

    public void AskToConfirm(string question, string confirm_label, Action on_confirm, int delay_seconds = DefaultDeleteDelaySeconds)
    {
        this.Ask(question, new PromptChoice(confirm_label, on_confirm, delay_seconds), new PromptChoice(Language.Cancel, () => { }));
    }

    public void Ask(string question, params PromptChoice[] choices) => this.AskWithNote(question, string.Empty, choices);

    public void AskToDeleteOrBatch(string question, string batch_note, Action on_delete, Action open_batch_delete)
    {
        var deleteChoice = new PromptChoice(Language.Delete, on_delete, DefaultDeleteDelaySeconds);
        var batchChoice = new PromptChoice(Language.BatchDelete, open_batch_delete);
        this.AskWithNote(question, batch_note, deleteChoice, batchChoice, new PromptChoice(Language.Cancel, () => { }));
    }

    public void AskWithNote(string question, string note, params PromptChoice[] choices)
    {
        this.Question = question;
        this.Note = note;
        this.Choices = choices;
        this.IsOpenRequested = true;
    }

    public void Draw()
    {
        if (this.IsOpenRequested)
        {
            ImGui.OpenPopup(this.PopupId);
            this.OpenedAt = Environment.TickCount64;
            this.IsOpenRequested = false;
        }

        using var popup = CenteredPopup.Begin(this.PopupId, PromptWidth);
        if (popup.Success)
        {
            this.DrawQuestion();
            this.DrawChoices();
        }
    }

    private void DrawQuestion()
    {
        Gw.TextWrapped(this.Question, TextRole.Title2, null);
        if (this.Note.Length > 0)
        {
            Gw.TextWrapped(this.Note, TextRole.Body, null);
        }

        ImGui.Separator();
    }

    private void DrawChoices()
    {
        PromptChoice? chosen = null;
        for (var index = 0; index < this.Choices.Count; index++)
        {
            if (index > 0)
            {
                ImGui.SameLine();
            }

            chosen = this.IsChosen(index, this.Choices[index]) ? this.Choices[index] : chosen;
        }

        if (chosen != null)
        {
            ImGui.CloseCurrentPopup();
            chosen.Value.OnChosen();
        }
    }

    private bool IsChosen(int index, PromptChoice choice)
    {
        var msLeft = (choice.DelaySeconds * MillisecondsPerSecond) - (Environment.TickCount64 - this.OpenedAt);
        var secondsLeft = msLeft > 0 ? (int)Math.Ceiling(msLeft / (double)MillisecondsPerSecond) : 0;
        var label = secondsLeft > 0 ? $"{choice.Label} ({secondsLeft})" : choice.Label;
        using var disabled = ImRaii.Disabled(secondsLeft > 0);
        return GlassControls.Button($"{label}###PromptChoice{index}") && secondsLeft == 0;
    }

    #endregion
}

public readonly record struct PromptChoice(string Label, Action OnChosen, int DelaySeconds = 0);
