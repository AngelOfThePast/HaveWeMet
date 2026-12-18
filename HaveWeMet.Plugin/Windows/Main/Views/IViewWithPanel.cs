
namespace HaveWeMet;

public interface IViewWithPanel
{
    void TogglePanel(PanelType panel_type);

    void HidePanel();

    void ShowPanel(PanelType panel_type);
}
