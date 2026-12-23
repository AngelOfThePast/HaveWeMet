using FluentMigrator;

namespace HaveWeMet;

[Migration(20270217120000)]
public class M071_UnusedLeftovers : FluentMigrator.Migration
{
    #region Up and Down

    public override void Up()
    {
        this.Execute.Sql("DROP TABLE IF EXISTS archive_records");
        this.Execute.Sql("DELETE FROM configs WHERE key = 'IsWindowCombined'");
    }

    public override void Down()
    {
    }

    #endregion
}
