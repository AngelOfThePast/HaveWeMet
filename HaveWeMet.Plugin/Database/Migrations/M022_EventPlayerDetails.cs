using FluentMigrator;

namespace HaveWeMet;

[Migration(20261216120000)]
public class M022_EventPlayerDetails : FluentMigrator.Migration
{
    #region Up and Down

    public override void Up()
    {
        this.Alter.Table("encounter_event_players").AddColumn("job_id").AsInt32().NotNullable().WithDefaultValue(0);
        this.Alter.Table("encounter_event_players").AddColumn("deaths").AsInt32().Nullable();
        this.Alter.Table("encounter_events").AddColumn("your_deaths").AsInt32().Nullable();
    }

    public override void Down()
    {
    }

    #endregion
}
