using HaveWeMet.Models;

namespace HaveWeMet.Windows.ViewModels;

public record GroupPillView(Category Category, bool IsPlayerAdded, string InheritedSourceText, bool CanBecomePlayerAdded)
{
    #region Properties

    public bool IsInherited => InheritedSourceText.Length > 0;

    #endregion
}
