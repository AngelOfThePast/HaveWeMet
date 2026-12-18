using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20270127120000)]
public class M056_TimesSeenSwitches : FluentMigrator.Migration
{
    #region Fields

    private const int AlwaysHide = int.MaxValue;
    private const int HighestMinimum = 9999;
    private const string HasContentMinimums = "EXISTS (SELECT 1 FROM configs WHERE key = 'ContentSeenMinimums' AND value LIKE '%:%')";
    private const string HasDefaultMinimum = "EXISTS (SELECT 1 FROM configs WHERE key = 'HideSeenFewerThan' AND CAST(value AS INTEGER) > 1)";

    #endregion

    #region Methods

    public override void Up()
    {
        Execute.Sql($"UPDATE configs SET value = REPLACE(value, '{AlwaysHide}', '{HighestMinimum}') WHERE key = 'ContentSeenMinimums'");
        Execute.Sql($"INSERT OR REPLACE INTO configs (key, value) SELECT 'FilterByTimesSeen', 'True' WHERE {HasContentMinimums} OR {HasDefaultMinimum}");
        Execute.Sql($"INSERT OR REPLACE INTO configs (key, value) SELECT 'FilterTimesSeenByContent', 'True' WHERE {HasContentMinimums}");
    }

    public override void Down()
    {
    }

    #endregion
}
