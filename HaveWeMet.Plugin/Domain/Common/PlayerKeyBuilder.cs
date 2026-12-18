namespace HaveWeMet;

public static class PlayerKeyBuilder
{
    #region Methods

    public static string Build(string name, uint world_id)
    {
        return string.Concat(name.Replace(' ', '_').ToUpperInvariant(), "_", world_id);
    }

    #endregion
}
