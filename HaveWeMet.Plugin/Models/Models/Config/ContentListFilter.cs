namespace HaveWeMet.Models;

public class ContentListFilter
{
    public bool HideSeenOnlyHere;
    public int? SeenMinimum;

    public bool HasSettings => HideSeenOnlyHere || SeenMinimum != null;
}
