using FFXIVClientStructs.FFXIV.Client.UI.Agent;

namespace HaveWeMet;

public static class PartyFinderObjectives
{
    #region Methods

    public static string? Name(int? objective)
    {
        return (AgentLookingForGroup.Objective?)objective switch
        {
            AgentLookingForGroup.Objective.DutyCompletion => "Duty Completion",
            AgentLookingForGroup.Objective.Practice => "Practice",
            AgentLookingForGroup.Objective.Loot => "Loot",
            _ => null,
        };
    }

    #endregion
}
