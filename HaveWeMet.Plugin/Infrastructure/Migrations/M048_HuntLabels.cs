using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20270115120000)]
public class M048_HuntLabels : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Alter.Table("encounters").AddColumn("hunt_label").AsString().Nullable();
    }

    public override void Down()
    {
    }

    #endregion
}
