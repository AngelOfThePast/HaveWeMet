using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20261209120000)]
public class M016_WipesAndDeaths : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Alter.Table("encounters").AddColumn("wipes").AsInt32().Nullable();
        Alter.Table("player_encounters").AddColumn("deaths").AsInt32().Nullable();
    }

    public override void Down()
    {
    }

    #endregion
}
