using Dalamud.Interface.Utility;
using HaveWeMet.Domain;

namespace HaveWeMet.Windows.Main;

public static class PlayerListLayout
{
    #region Fields

    public const float RailWidth = 40f;
    public const float MinimumPanelWidth = 205f;
    public const float MinimumRightPanelWidth = 200f;
    public const float MinimumWindowHeight = 120f;
    public const float LargestWindowSize = 10000f;
    private const float LeftPanelPadding = 16f;
    public const float MinimumWindowWidth = MinimumPanelWidth + LeftPanelPadding + RailWidth;

    #endregion

    #region Properties

    public static float PanelWidth => ServiceContext.ConfigService.GetConfig().LeftPanelWidth * ImGuiHelpers.GlobalScale;

    public static float ListOnlyWindowWidth => ServiceContext.ConfigService.GetConfig().LeftPanelWidth + LeftPanelPadding + RailWidth;

    #endregion
}
