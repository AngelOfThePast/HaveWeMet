namespace HaveWeMet;

public abstract class ComponentBase
{
    #region Properties

    protected PluginConfig Config { get; }

    #endregion

    #region Constructors

    protected ComponentBase()
    {
        this.Config = ServiceContext.ConfigService.GetConfig();
    }

    #endregion

    #region Drawing

    public abstract void Draw();

    #endregion
}
