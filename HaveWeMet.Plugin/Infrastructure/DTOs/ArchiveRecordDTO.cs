using FluentDapperLite.Repository;

namespace HaveWeMet;

public class ArchiveRecordDTO : DTO
{
    #region Properties

    public int Id { get; set; }

    public ArchiveType archive_type { get; set; }

    public string data { get; set; } = string.Empty;

    #endregion
}
