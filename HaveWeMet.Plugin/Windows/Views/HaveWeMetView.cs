using Dalamud.Bindings.ImGui;

namespace HaveWeMet;

public abstract class HaveWeMetView : WindowEx
{
    #region Fields

    protected new readonly PluginConfig Config;

    #endregion

    #region Constructors

    protected HaveWeMetView(string window_name, PluginConfig config, ImGuiWindowFlags flags = ImGuiWindowFlags.None) : base(window_name, config, flags)
    {
        this.Config = config;
    }

    #endregion
}
