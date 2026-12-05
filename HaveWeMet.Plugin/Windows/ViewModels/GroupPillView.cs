using HaveWeMet.Models;

namespace HaveWeMet.Windows.ViewModels;

public record GroupPillView(Category Category, bool IsPlayerAdded, string InheritedSourceText, bool CanBecomePlayerAdded)
{
    public bool IsInherited => InheritedSourceText.Length > 0;
}
