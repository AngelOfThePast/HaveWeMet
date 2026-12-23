using FluentMigrator;

namespace HaveWeMet;

[Migration(20270201120000)]
public class M061_InteractionEncounters : FluentMigrator.Migration
{
    #region Up and Down

    public override void Up()
    {
        this.Alter.Table("encounters").AddColumn("interaction").AsBoolean().NotNullable().WithDefaultValue(false);

        this.Execute.Sql(@"INSERT INTO encounters (created, updated, ended, territory_type_id, ward, world_id, session_started, your_content_id, interaction)
                      SELECT MIN(i.created), MAX(i.created), MAX(i.created), v.territory_type_id, v.ward, v.world_id, v.session_started, v.your_content_id, 1
                      FROM interactions i JOIN encounters v ON v.id = i.encounter_id GROUP BY i.encounter_id");
        this.Execute.Sql(@"UPDATE interactions SET encounter_id = (
                          SELECT e.id FROM encounters e JOIN encounters v ON v.id = interactions.encounter_id
                          WHERE e.interaction = 1 AND e.territory_type_id = v.territory_type_id AND e.session_started IS v.session_started AND e.created <= interactions.created AND e.ended >= interactions.created LIMIT 1)");
        this.Execute.Sql(@"INSERT INTO player_encounters (created, updated, ended, job_id, job_lvl, player_id, encounter_id, x, z, map_id)
                      SELECT MIN(i.created), MAX(i.created), MAX(i.created),
                             COALESCE((SELECT pe.job_id FROM player_encounters pe WHERE pe.player_id = i.player_id ORDER BY pe.created DESC LIMIT 1), 0),
                             COALESCE((SELECT pe.job_lvl FROM player_encounters pe WHERE pe.player_id = i.player_id ORDER BY pe.created DESC LIMIT 1), 0),
                             i.player_id, i.encounter_id, i.x, i.z, i.map_id
                      FROM interactions i GROUP BY i.encounter_id, i.player_id");
    }

    public override void Down()
    {
    }

    #endregion
}
