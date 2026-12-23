using FluentMigrator;

namespace HaveWeMet;

[Migration(20261221120000)]
public class M027_DeepDungeonRunEncounters : FluentMigrator.Migration
{
    #region Fields

    private const int DeepDungeonSetEventType = 5;

    #endregion

    #region Up and Down

    public override void Up()
    {
        this.Alter.Table("encounter_events").AddColumn("cleared").AsBoolean().NotNullable().WithDefaultValue(false);
        this.Alter.Table("encounter_events").AddColumn("wiped").AsBoolean().NotNullable().WithDefaultValue(false);
        this.Alter.Table("deep_dungeon_saves").AddColumn("encounter_id").AsInt32().Nullable();

        this.Execute.Sql($"""
            INSERT INTO encounter_events (encounter_id, event_type, game_id, started, ended, your_job_ids, your_deaths, cleared)
            SELECT e.id, {DeepDungeonSetEventType}, e.territory_type_id, e.created, e.ended, e.your_jobs, e.your_deaths, e.cleared
            FROM encounters e
            WHERE e.id IN (SELECT encounter_id FROM deep_dungeon_save_sets);
            """);
        this.Execute.Sql($"""
            INSERT OR IGNORE INTO encounter_event_players (event_id, player_id, job_id, deaths, job_ids)
            SELECT ev.id, pe.player_id, pe.job_id, pe.deaths, pe.job_ids
            FROM encounter_events ev
            JOIN player_encounters pe ON pe.encounter_id = ev.encounter_id
            WHERE ev.event_type = {DeepDungeonSetEventType};
            """);
        this.Execute.Sql("""
            UPDATE deep_dungeon_saves
            SET encounter_id = (SELECT MIN(encounter_id) FROM deep_dungeon_save_sets WHERE save_id = deep_dungeon_saves.id);
            """);
        this.Execute.Sql("UPDATE encounters SET cleared = 0 WHERE id IN (SELECT encounter_id FROM deep_dungeon_save_sets);");
        this.Delete.Table("deep_dungeon_save_sets");
    }

    public override void Down()
    {
    }

    #endregion
}
