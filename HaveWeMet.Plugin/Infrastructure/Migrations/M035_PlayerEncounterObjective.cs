using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20261229120000)]
public class M035_PlayerEncounterObjective : FluentMigrator.Migration
{
    #region Methods

    public override void Up() => Alter.Table("player_encounters").AddColumn("misc_int_7").AsInt32().Nullable();

    public override void Down()
    {
    }

    #endregion
}
