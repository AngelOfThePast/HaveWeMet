using System.Collections.Generic;

namespace HaveWeMet.Infrastructure;

public class CharacterEncounterRow
{
    #region Properties

    public long content_id { get; set; }

    public string your_jobs { get; set; } = string.Empty;

    public long territory_type_id { get; set; }

    public int count { get; set; }

    public long last_played { get; set; }

    public List<uint> JobIds => IdListFormat.Parse(your_jobs);

    #endregion
}
