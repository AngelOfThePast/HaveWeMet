namespace HaveWeMet;

public static class PlayerKeyBuilder
{
    #region Methods

    public static string Build(string player_name, uint world_id)
    {
        return string.Concat(player_name.Replace(' ', '_').ToUpperInvariant(), "_", world_id);
    }

    #endregion
}
