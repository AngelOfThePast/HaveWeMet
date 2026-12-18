using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Extensions;
using HaveWeMet.Infrastructure;

namespace HaveWeMet.Domain;

public static class FieldOpVisits
{
    #region Fields

    private const long MaxGapMilliseconds = 3600000;
    private static volatile VisitMerge? Requested;

    #endregion

    #region Properties

    public static bool IsMergePending => Requested != null;

    #endregion

    #region Methods

    public static int? EarlierVisit(int encounterId) =>
        FindMergeable(PlayerEncounterService.GetEncounterListRows()).TryGetValue(encounterId, out var earlierId) ? earlierId : null;

    public static void RequestMerge(int laterId, int earlierId) => Requested = new VisitMerge(laterId, earlierId);

    public static void MergeRequested()
    {
        if (Requested is not { } merge)
        {
            return;
        }

        try
        {
            Merge(merge.LaterId, merge.EarlierId);
        }
        finally
        {
            Requested = null;
        }
    }

    private static Dictionary<int, int> FindMergeable(IEnumerable<EncounterListRow> encounters)
    {
        var earlierByLater = new Dictionary<int, int>();
        var lastVisits = new Dictionary<(long TerritoryId, long? ContentId), EncounterListRow>();
        foreach (var encounter in encounters.Where(row => LocationTypeExtension.IsDutyTerritory((uint)row.territory_type_id)).OrderBy(row => row.created))
        {
            var isVisit = DutyCategories.IsFieldOpVisit((uint)encounter.territory_type_id);
            var place = (encounter.territory_type_id, encounter.your_content_id);
            if (isVisit && lastVisits.TryGetValue(place, out var earlier) && IsShortGap(earlier, encounter))
            {
                earlierByLater[encounter.id] = earlier.id;
            }

            var separatesVisits = encounter.has_players != 0;
            if (separatesVisits)
            {
                lastVisits.Clear();
            }

            if (isVisit)
            {
                lastVisits[place] = encounter;
            }
        }

        return earlierByLater;
    }

    private static void Merge(int laterId, int earlierId)
    {
        if (ServiceContext.EncounterService.CurrentEncounter?.Id == laterId)
        {
            ServiceContext.EncounterService.FoldInto(earlierId);
            ServiceContext.FieldOpService.MoveOpenEvent(earlierId);
            return;
        }

        if (EncounterService.GetEncounter(laterId) is not { } later || EncounterService.GetEncounter(earlierId) is not { } earlier)
        {
            return;
        }

        EncounterFold.Move(laterId, earlierId);
        EncounterFold.AddYourDetails(later, earlier);
        earlier.Ended = later.Ended;
        EncounterService.UpdateEncounter(earlier);
    }

    private static bool IsShortGap(EncounterListRow earlier, EncounterListRow later) =>
        earlier.ended != 0 && later.created - earlier.ended < MaxGapMilliseconds;

    #endregion

    #region Nested Classes

    private sealed record VisitMerge(int LaterId, int EarlierId);

    #endregion
}
