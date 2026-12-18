using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20270125120000)]
public class M054_Roulettes : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Alter.Table("encounters").AddColumn("roulette_id").AsInt32().Nullable();
    }

    public override void Down()
    {
    }

    #endregion
}
