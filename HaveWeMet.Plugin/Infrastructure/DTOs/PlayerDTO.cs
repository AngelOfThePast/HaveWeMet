using FluentDapperLite.Repository;
using HaveWeMet.Models;

// ReSharper disable InconsistentNaming
namespace HaveWeMet.Infrastructure;

public class PlayerDTO : DTO
{
    #region Properties

    public long last_alert_sent { get; set; }

    public long last_seen { get; set; }

    public long first_seen { get; set; }

    public byte[]? customize { get; set; }

    public int seen_count { get; set; }

    public int overworld_seen_count { get; set; }

    public FreeCompanyState free_company_state { get; set; } = FreeCompanyState.Unknown;

    public string free_company_tag { get; set; } = string.Empty;

    public string key { get; set; } = string.Empty;

    public string name { get; set; } = string.Empty;

    public string notes { get; set; } = string.Empty;

    public uint entity_id { get; set; }

    public uint world_id { get; set; }

    public ushort last_territory_type { get; set; }

    public ulong content_id { get; set; }

    #endregion
}
