using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20270205120000)]
public class M065_HuntTeleports : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Execute.Sql(@"CREATE TABLE hunt_train_teleports (
                        id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                        encounter_id INTEGER NOT NULL REFERENCES encounters(id),
                        territory_type_id INTEGER NOT NULL,
                        x REAL NOT NULL,
                        z REAL NOT NULL,
                        landed INTEGER NOT NULL)");
        Create.Index("idx_hunt_train_teleports_encounter_id").OnTable("hunt_train_teleports").OnColumn("encounter_id").Ascending();
    }

    public override void Down()
    {
    }

    #endregion
}
