using FluentMigrator;

namespace HaveWeMet;

[Migration(20270122120000)]
public class M051_DropPlayerConfigVisibility : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        this.Execute.Sql("ALTER TABLE player_config DROP COLUMN visibility_type");
    }

    public override void Down()
    {
    }

    #endregion
}
