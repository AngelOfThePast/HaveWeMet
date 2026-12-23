using FluentMigrator;

namespace HaveWeMet;

[Migration(20261223120000)]
public class M029_PhantomJobs : FluentMigrator.Migration
{
    #region Up and Down

    public override void Up()
    {
        this.Alter.Table("player_encounters").AddColumn("job_pairs").AsString().NotNullable().WithDefaultValue(string.Empty);
        this.Alter.Table("encounter_event_players").AddColumn("job_pairs").AsString().NotNullable().WithDefaultValue(string.Empty);
        this.Alter.Table("encounters").AddColumn("your_job_pairs").AsString().NotNullable().WithDefaultValue(string.Empty);
        this.Alter.Table("encounter_events").AddColumn("your_job_pairs").AsString().NotNullable().WithDefaultValue(string.Empty);
    }

    public override void Down()
    {
    }

    #endregion
}
