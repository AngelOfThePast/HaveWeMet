using Dalamud.Bindings.ImGui;
using HaveWeMet.Models;
using HaveWeMet.Windows.Main;

namespace HaveWeMet.Windows.Views;

public abstract class HaveWeMetView : WindowEx
{
    #region Fields

    protected new readonly PluginConfig Config;

    #endregion

    #region Constructors

    protected HaveWeMetView(string name, PluginConfig config, ImGuiWindowFlags flags = ImGuiWindowFlags.None) : base(name, config, flags)
    {
        Config = config;
    }

    #endregion
}
