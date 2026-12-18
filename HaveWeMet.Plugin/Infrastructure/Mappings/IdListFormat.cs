using System;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet.Infrastructure;

public static class IdListFormat
{
    #region Fields

    private const char Separator = ',';

    #endregion

    #region Methods

    public static string Join(IEnumerable<uint> ids) => string.Join(Separator, ids);

    public static List<uint> Parse(string ids) =>
        ids.Split(Separator, StringSplitOptions.RemoveEmptyEntries).Select(uint.Parse).ToList();

    #endregion
}
