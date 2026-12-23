using System.Linq;
using FluentMigrator;

namespace HaveWeMet;

[Migration(20270126120000)]
public class M055_ContentSeenMinimums : FluentMigrator.Migration
{
    #region Fields

    private const int AlwaysHide = int.MaxValue;

    #endregion

    #region Properties

    private static int[] SeenMinimums { get; } = [1, 2, 3, 5, 10, 25];

    #endregion

    #region Up and Down

    public override void Up()
    {
        var value = SeenMinimums.Aggregate(Replacing("value", true, "null", AlwaysHide), ReplacingMinimum);
        this.Execute.Sql($"INSERT OR REPLACE INTO configs (key, value) SELECT 'ContentSeenMinimums', {value} FROM configs WHERE key = 'ContentListFilters'");
        this.Execute.Sql("DELETE FROM configs WHERE key = 'ContentListFilters'");
    }

    public override void Down()
    {
    }

    private static string ReplacingMinimum(string source, int minimum)
    {
        return Replacing(Replacing(source, true, minimum.ToString(), AlwaysHide), false, minimum.ToString(), minimum);
    }

    private static string Replacing(string source, bool hides_seen_only_here, string old_minimum, int new_minimum)
    {
        return $"REPLACE({source}, '{{\"HideSeenOnlyHere\":{(hides_seen_only_here ? "true" : "false")},\"SeenMinimum\":{old_minimum},\"HasSettings\":true}}', '{new_minimum}')";
    }

    #endregion
}
