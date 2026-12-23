using FluentMigrator;

namespace HaveWeMet;

[Migration(20270112120000)]
public class M045_LoginSessions : FluentMigrator.Migration
{
    #region Up and Down

    public override void Up()
    {
        this.Alter.Table("encounters").AddColumn("session_started").AsInt64().Nullable();
        this.Execute.Sql("UPDATE encounters SET session_started = created WHERE zone_visit = 1 OR hunt_train = 1");
        this.Create.Index("idx_encounters_session_started").OnTable("encounters").OnColumn("session_started");
    }

    public override void Down()
    {
    }

    #endregion
}
