using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20261217120000)]
public class M023_PlayerEncounterJobs : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Alter.Table("player_encounters").AddColumn("job_ids").AsString().NotNullable().WithDefaultValue(string.Empty);
        Alter.Table("encounter_event_players").AddColumn("job_ids").AsString().NotNullable().WithDefaultValue(string.Empty);
    }

    public override void Down()
    {
    }

    #endregion
}
