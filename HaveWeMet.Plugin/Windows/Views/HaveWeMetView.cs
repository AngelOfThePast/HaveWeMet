using Dalamud.Bindings.ImGui;
using HaveWeMet.Models;
using HaveWeMet.Windows.Main;

namespace HaveWeMet.Windows.Views;

public abstract class HaveWeMetView : WindowEx
{
    protected new readonly PluginConfig Config;

    protected HaveWeMetView(string name, PluginConfig config, ImGuiWindowFlags flags = ImGuiWindowFlags.None) : base(name, config, flags)
    {
        Config = config;
    }
}
