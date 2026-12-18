namespace HaveWeMet.Infrastructure;

public class EncounterTallyRow
{
    #region Properties

    public int player_id { get; set; }

    public long job_id { get; set; }

    public long territory_type_id { get; set; }

    public long hunt_train { get; set; }

    public long fate_farm { get; set; }

    public int seen { get; set; }

    public long last_seen { get; set; }

    #endregion
}
