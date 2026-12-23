using FluentMigrator;

namespace HaveWeMet;

[Migration(20261231120000)]
public class M037_EncounterRanked : FluentMigrator.Migration
{
    #region Up and Down

    public override void Up() => this.Alter.Table("encounters").AddColumn("ranked").AsInt32().NotNullable().WithDefaultValue(0);

    public override void Down()
    {
    }

    #endregion
}
