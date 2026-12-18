using FluentMigrator;

namespace HaveWeMet.Repositories.Migrations;

[Migration(20270112120000)]
public class M045_LoginSessions : FluentMigrator.Migration
{
    #region Methods

    public override void Up()
    {
        Alter.Table("encounters").AddColumn("session_started").AsInt64().Nullable();
        Execute.Sql("UPDATE encounters SET session_started = created WHERE zone_visit = 1 OR hunt_train = 1");
        Create.Index("idx_encounters_session_started").OnTable("encounters").OnColumn("session_started");
    }

    public override void Down()
    {
    }

    #endregion
}
