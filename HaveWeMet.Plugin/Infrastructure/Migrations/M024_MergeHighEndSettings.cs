using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20261218120000)]
public class M024_MergeHighEndSettings : FluentMigrator.Migration
{
    public override void Up()
    {
        Execute.Sql("DELETE FROM configs WHERE key = 'HighEndContent';");
    }

    public override void Down()
    {
    }
}
