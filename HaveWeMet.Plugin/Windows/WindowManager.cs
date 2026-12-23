using System.Linq;
using Dalamud.Interface.Windowing;

namespace HaveWeMet;

public class WindowManager
{
    #region Properties

    private WindowSystem OpenWindows { get; }
    private bool IsEnabled { get; set; }

    #endregion

    #region Constructors

    public WindowManager()
    {
        this.OpenWindows = new WindowSystem(Plugin.PluginInterface.InternalName);
        Plugin.PluginInterface.UiBuilder.Draw += this.Draw;
    }

    #endregion

    #region Start and Stop

    public void Enable()
    {
        foreach (var addedWindow in this.OpenWindows.Windows.Cast<WindowBase>())
        {
            addedWindow.Initialize();
        }

        this.IsEnabled = true;
    }

    public void Dispose()
    {
        this.IsEnabled = false;
        Plugin.PluginInterface.UiBuilder.Draw -= this.Draw;
        this.OpenWindows.RemoveAllWindows();
    }

    #endregion

    #region Drawing

    private void Draw()
    {
        if (this.IsEnabled)
        {
            Plugin.Glass.BeginFrame();
            this.OpenWindows.Draw();
            Plugin.Glass.EndFrame();
        }
    }

    #endregion

    #region Actions

    public void AddWindow(Window new_window) => this.OpenWindows.AddWindow(new_window);

    #endregion
}
