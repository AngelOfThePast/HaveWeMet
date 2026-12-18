using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20261223120000)]
public class M029_PhantomJobs : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Alter.Table("player_encounters").AddColumn("job_pairs").AsString().NotNullable().WithDefaultValue(string.Empty);
        Alter.Table("encounter_event_players").AddColumn("job_pairs").AsString().NotNullable().WithDefaultValue(string.Empty);
        Alter.Table("encounters").AddColumn("your_job_pairs").AsString().NotNullable().WithDefaultValue(string.Empty);
        Alter.Table("encounter_events").AddColumn("your_job_pairs").AsString().NotNullable().WithDefaultValue(string.Empty);
    }

    public override void Down()
    {
    }

    #endregion
}
