using FFXIVClientStructs.FFXIV.Client.UI.Agent;

namespace HaveWeMet;

public static class PartyFinderObjectives
{
    #region Answers

    public static string? Name(int? objective)
    {
        return (AgentLookingForGroup.Objective?)objective switch
        {
            AgentLookingForGroup.Objective.DutyCompletion => Language.DutyCompletionObjective,
            AgentLookingForGroup.Objective.Practice => Language.PracticeObjective,
            AgentLookingForGroup.Objective.Loot => Language.LootObjective,
            _ => null,
        };
    }

    #endregion
}
