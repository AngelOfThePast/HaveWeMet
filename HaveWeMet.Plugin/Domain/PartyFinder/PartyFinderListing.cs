using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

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
        if (this.DutyId == 0)
        {
            return false;
        }

        if (this.Category == AgentLookingForGroup.DutyCategory.DeepDungeons)
        {
            return IsForDeepDungeon(territoryId);
        }

        return (this.Category & SingleDutyCategories) != 0 && this.DutyTerritory() == territoryId;
    }

    private static bool IsForDeepDungeon(uint territoryId) => DeepDungeonSets.Of(territoryId) != null;

    private uint DutyTerritory() =>
        Plugin.DataManager.GetExcelSheet<ContentFinderCondition>().GetRowOrDefault(this.DutyId)?.TerritoryType.RowId ?? 0;

    #endregion
}
