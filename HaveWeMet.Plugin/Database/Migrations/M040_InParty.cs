using FluentMigrator;

namespace HaveWeMet;

[Migration(20270103120000)]
public class M040_InParty : FluentMigrator.Migration
{
    #region Up and Down

    public override void Up()
    {
        this.Alter.Table("player_encounters").AddColumn("in_party").AsInt32().NotNullable().WithDefaultValue(0);
        this.Alter.Table("encounter_event_players").AddColumn("in_party").AsInt32().NotNullable().WithDefaultValue(0);
    }

    public override void Down()
    {
    }

    #endregion
}
