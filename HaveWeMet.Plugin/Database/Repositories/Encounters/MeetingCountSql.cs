namespace HaveWeMet;

public static class MeetingCountSql
{
    #region Fields

    // Lowers the times seen of everyone in encounters that are about to be deleted. Passing someone and interacting with them in the same visit counted once.
    public const string LowerForEncounters = @"UPDATE players SET
                    seen_count = MAX(0, seen_count - (SELECT COUNT(DISTINCT pe.encounter_id) FROM player_encounters pe JOIN encounters e ON e.id = pe.encounter_id WHERE pe.player_id = players.id AND pe.encounter_id IN @encounter_ids AND e.zone_visit = 0 AND e.interaction = 0)),
                    overworld_seen_count = MAX(0, overworld_seen_count
                        - (SELECT COUNT(DISTINCT pe.encounter_id) FROM player_encounters pe JOIN encounters e ON e.id = pe.encounter_id WHERE pe.player_id = players.id AND pe.encounter_id IN @encounter_ids AND e.zone_visit = 1
                             AND NOT EXISTS (SELECT 1 FROM player_encounters kept JOIN encounters met ON met.id = kept.encounter_id WHERE kept.player_id = players.id AND met.interaction = 1 AND met.id NOT IN @encounter_ids
                                             AND met.territory_type_id = e.territory_type_id AND met.created >= e.created AND (e.ended = 0 OR met.created <= e.ended)))
                        - (SELECT COUNT(DISTINCT pe.encounter_id) FROM player_encounters pe JOIN encounters e ON e.id = pe.encounter_id WHERE pe.player_id = players.id AND pe.encounter_id IN @encounter_ids AND e.interaction = 1
                             AND NOT EXISTS (SELECT 1 FROM player_encounters passed JOIN encounters visit ON visit.id = passed.encounter_id WHERE passed.player_id = players.id AND visit.zone_visit = 1
                                             AND visit.territory_type_id = e.territory_type_id AND e.created >= visit.created AND (visit.ended = 0 OR e.created <= visit.ended))))
                WHERE id IN (SELECT player_id FROM player_encounters WHERE encounter_id IN @encounter_ids)";

    public const string LowerForOnePlayer = LowerForEncounters + " AND id = @player_id";

    #endregion
}
