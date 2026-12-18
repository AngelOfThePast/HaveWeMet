using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20270113120000)]
public class M046_OverworldSeenCount : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Alter.Table("players").AddColumn("overworld_seen_count").AsInt32().NotNullable().WithDefaultValue(0);
        Execute.Sql(@"UPDATE players SET overworld_seen_count = (SELECT COUNT(*) FROM player_encounters pe JOIN encounters e ON e.id = pe.encounter_id
                      WHERE pe.player_id = players.id AND e.zone_visit = 1)");
        Execute.Sql("UPDATE players SET seen_count = MAX(0, seen_count - overworld_seen_count)");
    }

    public override void Down()
    {
    }

    #endregion
}
