using FluentDapperLite.Repository;

namespace HaveWeMet.Infrastructure;

public class EncounterDTO : DTO
{
    public ushort territory_type_id { get; set; }

    public long ended { get; set; }
    public int cleared { get; set; }

    public string your_jobs { get; set; } = string.Empty;
}
