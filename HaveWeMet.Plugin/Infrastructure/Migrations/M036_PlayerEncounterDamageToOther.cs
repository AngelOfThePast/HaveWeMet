using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20261230120000)]
public class M036_PlayerEncounterDamageToOther : FluentMigrator.Migration
{
    #region Methods

    public override void Up() => Alter.Table("player_encounters").AddColumn("misc_int_8").AsInt32().Nullable();

    public override void Down()
    {
    }

    #endregion
}
