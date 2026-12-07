using System;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet.Infrastructure;

public static class IdListFormat
{
    private const char Separator = ',';

    public static string Join(IEnumerable<uint> ids) => string.Join(Separator, ids);

    public static List<uint> Parse(string ids) =>
        ids.Split(Separator, StringSplitOptions.RemoveEmptyEntries).Select(uint.Parse).ToList();
}
