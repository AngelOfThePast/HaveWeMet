namespace HaveWeMet;

public interface IPluginConfig
{
    int Id { get; set; }

    long Created { get; set; }

    long Updated { get; set; }

    bool IsPluginEnabled { get; set; }

    bool IsWindowSizeLocked { get; set; }

    bool IsWindowPositionLocked { get; set; }

    bool OnlyShowWindowWhenLoggedIn { get; set; }
}
