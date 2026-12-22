using Dalamud.Interface.Windowing;

namespace HaveWeMet;

public class WindowManager
{
    #region Fields

    private readonly WindowSystem WindowSystem;

    #endregion

    #region Properties

    private bool IsEnabled { get; set; }

    #endregion

    #region Constructors

    public WindowManager()
    {
        this.WindowSystem = new WindowSystem(Plugin.PluginInterface.InternalName);
        Plugin.PluginInterface.UiBuilder.Draw += this.Draw;
    }

    #endregion

    #region Methods

    public void Enable()
    {
        foreach (var window in this.WindowSystem.Windows)
        {
            var enabledWindow = (WindowBase)window;
            enabledWindow.Initialize();
        }

        this.IsEnabled = true;
    }

    public void Disable()
    {
        this.IsEnabled = false;
    }

    public void AddWindows(params Window[] new_windows)
    {
        foreach (var newWindow in new_windows)
        {
            this.WindowSystem.AddWindow(newWindow);
        }
    }

    public void RemoveWindows(params Window[] windows)
    {
        foreach (var removedWindow in windows)
        {
            this.WindowSystem.RemoveWindow(removedWindow);
        }
    }

    public void Dispose()
    {
        this.Disable();
        Plugin.PluginInterface.UiBuilder.Draw -= this.Draw;
        this.WindowSystem.RemoveAllWindows();
    }

    private void Draw()
    {
        if (!this.IsEnabled)
        {
            return;
        }

        Plugin.Glass.BeginFrame();
        this.WindowSystem.Draw();
        Plugin.Glass.EndFrame();
    }

    #endregion
}
