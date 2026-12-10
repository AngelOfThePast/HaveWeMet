using FFXIVClientStructs.FFXIV.Client.UI.Agent;

namespace HaveWeMet.Domain;

public static class PartyFinderObjectives
{
    public static string? Name(int? objective) => (AgentLookingForGroup.Objective?)objective switch
    {
        AgentLookingForGroup.Objective.DutyCompletion => "Duty Completion",
        AgentLookingForGroup.Objective.Practice => "Practice",
        AgentLookingForGroup.Objective.Loot => "Loot",
        _ => null,
    };
}
