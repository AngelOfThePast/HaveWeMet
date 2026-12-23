using FluentMigrator;

namespace HaveWeMet;

[Migration(20261219120000)]
public class M025_MoveClearedLookToDutyDefaults : FluentMigrator.Migration
{
    #region Up and Down

    public override void Up()
    {
        this.Execute.Sql("""
            INSERT OR REPLACE INTO configs (key, value)
            SELECT 'DutyClearDefaults', json_object(
                'ClearedDutyColorId', (SELECT CAST(value AS INTEGER) FROM configs WHERE key = 'ClearedColorId'),
                'ClearedDutyIcon', json((SELECT value FROM configs WHERE key = 'ClearedIcon')))
            WHERE EXISTS (SELECT 1 FROM configs WHERE key IN ('ClearedColorId', 'ClearedIcon'));
            """);
        this.Execute.Sql("DELETE FROM configs WHERE key IN ('ClearedColorId', 'ClearedIcon');");
    }

    public override void Down()
    {
    }

    #endregion
}
