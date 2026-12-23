using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet;

public class EncounterNotesTab
{
    #region Fields

    private const int MinimumLines = 4;

    #endregion

    #region Properties

    private int EncounterId { get; set; }
    private EncounterRating Rating { get; set; }
    private string Notes { get; set; } = string.Empty;

    #endregion

    #region Drawing

    public void Draw(int encounter_id)
    {
        if (this.EncounterId != encounter_id)
        {
            this.EncounterId = encounter_id;
            (this.Rating, this.Notes) = RepositoryContext.EncounterRepository.GetMemory(encounter_id);
        }

        var rating = this.Rating;
        if (RatingMark.DrawCycleRow(ref rating))
        {
            this.Rating = rating;
            RepositoryContext.EncounterRepository.SetRating(encounter_id, rating);
            EncounterRatings.Forget();
        }

        using var notesId = ImRaii.PushId("EncounterNotesText");
        var notes = this.Notes;
        if (WrappingTextBox.Draw(ref notes, Language.EncounterNotesHint, MinimumLines))
        {
            this.Notes = notes;
            RepositoryContext.EncounterRepository.SetNotes(encounter_id, notes);
        }
    }

    #endregion
}
