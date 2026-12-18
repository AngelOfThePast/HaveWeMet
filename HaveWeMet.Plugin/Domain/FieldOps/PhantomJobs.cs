using System;
using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Models;
using Lumina.Excel.Sheets;

namespace HaveWeMet.Domain;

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

    public static uint? Of(IEnumerable<uint> statusIds)
    {
        foreach (var statusId in statusIds)
        {
            if (ByStatusId.Value.TryGetValue(statusId, out var job))
            {
                return job.Id;
            }
        }

        return null;
    }

    public static PhantomJob? Get(uint phantomJobId) => ByStatusId.Value.Values.FirstOrDefault(job => job.Id == phantomJobId);

    public static void EnsureTag(uint phantomJobId) => ServiceContext.TagService.GetOrCreateDefaultTag(TagType.PhantomJob, phantomJobId);

    public static string Code(uint phantomJobId) => phantomJobId < Codes.Length ? Codes[phantomJobId] : $"p{phantomJobId}";

    private static Dictionary<uint, PhantomJob> Build()
    {
        var jobIdsByName = Plugin.DataManager.GetExcelSheet<MKDSupportJob>().ToDictionary(job => job.Name.ExtractText(), job => job.RowId);
        return Plugin.DataManager.GetExcelSheet<Status>()
            .Select(status => (status, Name: status.Name.ExtractText()))
            .Where(entry => jobIdsByName.ContainsKey(entry.Name))
            .ToDictionary(entry => entry.status.RowId, entry => new PhantomJob(jobIdsByName[entry.Name], entry.status.RowId, entry.Name, entry.status.Icon));
    }

    #endregion
}
