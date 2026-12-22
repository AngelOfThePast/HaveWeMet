namespace HaveWeMet;

public struct ResolvedSetting<T>
{
    #region Fields

    public PlayerConfigType PlayerConfigType;
    public T PropertyValue;
    public int CategoryId;

    #endregion
}
