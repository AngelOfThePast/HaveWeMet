using FluentMigrator;

namespace HaveWeMet;

[Migration(20270210120000)]
public class M070_TreasureSummons : FluentMigrator.Migration
{
    #region Up and Down

    public override void Up()
    {
        this.Execute.Sql("ALTER TABLE encounters ADD COLUMN treasure_chamber INTEGER");
        this.Execute.Sql(@"CREATE TABLE treasure_summons (
                        id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                        encounter_id INTEGER NOT NULL REFERENCES encounters(id),
                        name_id INTEGER NOT NULL,
                        kind INTEGER NOT NULL,
                        seen INTEGER NOT NULL,
                        beaten INTEGER NOT NULL DEFAULT 0)");
        this.Create.Index("idx_treasure_summons_encounter_id").OnTable("treasure_summons").OnColumn("encounter_id").Ascending();
    }

    public override void Down()
    {
    }

    #endregion
}
