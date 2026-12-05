using HaveWeMet.Data;

namespace HaveWeMet.Windows.ViewModels;

public class PlayerEncounterView
{
    public int Id { get; set; }

    public string Time { get; init; } = null!;

    public string Duration { get; init; } = null!;

    public uint JobId { get; init; }
    public string Job { get; init; } = null!;

    public string Level { get; init; } = null!;

    public string Location { get; init; } = null!;
    public int EncounterId { get; init; }
    public bool Cleared { get; set; }
    public uint TerritoryTypeId { get; init; }
    public string LocationName { get; init; } = string.Empty;
    public LocationType LocationType { get; init; }
    public long CreatedAt { get; init; }
    public string DateTimeText { get; init; } = string.Empty;
}
