using FluentMigrator;

namespace HaveWeMet;

[Migration(20270204130000)]
public class M064_FateFarms : FluentMigrator.Migration
{
    #region Up and Down

    public override void Up()
    {
        this.Execute.Sql("ALTER TABLE encounters ADD COLUMN fate_farm INTEGER NOT NULL DEFAULT 0");
        this.Execute.Sql(@"CREATE TABLE fate_marks (
                        id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                        encounter_id INTEGER NOT NULL REFERENCES encounters(id),
                        fate_id INTEGER NOT NULL,
                        territory_type_id INTEGER NOT NULL,
                        world_id INTEGER NOT NULL,
                        x REAL NOT NULL,
                        z REAL NOT NULL,
                        started INTEGER NOT NULL,
                        ended INTEGER NOT NULL,
                        beaten INTEGER NOT NULL,
                        player_ids TEXT NOT NULL DEFAULT '')");
        this.Create.Index("idx_fate_marks_encounter_id").OnTable("fate_marks").OnColumn("encounter_id").Ascending();
    }

    public override void Down()
    {
    }

    #endregion
}
