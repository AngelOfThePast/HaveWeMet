using FluentDapperLite.Repository;

namespace HaveWeMet.Infrastructure;

public class EncounterDTO : DTO
{
    #region Properties

    public ushort territory_type_id { get; set; }

    public long ended { get; set; }

    public int cleared { get; set; }

    public string your_jobs { get; set; } = string.Empty;

    public string your_job_pairs { get; set; } = string.Empty;

    public int? wipes { get; set; }

    public int? your_deaths { get; set; }

    public long? your_content_id { get; set; }

    public int? misc_int_1 { get; set; }

    public int? misc_int_2 { get; set; }

    public int? misc_int_3 { get; set; }

    public int? misc_int_4 { get; set; }

    public int? misc_int_5 { get; set; }

    public int? misc_int_6 { get; set; }

    public int? misc_int_7 { get; set; }

    public int ranked { get; set; }

    public int hunt_train { get; set; }

    public string? hunt_label { get; set; }

    public int fate_farm { get; set; }

    public int zone_visit { get; set; }

    public int interaction { get; set; }

    public int? ward { get; set; }

    public int? world_id { get; set; }

    public long? session_started { get; set; }

    public string? party_finder_message { get; set; }

    public int? party_finder_objective { get; set; }

    public int? party_finder_tags { get; set; }

    public long? party_finder_listing_id { get; set; }

    public int? roulette_id { get; set; }

    #endregion
}
