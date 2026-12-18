namespace HaveWeMet.Infrastructure;

public class EncounterListRow
{
    #region Properties

    public int id { get; set; }

    public long created { get; set; }

    public long territory_type_id { get; set; }

    public int cleared { get; set; }

    public int has_players { get; set; }

    public int ranked { get; set; }

    public int hunt_train { get; set; }

    public string? hunt_label { get; set; }

    public int fate_farm { get; set; }

    public int zone_visit { get; set; }

    public int interaction { get; set; }

    public int? ward { get; set; }

    public int? world_id { get; set; }

    public long ended { get; set; }

    public long? your_content_id { get; set; }

    public long? session_started { get; set; }

    #endregion
}
