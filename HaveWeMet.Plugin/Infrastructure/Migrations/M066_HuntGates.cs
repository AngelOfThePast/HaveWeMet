using FluentMigrator;

namespace HaveWeMet;

[Migration(20270206120000)]
public class M066_HuntGates : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        this.Execute.Sql("ALTER TABLE hunt_train_teleports ADD COLUMN by_gate INTEGER NOT NULL DEFAULT 0");
    }

    public override void Down()
    {
    }

    #endregion
}
