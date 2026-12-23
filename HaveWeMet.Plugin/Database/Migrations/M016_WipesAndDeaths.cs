using FluentMigrator;

namespace HaveWeMet;

[Migration(20261209120000)]
public class M016_WipesAndDeaths : FluentMigrator.Migration
{
    #region Up and Down

    public override void Up()
    {
        this.Alter.Table("encounters").AddColumn("wipes").AsInt32().Nullable();
        this.Alter.Table("player_encounters").AddColumn("deaths").AsInt32().Nullable();
    }

    public override void Down()
    {
    }

    #endregion
}
