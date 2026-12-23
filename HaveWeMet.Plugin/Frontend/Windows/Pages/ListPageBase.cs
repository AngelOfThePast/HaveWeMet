namespace HaveWeMet;

public abstract class ListPageBase : ScreenBase
{
    #region Properties

    protected IMainPresenter Presenter { get; }
    protected ConfirmPrompt DeletePrompt { get; }

    public abstract MainListMode Mode { get; }

    #endregion

    #region Constructors

    protected ListPageBase(IMainPresenter presenter, string delete_prompt_id)
    {
        this.Presenter = presenter;
        this.DeletePrompt = new ConfirmPrompt(delete_prompt_id);
    }

    #endregion

    #region Actions

    public virtual void Invalidate() { }

    #endregion
}
