namespace HaveWeMet;

public class DutyRunDTO
{
    #region Properties

    public int id { get; set; }

    public long created { get; set; }

    public long ended { get; set; }

    public long territory_type_id { get; set; }

    public int cleared { get; set; }

    public long? your_content_id { get; set; }

    public string your_jobs { get; set; } = string.Empty;

    public long leader_id { get; set; }

    public long from_party_finder { get; set; }

    public string party { get; set; } = string.Empty;

    #endregion
}
