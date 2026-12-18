using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using Lumina.Excel.Sheets;

namespace HaveWeMet.Domain;

public sealed record PartyFinderListing(ulong ListingId, ulong LeaderContentId, AgentLookingForGroup.DutyCategory Category, uint DutyId, int Objective, PartyFinderTag Tags, string Message)
{
    #region Fields

    private const AgentLookingForGroup.DutyCategory SingleDutyCategories =
        AgentLookingForGroup.DutyCategory.Dungeons |
        AgentLookingForGroup.DutyCategory.GuildQuests |
        AgentLookingForGroup.DutyCategory.Trials |
        AgentLookingForGroup.DutyCategory.Raids |
        AgentLookingForGroup.DutyCategory.HighEndDuty |
        AgentLookingForGroup.DutyCategory.PvP |
        AgentLookingForGroup.DutyCategory.FieldOperations |
        AgentLookingForGroup.DutyCategory.VCDungeonFinder;

    #endregion

    #region Methods

    public bool IsFor(uint territoryId)
    {
        if (DutyId == 0)
        {
            return false;
        }

        if (Category == AgentLookingForGroup.DutyCategory.DeepDungeons)
        {
            return IsForDeepDungeon(territoryId);
        }

        return (Category & SingleDutyCategories) != 0 && DutyTerritory() == territoryId;
    }

    private static bool IsForDeepDungeon(uint territoryId) => DeepDungeonSets.Of(territoryId) != null;

    private uint DutyTerritory() =>
        Plugin.DataManager.GetExcelSheet<ContentFinderCondition>().GetRowOrDefault(DutyId)?.TerritoryType.RowId ?? 0;

    #endregion
}
