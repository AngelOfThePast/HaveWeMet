using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20270122120000)]
public class M051_DropPlayerConfigVisibility : FluentMigrator.Migration
{
    public override void Up()
    {
        Execute.Sql("ALTER TABLE player_config DROP COLUMN visibility_type");
    }

    public override void Down()
    {
    }
}
