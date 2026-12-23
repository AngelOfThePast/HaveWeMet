namespace HaveWeMet;

public abstract class ScreenBase
{
    #region Properties

    protected PluginConfig Config { get; }

    #endregion

    #region Constructors

    protected ScreenBase()
    {
        this.Config = ServiceContext.ConfigService.GetConfig();
    }

    #endregion

    #region Drawing

    public abstract void Draw();

    #endregion
}
