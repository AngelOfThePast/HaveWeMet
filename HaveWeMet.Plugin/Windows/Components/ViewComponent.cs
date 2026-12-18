using HaveWeMet.Domain;
using HaveWeMet.Models;

namespace HaveWeMet.Windows.Components;

public abstract class ViewComponent
{
    #region Fields

    protected readonly PluginConfig Config;

    #endregion

    #region Constructors

    protected ViewComponent()
    {
        Config = ServiceContext.ConfigService.GetConfig();
    }

    #endregion

    #region Methods

    public abstract void Draw();

    #endregion
}
