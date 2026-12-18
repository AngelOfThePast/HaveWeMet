using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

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

    public static int? EarlierVisit(int encounter_id)
    {
        return FindMergeable(PlayerEncounterService.GetEncounterListRows()).TryGetValue(encounter_id, out var earlierId) ? earlierId : null;
    }

    public static void RequestMerge(int later_id, int earlier_id)
    {
        Requested = new VisitMerge(later_id, earlier_id);
    }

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
        foreach (var encounter in encounters.Where(r => LocationTypeExtension.IsDutyTerritory((uint)r.territory_type_id))
                                            .OrderBy(r => r.created))
        {
            var isVisit = DutyCategories.IsFieldOpVisit((uint)encounter.territory_type_id);
            var place = (encounter.territory_type_id, encounter.your_content_id);
            if (isVisit &&
                lastVisits.TryGetValue(place, out var earlier) &&
                IsShortGap(earlier, encounter))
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

    private static void Merge(int later_id, int earlier_id)
    {
        if (ServiceContext.EncounterService.CurrentEncounter?.Id == later_id)
        {
            ServiceContext.EncounterService.FoldInto(earlier_id);
            ServiceContext.FieldOpService.MoveOpenEvent(earlier_id);
            return;
        }

        if (EncounterService.GetEncounter(later_id) is not { } later ||
            EncounterService.GetEncounter(earlier_id) is not { } earlier)
        {
            return;
        }

        EncounterFold.Move(later_id, earlier_id);
        EncounterFold.AddYourDetails(later, earlier);
        earlier.Ended = later.Ended;
        EncounterService.UpdateEncounter(earlier);
    }

    private static bool IsShortGap(EncounterListRow earlier, EncounterListRow later)
    {
        return earlier.ended != 0 &&
               later.created - earlier.ended < MaxGapMilliseconds;
    }

    #endregion

    #region Nested Classes

    private sealed record VisitMerge(int LaterId, int EarlierId);

    #endregion
}
