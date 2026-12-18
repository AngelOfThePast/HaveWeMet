
namespace HaveWeMet;

public interface IViewWithPanel
{
    void TogglePanel(PanelType panelType);

    void HidePanel();

    void ShowPanel(PanelType panelType);
}
