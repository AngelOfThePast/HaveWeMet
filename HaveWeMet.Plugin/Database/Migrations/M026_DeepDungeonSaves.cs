using FluentMigrator;

namespace HaveWeMet;

[Migration(20261220120000)]
public class M026_DeepDungeonSaves : FluentMigrator.Migration
{
    #region Up and Down

    public override void Up()
    {
        this.Create.Table("deep_dungeon_saves")
            .WithColumn("id").AsInt32().PrimaryKey().Identity()
            .WithColumn("content_id").AsInt64().NotNullable()
            .WithColumn("deep_dungeon_id").AsInt32().NotNullable()
            .WithColumn("last_set").AsInt32().NotNullable()
            .WithColumn("party").AsString().NotNullable()
            .WithColumn("poms").AsString().NotNullable()
            .WithColumn("active").AsBoolean().NotNullable().WithDefaultValue(true)
            .WithColumn("created").AsInt64().NotNullable()
            .WithColumn("updated").AsInt64().NotNullable();

        this.Create.Index("idx_deep_dungeon_saves_lookup").OnTable("deep_dungeon_saves")
            .OnColumn("content_id").Ascending()
            .OnColumn("deep_dungeon_id").Ascending();

        this.Create.Table("deep_dungeon_save_sets")
            .WithColumn("encounter_id").AsInt32().PrimaryKey().ForeignKey("fk_deep_dungeon_save_sets_encounters", "encounters", "id")
            .WithColumn("save_id").AsInt32().NotNullable().ForeignKey("fk_deep_dungeon_save_sets_saves", "deep_dungeon_saves", "id");

        this.Create.Index("idx_deep_dungeon_save_sets_save_id").OnTable("deep_dungeon_save_sets").OnColumn("save_id").Ascending();
    }

    public override void Down()
    {
    }

    #endregion
}
