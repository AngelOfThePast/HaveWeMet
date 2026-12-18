using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20261124120000)]
public class M007_EncounterClears : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Alter.Table("encounters")
            .AddColumn("cleared").AsInt32().NotNullable().WithDefaultValue(0);
    }

    public override void Down()
    {
    }

    #endregion
}
