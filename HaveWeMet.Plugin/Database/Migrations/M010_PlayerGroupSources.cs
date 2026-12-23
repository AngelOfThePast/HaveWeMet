using FluentMigrator;

namespace HaveWeMet;

[Migration(20261205140000)]
public class M010_PlayerGroupSources : FluentMigrator.Migration
{
    #region Up and Down

    public override void Up()
    {
        this.Create.Table("player_group_sources")
            .WithColumn("player_id").AsInt32().NotNullable().ForeignKey("fk_player_group_sources_players", "players", "id")
            .WithColumn("category_id").AsInt32().NotNullable().ForeignKey("fk_player_group_sources_categories", "categories", "id")
            .WithColumn("source_type").AsInt32().NotNullable()
            .WithColumn("source_id").AsInt32().NotNullable()
            .WithColumn("created").AsInt64().NotNullable();

        this.Create.Index("idx_player_group_sources_unique").OnTable("player_group_sources")
            .OnColumn("player_id").Ascending()
            .OnColumn("category_id").Ascending()
            .OnColumn("source_type").Ascending()
            .OnColumn("source_id").Ascending()
            .WithOptions().Unique();

        this.Create.Index("idx_player_group_sources_category_id").OnTable("player_group_sources").OnColumn("category_id").Ascending();

        this.Execute.Sql(@"
            INSERT OR IGNORE INTO player_group_sources (player_id, category_id, source_type, source_id, created)
            SELECT player_categories.player_id,
                   player_categories.category_id,
                   CASE WHEN categories.social_list_id > 0 THEN 3 ELSE 0 END,
                   CASE WHEN categories.social_list_id > 0 THEN categories.social_list_id ELSE 0 END,
                   player_categories.created
            FROM player_categories
            JOIN categories ON categories.id = player_categories.category_id
            WHERE player_categories.player_id IN (SELECT id FROM players);");

        this.Delete.Table("player_categories");
    }

    public override void Down()
    {
    }

    #endregion
}
