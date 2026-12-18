using FluentDapperLite.Repository;
using HaveWeMet.Models;

namespace HaveWeMet.Infrastructure;

public class ArchiveRecordDTO : DTO
{
    #region Properties

    public int Id { get; set; }

    public ArchiveType archive_type { get; set; }

    public string data { get; set; } = string.Empty;

    #endregion
}
