using System.Linq;
using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20270126120000)]
public class M055_ContentSeenMinimums : FluentMigrator.Migration
{
    #region Fields

    private const int AlwaysHide = int.MaxValue;
    private static readonly int[] SeenMinimums = [1, 2, 3, 5, 10, 25];

    #endregion

    #region Methods

    public override void Up()
    {
        var value = SeenMinimums.Aggregate(Replacing("value", true, "null", AlwaysHide), ReplacingMinimum);
        Execute.Sql($"INSERT OR REPLACE INTO configs (key, value) SELECT 'ContentSeenMinimums', {value} FROM configs WHERE key = 'ContentListFilters'");
        Execute.Sql("DELETE FROM configs WHERE key = 'ContentListFilters'");
    }

    public override void Down()
    {
    }

    private static string ReplacingMinimum(string source, int minimum) =>
        Replacing(Replacing(source, true, minimum.ToString(), AlwaysHide), false, minimum.ToString(), minimum);

    private static string Replacing(string source, bool hidesSeenOnlyHere, string oldMinimum, int newMinimum) =>
        $"REPLACE({source}, '{{\"HideSeenOnlyHere\":{(hidesSeenOnlyHere ? "true" : "false")},\"SeenMinimum\":{oldMinimum},\"HasSettings\":true}}', '{newMinimum}')";

    #endregion
}
