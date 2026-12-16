namespace HaveWeMet.Models;

public sealed record Interaction(int Id, long Created, int EncounterId, int PlayerId, InteractionKind Kind, uint EmoteId, bool IsFromYou, bool IsMessageHidden, bool IsUntargeted, int? TargetPlayerId, uint TerritoryId, int? Ward);
