namespace HwmLint;

public abstract class Rule
{
    #region Properties

    public string Name { get; }

    public bool CanFix { get; }

    #endregion

    #region Constructors

    protected Rule(string rule_name, bool can_fix)
    {
        this.Name = rule_name;
        this.CanFix = can_fix;
    }

    #endregion

    #region Methods

    public abstract IEnumerable<TextSpan> Find(FileContext file);

    public virtual Task<SourceText> Fix(FileContext file)
    {
        throw new NotSupportedException($"{this.Name} has no fixer.");
    }

    #endregion
}
