using System.Data;
using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20270130120000)]
public class M059_Interactions : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Create.Table("interactions")
            .WithColumn("id").AsInt32().PrimaryKey().Identity()
            .WithColumn("created").AsInt64().NotNullable()
            .WithColumn("encounter_id").AsInt32().NotNullable().ForeignKey("fk_interactions_encounters", "encounters", "id").OnDelete(Rule.Cascade)
            .WithColumn("player_id").AsInt32().NotNullable().ForeignKey("fk_interactions_players", "players", "id").OnDelete(Rule.Cascade)
            .WithColumn("kind").AsInt32().NotNullable()
            .WithColumn("emote_id").AsInt32().Nullable()
            .WithColumn("from_you").AsBoolean().NotNullable()
            .WithColumn("x").AsFloat().NotNullable()
            .WithColumn("z").AsFloat().NotNullable()
            .WithColumn("map_id").AsInt32().NotNullable();

        Create.Index("idx_interactions_encounter_id").OnTable("interactions").OnColumn("encounter_id").Ascending();
        Create.Index("idx_interactions_player_id").OnTable("interactions").OnColumn("player_id").Ascending();
    }

    public override void Down()
    {
    }

    #endregion
}
