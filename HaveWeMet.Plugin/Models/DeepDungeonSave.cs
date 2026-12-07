namespace HaveWeMet.Models;

public sealed record DeepDungeonSave(int Id, ulong ContentId, uint DeepDungeonId, int LastSet, string Party, string Poms, bool Active, int EncounterId);
