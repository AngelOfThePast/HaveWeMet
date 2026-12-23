using FluentMigrator;

namespace HaveWeMet;

[Migration(20270207120000)]
public class M067_GateEntrances : FluentMigrator.Migration
{
    #region Up and Down

    public override void Up()
    {
        this.Execute.Sql("ALTER TABLE hunt_train_teleports ADD COLUMN from_x REAL");
        this.Execute.Sql("ALTER TABLE hunt_train_teleports ADD COLUMN from_z REAL");
    }

    public override void Down()
    {
    }

    #endregion
}
