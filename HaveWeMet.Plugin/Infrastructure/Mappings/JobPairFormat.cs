using System;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public static class JobPairFormat
{
    #region Fields

    private const char Separator = ',';
    private const char PairSeparator = ':';

    #endregion

    #region Methods

    public static string Format(JobPair pair)
    {
        return $"{pair.JobId}{PairSeparator}{pair.PhantomJobId}";
    }

    public static string Join(IEnumerable<JobPair> pairs)
    {
        return string.Join(Separator, pairs.Select(Format));
    }

    public static List<JobPair> Parse(string pairs_text)
    {
        return pairs_text.Split(Separator, StringSplitOptions.RemoveEmptyEntries).Select(ParsePair)
                                                                                 .OfType<JobPair>()
                                                                                 .ToList();
    }

    public static string Append(string column)
    {
        return $"{column} = CASE WHEN {column} = '' THEN @pair ELSE {column} || '{Separator}' || @pair END";
    }

    public static string IsNew(string column)
    {
        return $"('{Separator}' || {column} || '{Separator}') NOT LIKE ('%{Separator}' || @pair || '{Separator}%')";
    }

    private static JobPair? ParsePair(string pair_text)
    {
        var parts = pair_text.Split(PairSeparator);
        return parts.Length == 2 &&
               uint.TryParse(parts[0], out var jobId) &&
               uint.TryParse(parts[1], out var phantomJobId)
            ? new JobPair(jobId, phantomJobId)
            : null;
    }

    #endregion
}
