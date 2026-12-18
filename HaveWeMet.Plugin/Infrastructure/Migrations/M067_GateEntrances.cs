using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20270207120000)]
public class M067_GateEntrances : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Execute.Sql("ALTER TABLE hunt_train_teleports ADD COLUMN from_x REAL");
        Execute.Sql("ALTER TABLE hunt_train_teleports ADD COLUMN from_z REAL");
    }

    public override void Down()
    {
    }

    #endregion
}
