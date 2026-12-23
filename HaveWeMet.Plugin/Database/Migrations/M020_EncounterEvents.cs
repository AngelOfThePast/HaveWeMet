using FluentMigrator;

namespace HaveWeMet;

[Migration(20261214120000)]
public class M020_EncounterEvents : FluentMigrator.Migration
{
    #region Up and Down

    public override void Up()
    {
        this.Create.Table("encounter_events")
            .WithColumn("id").AsInt32().PrimaryKey().Identity()
            .WithColumn("encounter_id").AsInt32().NotNullable().ForeignKey("fk_encounter_events_encounters", "encounters", "id")
            .WithColumn("event_type").AsInt32().NotNullable()
            .WithColumn("game_id").AsInt64().NotNullable()
            .WithColumn("started").AsInt64().NotNullable()
            .WithColumn("ended").AsInt64().NotNullable().WithDefaultValue(0);

        this.Create.Index("idx_encounter_events_encounter_id").OnTable("encounter_events").OnColumn("encounter_id").Ascending();

        this.Create.Table("encounter_event_players")
            .WithColumn("event_id").AsInt32().NotNullable().ForeignKey("fk_encounter_event_players_events", "encounter_events", "id")
            .WithColumn("player_id").AsInt32().NotNullable().ForeignKey("fk_encounter_event_players_players", "players", "id");

        this.Create.Index("idx_encounter_event_players_pair").OnTable("encounter_event_players")
            .OnColumn("event_id").Ascending()
            .OnColumn("player_id").Ascending()
            .WithOptions().Unique();

        this.Create.Index("idx_encounter_event_players_player_id").OnTable("encounter_event_players").OnColumn("player_id").Ascending();
    }

    public override void Down()
    {
    }

    #endregion
}
