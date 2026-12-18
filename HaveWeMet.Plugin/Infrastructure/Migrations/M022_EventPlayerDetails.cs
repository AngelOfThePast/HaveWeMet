using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20261216120000)]
public class M022_EventPlayerDetails : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Alter.Table("encounter_event_players").AddColumn("job_id").AsInt32().NotNullable().WithDefaultValue(0);
        Alter.Table("encounter_event_players").AddColumn("deaths").AsInt32().Nullable();
        Alter.Table("encounter_events").AddColumn("your_deaths").AsInt32().Nullable();
    }

    public override void Down()
    {
    }

    #endregion
}
