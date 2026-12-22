// ReSharper disable InconsistentNaming
namespace HaveWeMet;

public interface IHaveWeMetAPI
{
    public int APIVersion { get; }

    // Gives back "name worldId", or the name and world passed in when the player isn't known.
    public string GetPlayerCurrentNameWorld(string player_name, uint world_id);

    public string GetPlayerNotes(string player_name, uint world_id);

    // Each entry is a player's current (name, world id) and every earlier (name, world id).
    public ((string, uint), (string, uint)[])[] GetAllPlayerNameWorldHistories();
}
