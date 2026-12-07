using System;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet.Infrastructure;

public static class YourJobsFormat
{
    private const char Separator = ',';

    public static string Join(IEnumerable<uint> jobIds) => string.Join(Separator, jobIds);

    public static List<uint> Parse(string jobIds) =>
        jobIds.Split(Separator, StringSplitOptions.RemoveEmptyEntries).Select(uint.Parse).ToList();
}
