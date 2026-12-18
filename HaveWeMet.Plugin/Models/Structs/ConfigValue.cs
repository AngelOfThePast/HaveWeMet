namespace HaveWeMet;

public struct ConfigValue<T>
{
    #region Fields

    public InheritOverride InheritOverride;
    public T Value;

    #endregion

    #region Constructors

    public ConfigValue(InheritOverride inherit_override, T value)
    {
        this.InheritOverride = inherit_override;
        this.Value = value;
    }

    #endregion
}
