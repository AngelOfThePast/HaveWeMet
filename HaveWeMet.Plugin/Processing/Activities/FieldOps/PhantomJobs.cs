using System;
using System.Collections.Generic;
using System.Linq;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public static class PhantomJobs
{
    #region Fields

    private const int CodeLetters = 3;

    #endregion

    #region Properties

    private static string[] Codes { get; } =
    [
        "pFRL", "pKNT", "pBSK", "pMNK", "pRNG", "pSAM", "pBRD", "pGEO", "pTMG", "pCAN", "pCHM", "pORC",
        "pTHF", "pMKN", "pGLD", "pDNC", "pNIN", "pWHM", "pBLM", "pDRG", "pSMN", "pBLU", "pRDM", "pNEC",
    ];

    private static Lazy<Dictionary<uint, PhantomJob>> ByStatusId { get; } = new(Build);

    #endregion

    #region Answers

    public static uint? Of(IEnumerable<uint> status_ids)
    {
        return status_ids.Select(s => ByStatusId.Value.GetValueOrDefault(s)?.Id)
                         .FirstOrDefault(i => i != null);
    }

    public static PhantomJob? Get(uint phantom_job_id)
    {
        return ByStatusId.Value.Values.FirstOrDefault(j => j.Id == phantom_job_id);
    }

    public static void EnsureTag(uint phantom_job_id) => ServiceContext.TagService.GetOrCreateDefaultTag(TagType.PhantomJob, phantom_job_id);

    public static string Code(uint phantom_job_id)
    {
        return phantom_job_id < Codes.Length ? Codes[phantom_job_id] : CodeFromName(phantom_job_id);
    }

    private static string CodeFromName(uint phantom_job_id)
    {
        var englishName = Plugin.DataManager.GetExcelSheet<MKDSupportJob>().GetRowOrDefault(phantom_job_id)?.NameEnglish.ExtractText();
        if (string.IsNullOrWhiteSpace(englishName))
        {
            return $"p{phantom_job_id}";
        }

        var lastWord = englishName.Split(' ', StringSplitOptions.RemoveEmptyEntries)[^1];
        return $"p{lastWord[..Math.Min(CodeLetters, lastWord.Length)].ToUpperInvariant()}";
    }

    private static Dictionary<uint, PhantomJob> Build()
    {
        var jobIdsByName = Plugin.DataManager.GetExcelSheet<MKDSupportJob>().Select(j => (j.RowId, Name: j.Name.ExtractText()))
                                                                            .Where(j => j.Name.Length > 0)
                                                                            .DistinctBy(j => j.Name)
                                                                            .ToDictionary(j => j.Name, j => j.RowId);
        return Plugin.DataManager.GetExcelSheet<Status>().Select(s => (Status: s, Name: s.Name.ExtractText()))
                                                         .Where(e => jobIdsByName.ContainsKey(e.Name))
                                                         .ToDictionary(e => e.Status.RowId, e => new PhantomJob(jobIdsByName[e.Name], e.Status.RowId, e.Name, e.Status.Icon));
    }

    #endregion
}

public sealed record PhantomJob(uint Id, uint StatusId, string Name, uint IconId);
