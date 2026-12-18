using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20261231120000)]
public class M037_EncounterRanked : FluentMigrator.Migration
{
    #region Methods

    public override void Up() => Alter.Table("encounters").AddColumn("ranked").AsInt32().NotNullable().WithDefaultValue(0);

    public override void Down()
    {
    }

    #endregion
}
