using HaveWeMet.Domain;
using HaveWeMet.Models;

namespace HaveWeMet.Windows.Components;

public abstract class ViewComponent
{
    protected readonly PluginConfig Config;

    protected ViewComponent()
    {
        Config = ServiceContext.ConfigService.GetConfig();
    }

    public abstract void Draw();
}
