namespace HaveWeMet.Models.Structs;

public struct ConfigValue<T>
{
    #region Fields

    public InheritOverride InheritOverride;
    public T Value;

    #endregion

    #region Constructors

    public ConfigValue(InheritOverride inheritOverride, T value)
    {
        InheritOverride = inheritOverride;
        Value = value;
    }

    #endregion
}
