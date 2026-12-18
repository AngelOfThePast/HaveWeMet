using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20261219120000)]
public class M025_MoveClearedLookToDutyDefaults : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Execute.Sql("""
            INSERT OR REPLACE INTO configs (key, value)
            SELECT 'DutyClearDefaults', json_object(
                'ClearedDutyColorId', (SELECT CAST(value AS INTEGER) FROM configs WHERE key = 'ClearedColorId'),
                'ClearedDutyIcon', json((SELECT value FROM configs WHERE key = 'ClearedIcon')))
            WHERE EXISTS (SELECT 1 FROM configs WHERE key IN ('ClearedColorId', 'ClearedIcon'));
            """);
        Execute.Sql("DELETE FROM configs WHERE key IN ('ClearedColorId', 'ClearedIcon');");
    }

    public override void Down()
    {
    }

    #endregion
}
