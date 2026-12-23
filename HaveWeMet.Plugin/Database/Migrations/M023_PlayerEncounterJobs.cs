using FluentMigrator;

namespace HaveWeMet;

[Migration(20261217120000)]
public class M023_PlayerEncounterJobs : FluentMigrator.Migration
{
    #region Up and Down

    public override void Up()
    {
        this.Alter.Table("player_encounters").AddColumn("job_ids").AsString().NotNullable().WithDefaultValue(string.Empty);
        this.Alter.Table("encounter_event_players").AddColumn("job_ids").AsString().NotNullable().WithDefaultValue(string.Empty);
    }

    public override void Down()
    {
    }

    #endregion
}
