namespace HaveWeMet.Models;

public class EncounterEvent
{
    public int Id { get; init; }

    public int EncounterId { get; init; }

    public EncounterEventType Type { get; init; }

    public uint GameId { get; init; }

    public long Started { get; init; }

    public long Ended { get; init; }

    public int PlayerCount { get; init; }
}
