using FluentDapperLite.Repository;

namespace HaveWeMet.Infrastructure;

public class PlayerEncounterDTO : DTO
{
    #region Properties

    public int player_id { get; set; }

    public int encounter_id { get; set; }

    public uint job_id { get; set; }

    public byte job_lvl { get; set; }

    public long ended { get; set; }

    public int? deaths { get; set; }

    public string marker_ids { get; set; } = string.Empty;

    public string job_ids { get; set; } = string.Empty;

    public string job_pairs { get; set; } = string.Empty;

    public int? misc_int_1 { get; set; }

    public int? misc_int_2 { get; set; }

    public int? misc_int_3 { get; set; }

    public int? misc_int_4 { get; set; }

    public int? misc_int_5 { get; set; }

    public int? misc_int_6 { get; set; }

    public int? misc_int_7 { get; set; }

    public int? misc_int_8 { get; set; }

    public int? misc_int_9 { get; set; }

    public int? misc_int_10 { get; set; }

    public int in_party { get; set; }

    public float? x { get; set; }

    public float? z { get; set; }

    public int? map_id { get; set; }

    #endregion
}
