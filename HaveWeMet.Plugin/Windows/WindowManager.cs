using Dalamud.Interface.Windowing;

namespace HaveWeMet;

/// <summary>
/// Wrapper for WindowSystem using implementations to simplify ImGui windowing.
/// </summary>
public class WindowManager
{
    #region Fields

    private readonly WindowSystem WindowSystem;

    #endregion

    #region Properties

    private bool IsEnabled { get; set; }

    #endregion

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="WindowManager" /> class.
    /// </summary>
    public WindowManager()
    {
        this.WindowSystem = new WindowSystem(Plugin.PluginInterface.InternalName);
        Plugin.PluginInterface.UiBuilder.Draw += this.Draw;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Enable windows.
    /// </summary>
    public void Enable()
    {
        foreach (var window in this.WindowSystem.Windows)
        {
            var windowEx = (WindowEx)window;
            windowEx.Initialize();
        }

        this.IsEnabled = true;
    }

    /// <summary>
    /// Disable windows.
    /// </summary>
    public void Disable()
    {
        this.IsEnabled = false;
    }

    /// <summary>
    /// Add a window to this <see cref="Dalamud.Interface.Windowing.WindowSystem" />.
    /// </summary>
    /// <param name="newWindows">The window(s) to add.</param>
    public void AddWindows(params Window[] new_windows)
    {
        foreach (var window in new_windows)
        {
            this.WindowSystem.AddWindow(window);
        }
    }

    /// <summary>
    /// Remove window to this <see cref="Dalamud.Interface.Windowing.WindowSystem" />.
    /// </summary>
    /// <param name="windows">The window(s) to remove.</param>
    public void RemoveWindows(params Window[] windows)
    {
        foreach (var window in windows)
        {
            this.WindowSystem.RemoveWindow(window);
        }
    }

    /// <summary>
    /// Clean up windows and events.
    /// </summary>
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
