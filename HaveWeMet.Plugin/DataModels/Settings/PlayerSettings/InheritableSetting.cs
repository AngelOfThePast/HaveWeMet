namespace HaveWeMet;

public struct InheritableSetting<T>
{
    #region Properties

    public InheritOverride InheritOverride { get; set; }
    public T Value { get; set; }

    #endregion

    #region Constructors

    public InheritableSetting(InheritOverride inherit_override, T value)
    {
        this.InheritOverride = inherit_override;
        this.Value = value;
    }

    #endregion
}
