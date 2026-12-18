namespace HaveWeMet.Domain.Common;

public static class PlayerKeyBuilder
{
    #region Methods

    public static string Build(string name, uint worldId) =>
        string.Concat(name.Replace(' ', '_').ToUpperInvariant(), "_", worldId);

    #endregion
}
