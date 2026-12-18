using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20270103120000)]
public class M040_InParty : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Alter.Table("player_encounters").AddColumn("in_party").AsInt32().NotNullable().WithDefaultValue(0);
        Alter.Table("encounter_event_players").AddColumn("in_party").AsInt32().NotNullable().WithDefaultValue(0);
    }

    public override void Down()
    {
    }

    #endregion
}
