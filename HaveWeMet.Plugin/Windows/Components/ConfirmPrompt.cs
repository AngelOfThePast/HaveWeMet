using System;
using System.Collections.Generic;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Glasswork;
using Glasswork.Backend;

namespace HaveWeMet;

public readonly record struct PromptChoice(string Label, Action OnChosen, int DelaySeconds = 0);

public class ConfirmPrompt
{
    #region Fields

    private readonly string PopupId;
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

    #region Constructors

    public ConfirmPrompt(string popup_id)
    {
        this.PopupId = popup_id;
    }

    #endregion

    #region Methods

    public void Ask(string question, params PromptChoice[] choices)
    {
        this.AskWithNote(question, string.Empty, choices);
    }

    public void AskWithNote(string question, string note, params PromptChoice[] choices)
    {
        this.Question = question;
        this.Note = note;
        this.Choices = choices;
        this.OpenRequested = true;
    }

    public void AskToDelete(string question, Action on_delete, int delay_seconds = DefaultDeleteDelaySeconds)
    {
        this.AskToConfirm(question, Language.Delete, on_delete, delay_seconds);
    }

    public void AskToConfirm(string question, string confirm_label, Action on_confirm, int delay_seconds = DefaultDeleteDelaySeconds)
    {
        this.Ask(question, new PromptChoice(confirm_label, on_confirm, delay_seconds), new PromptChoice(Language.Cancel, () => { }));
    }

    public void AskToDeleteOrBatch(string question, string items_name, Action on_delete, Action open_batch_delete)
    {
        this.AskWithNote(
            question,
            string.Format(BatchDeleteNote, items_name),
            new PromptChoice(Language.Delete, on_delete, DefaultDeleteDelaySeconds),
            new PromptChoice(BatchDeleteLabel, open_batch_delete),
            new PromptChoice(Language.Cancel, () => { }));
    }

    public void Draw()
    {
        if (this.OpenRequested)
        {
            ImGui.OpenPopup(this.PopupId);
            this.OpenedAt = Environment.TickCount64;
            this.OpenRequested = false;
        }

        Helper.CenterNextWindowOnScreen(PromptWidth);
        using var popup = ImRaii.PopupModal(this.PopupId, ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize);
        if (!popup.Success)
        {
            return;
        }

        Gw.TextWrapped(this.Question, TextRole.Title2, null);
        if (this.Note.Length > 0)
        {
            Gw.TextWrapped(this.Note, TextRole.Body, null);
        }

        ImGui.Separator();
        this.DrawChoices();
    }

    private void DrawChoices()
    {
        for (var i = 0; i < this.Choices.Count; i++)
        {
            if (i > 0)
            {
                ImGui.SameLine();
            }

            if (!this.DrawChoice(i, this.Choices[i]))
            {
                continue;
            }

            ImGui.CloseCurrentPopup();
            this.Choices[i].OnChosen();
            return;
        }
    }

    private bool DrawChoice(int index, PromptChoice choice)
    {
        var secondsLeft = this.SecondsLeft(choice);
        var label = secondsLeft > 0 ? $"{choice.Label} ({secondsLeft})" : choice.Label;
        using var disabled = ImRaii.Disabled(secondsLeft > 0);
        return GlassControls.Button($"{label}###PromptChoice{index}") &&
               secondsLeft == 0;
    }

    private int SecondsLeft(PromptChoice choice)
    {
        var remaining = (choice.DelaySeconds * MillisecondsPerSecond) - (Environment.TickCount64 - this.OpenedAt);
        return remaining > 0 ? (int)Math.Ceiling(remaining / (double)MillisecondsPerSecond) : 0;
    }

    #endregion
}
