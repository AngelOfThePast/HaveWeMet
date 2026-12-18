using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20270129120000)]
public class M058_PasserbyWithoutNone : FluentMigrator.Migration
{
    #region Fields

    private const string LimitKeys = "key IN ('OverworldEncounters', 'OverworldAreas')";

    #endregion

    #region Methods

    public override void Up()
    {
        Execute.Sql($"UPDATE configs SET value = 'False' WHERE key = 'TrackPassersby' AND EXISTS (SELECT 1 FROM configs WHERE {LimitKeys} AND value = '0')");
        Execute.Sql($"UPDATE configs SET value = CAST(MAX(CAST(value AS INTEGER) - 1, 0) AS TEXT) WHERE {LimitKeys}");
    }

    public override void Down()
    {
    }

    #endregion
}
