using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20261210120000)]
public class M017_YourDeaths : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Alter.Table("encounters").AddColumn("your_deaths").AsInt32().Nullable();
    }

    public override void Down()
    {
    }

    #endregion
}
