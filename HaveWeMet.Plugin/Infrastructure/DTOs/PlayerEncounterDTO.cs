using FluentDapperLite.Repository;

namespace HaveWeMet.Infrastructure;

public class PlayerEncounterDTO : DTO
{
    public int player_id { get; set; }

    public int encounter_id { get; set; }

    public uint job_id { get; set; }

    public byte job_lvl { get; set; }

    public long ended { get; set; }

    public int? deaths { get; set; }

    public string marker_ids { get; set; } = string.Empty;

    public string job_ids { get; set; } = string.Empty;

    public string job_pairs { get; set; } = string.Empty;
}
