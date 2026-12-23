using Dalamud.Bindings.ImGui;

namespace HaveWeMet;

public abstract class MainWindowBase : WindowBase
{
    #region Properties

    protected new PluginConfig Config { get; }

    #endregion

    #region Constructors

    protected MainWindowBase(string window_name, PluginConfig config, ImGuiWindowFlags flags = ImGuiWindowFlags.None) : base(window_name, config, flags)
    {
        this.Config = config;
    }

    #endregion
}
