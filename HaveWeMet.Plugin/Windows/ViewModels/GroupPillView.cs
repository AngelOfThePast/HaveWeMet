
namespace HaveWeMet;

public record GroupPillView(Group ShownGroup, bool IsPlayerAdded, string InheritedSourceText, bool CanBecomePlayerAdded)
{
    #region Properties

    public bool IsInherited => this.InheritedSourceText.Length > 0;

    #endregion
}
