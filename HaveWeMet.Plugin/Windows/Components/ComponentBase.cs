
namespace HaveWeMet;

public abstract class ComponentBase
{
    #region Fields

    protected readonly PluginConfig Config;

    #endregion

    #region Constructors

    protected ComponentBase()
    {
        this.Config = ServiceContext.ConfigService.GetConfig();
    }

    #endregion

    #region Methods

    public abstract void Draw();

    #endregion
}
