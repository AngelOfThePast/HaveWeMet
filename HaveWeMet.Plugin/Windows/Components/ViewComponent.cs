
namespace HaveWeMet;

public abstract class ViewComponent
{
    #region Fields

    protected readonly PluginConfig Config;

    #endregion

    #region Constructors

    protected ViewComponent()
    {
        this.Config = ServiceContext.ConfigService.GetConfig();
    }

    #endregion

    #region Methods

    public abstract void Draw();

    #endregion
}
