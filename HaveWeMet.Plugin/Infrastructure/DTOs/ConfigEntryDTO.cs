using Dapper.Contrib.Extensions;

namespace HaveWeMet.Infrastructure;

public class ConfigEntryDTO
{
    #region Properties

    [ExplicitKey]
    public string key { get; set; } = string.Empty;

    public string value { get; set; } = string.Empty;

    #endregion
}
