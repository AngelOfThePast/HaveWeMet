using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20261222120000)]
public class M028_EncounterMiscValues : FluentMigrator.Migration
{
    #region Fields

    private const int DeepDungeonSetEventType = 5;
    private const int OngoingRunStatus = 1;

    #endregion

    #region Methods

    public override void Up()
    {
        Alter.Table("encounters").AddColumn("misc_int_1").AsInt32().Nullable();
        Alter.Table("encounters").AddColumn("misc_int_2").AsInt32().Nullable();
        Execute.Sql($"UPDATE encounters SET misc_int_2 = {OngoingRunStatus} WHERE id IN (SELECT encounter_id FROM encounter_events WHERE event_type = {DeepDungeonSetEventType});");
    }

    public override void Down()
    {
    }

    #endregion
}
