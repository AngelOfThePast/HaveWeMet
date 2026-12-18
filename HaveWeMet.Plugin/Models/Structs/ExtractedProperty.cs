namespace HaveWeMet.Models.Structs;

public struct ExtractedProperty<T>
{
    #region Fields

    public PlayerConfigType PlayerConfigType;
    public T PropertyValue;
    public int CategoryId;

    #endregion
}
