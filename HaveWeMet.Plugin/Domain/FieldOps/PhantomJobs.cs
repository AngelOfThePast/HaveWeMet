using System;
using System.Collections.Generic;
using System.Linq;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public sealed record PhantomJob(uint Id, uint StatusId, string Name, uint IconId);

public static class PhantomJobs
{
    #region Fields

    private static readonly string[] Codes =
    [
        "pFRL", "pKNT", "pBSK", "pMNK", "pRNG", "pSAM", "pBRD", "pGEO", "pTMG", "pCAN", "pCHM", "pORC",
        "pTHF", "pMKN", "pGLD", "pDNC", "pNIN", "pWHM", "pBLM", "pDRG", "pSMN", "pBLU", "pRDM", "pNEC",
    ];
    private static readonly Lazy<Dictionary<uint, PhantomJob>> ByStatusId = new(Build);

    #endregion

    #region Methods

    public static uint? Of(IEnumerable<uint> status_ids)
    {
        foreach (var statusId in status_ids)
        {
            if (ByStatusId.Value.TryGetValue(statusId, out var job))
            {
                return job.Id;
            }
        }

        return null;
    }

    public static PhantomJob? Get(uint phantom_job_id)
    {
        return ByStatusId.Value.Values.FirstOrDefault(j => j.Id == phantom_job_id);
    }

    public static void EnsureTag(uint phantom_job_id)
    {
        ServiceContext.TagService.GetOrCreateDefaultTag(TagType.PhantomJob, phantom_job_id);
    }

    public static string Code(uint phantom_job_id)
    {
        return phantom_job_id < Codes.Length ? Codes[phantom_job_id] : $"p{phantom_job_id}";
    }

    private static Dictionary<uint, PhantomJob> Build()
    {
        var jobIdsByName = Plugin.DataManager.GetExcelSheet<MKDSupportJob>().ToDictionary(j => j.Name.ExtractText(), j => j.RowId);
        return Plugin.DataManager.GetExcelSheet<Status>()
            .Select(s => (status: s, Name: s.Name.ExtractText()))
            .Where(e => jobIdsByName.ContainsKey(e.Name))
            .ToDictionary(e => e.status.RowId, e => new PhantomJob(jobIdsByName[e.Name], e.status.RowId, e.Name, e.status.Icon));
    }

    #endregion
}
