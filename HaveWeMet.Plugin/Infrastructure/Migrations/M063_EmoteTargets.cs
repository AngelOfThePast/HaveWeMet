using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20270203120000)]
public class M063_EmoteTargets : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Execute.Sql("ALTER TABLE interactions ADD COLUMN target_player_id INTEGER REFERENCES players(id) ON DELETE CASCADE");
        Create.Index("idx_interactions_target_player_id").OnTable("interactions").OnColumn("target_player_id").Ascending();
    }

    public override void Down()
    {
    }

    #endregion
}
