using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20261215120000)]
public class M021_EventYourJobs : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Alter.Table("encounter_events").AddColumn("your_job_ids").AsString().NotNullable().WithDefaultValue(string.Empty);
    }

    public override void Down()
    {
    }

    #endregion
}
