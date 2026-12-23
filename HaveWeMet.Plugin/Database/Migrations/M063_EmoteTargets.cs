using FluentMigrator;

namespace HaveWeMet;

[Migration(20270203120000)]
public class M063_EmoteTargets : FluentMigrator.Migration
{
    #region Up and Down

    public override void Up()
    {
        this.Execute.Sql("ALTER TABLE interactions ADD COLUMN target_player_id INTEGER REFERENCES players(id) ON DELETE CASCADE");
        this.Create.Index("idx_interactions_target_player_id").OnTable("interactions").OnColumn("target_player_id").Ascending();
    }

    public override void Down()
    {
    }

    #endregion
}
