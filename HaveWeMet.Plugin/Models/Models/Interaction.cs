namespace HaveWeMet.Models;

public sealed record Interaction(int Id, long Created, int EncounterId, int PlayerId, InteractionKind Kind, uint EmoteId, bool IsFromYou, bool IsMessageHidden, uint TerritoryId, int? Ward);
