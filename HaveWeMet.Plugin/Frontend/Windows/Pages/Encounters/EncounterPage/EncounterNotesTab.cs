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

    public void Draw()
    {
        var rating = this.Rating;
        if (RatingMark.DrawCycleRow(ref rating))
        {
            this.Rating = rating;
            RepositoryContext.EncounterRepository.SetRating(this.EncounterId, rating);
            EncounterRatings.Forget();
        }

        using var notesId = ImRaii.PushId("EncounterNotesText");
        var notes = this.Notes;
        if (WrappingTextBox.Draw(ref notes, Language.EncounterNotesHint, MinimumLines))
        {
            this.Notes = notes;
            RepositoryContext.EncounterRepository.SetNotes(this.EncounterId, notes);
        }
    }

    #endregion

    #region Loading

    public void Load(int encounter_id)
    {
        this.EncounterId = encounter_id;
        (this.Rating, this.Notes) = RepositoryContext.EncounterRepository.GetMemory(encounter_id);
    }

    #endregion
}
