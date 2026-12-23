using FluentMigrator;

namespace HaveWeMet;

[Migration(20261124120000)]
public class M007_EncounterClears : FluentMigrator.Migration
{
    #region Up and Down

    public override void Up()
    {
        this.Alter.Table("encounters")
            .AddColumn("cleared").AsInt32().NotNullable().WithDefaultValue(0);
    }

    public override void Down()
    {
    }

    #endregion
}
