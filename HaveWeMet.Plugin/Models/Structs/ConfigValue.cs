namespace HaveWeMet;

public struct ConfigValue<T>
{
    #region Fields

    public InheritOverride InheritOverride;
    public T Value;

    #endregion

    #region Constructors

    public ConfigValue(InheritOverride inheritOverride, T value)
    {
        this.InheritOverride = inheritOverride;
        this.Value = value;
    }

    #endregion
}
