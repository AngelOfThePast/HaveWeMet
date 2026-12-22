namespace HaveWeMet;

public struct InheritableSetting<T>
{
    #region Fields

    public InheritOverride InheritOverride;
    public T Value;

    #endregion

    #region Constructors

    public InheritableSetting(InheritOverride inherit_override, T value)
    {
        this.InheritOverride = inherit_override;
        this.Value = value;
    }

    #endregion
}
