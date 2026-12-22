
namespace HaveWeMet;

public interface IWindowWithPanel
{
    void TogglePanel(PanelType panel_type);

    void HidePanel();

    void ShowPanel(PanelType panel_type);
}
