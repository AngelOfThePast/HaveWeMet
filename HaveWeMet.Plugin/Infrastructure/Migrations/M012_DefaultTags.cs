using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20261206120000)]
public class M012_DefaultTags : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Alter.Table("tags")
            .AddColumn("description").AsString().NotNullable().WithDefaultValue(string.Empty)
            .AddColumn("icon_type").AsInt32().NotNullable().WithDefaultValue(0)
            .AddColumn("icon_id").AsInt64().NotNullable().WithDefaultValue(0)
            .AddColumn("type").AsInt32().NotNullable().WithDefaultValue(0)
            .AddColumn("game_id").AsInt64().NotNullable().WithDefaultValue(0)
            .AddColumn("is_hidden").AsBoolean().NotNullable().WithDefaultValue(false)
            .AddColumn("is_default").AsBoolean().NotNullable().WithDefaultValue(false);

        Execute.Sql("CREATE UNIQUE INDEX idx_tags_default ON tags (type, game_id) WHERE type != 0");

        Alter.Table("player_tags")
            .AddColumn("visibility").AsInt32().NotNullable().WithDefaultValue(0);

        Execute.Sql("DELETE FROM player_tags WHERE id NOT IN (SELECT MIN(id) FROM player_tags GROUP BY player_id, tag_id)");
        Execute.Sql("CREATE UNIQUE INDEX idx_player_tags_player_tag ON player_tags (player_id, tag_id)");
    }

    public override void Down()
    {
        Execute.Sql("DROP INDEX IF EXISTS idx_player_tags_player_tag");
        Delete.Column("visibility").FromTable("player_tags");
        Execute.Sql("DROP INDEX IF EXISTS idx_tags_default");
        Delete.Column("description").Column("icon_type").Column("icon_id").Column("type").Column("game_id").Column("is_hidden").Column("is_default").FromTable("tags");
    }

    #endregion
}
