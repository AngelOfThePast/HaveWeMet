namespace HaveWeMet;

public static class EncounterMemorySql
{
    #region Fields

    // What you wrote about an encounter that is becoming part of another one: both notes are kept, and pins follow.
    public const string Move = @"
        UPDATE encounters SET
            rating = COALESCE(rating, (SELECT rating FROM encounters WHERE id = @fromId)),
            notes = NULLIF(TRIM(COALESCE(notes, '') || char(10) || COALESCE((SELECT notes FROM encounters WHERE id = @fromId), ''), char(10)), '')
        WHERE id = @intoId;
        UPDATE players SET pinned_encounter_id = @intoId WHERE pinned_encounter_id = @fromId;";

    #endregion
}
