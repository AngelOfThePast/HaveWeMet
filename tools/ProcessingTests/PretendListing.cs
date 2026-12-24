using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using HaveWeMet;

namespace ProcessingTests;

public static class PretendListing
{
    public static PartyFinderListing For(ulong leader_content_id, uint territory_id)
    {
        var dutyId = Sheets.ContentFinderSheet.First(d => d.TerritoryType.RowId == territory_id).RowId;
        return new PartyFinderListing(leader_content_id + territory_id, leader_content_id, AgentLookingForGroup.DutyCategory.HighEndDuty, dutyId, 0, 0, "Made up for testing");
    }
}
